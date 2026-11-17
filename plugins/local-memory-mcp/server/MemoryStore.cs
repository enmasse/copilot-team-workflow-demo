using System.Numerics.Tensors;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Data.Sqlite;

namespace CopilotMemory;

public enum MemoryKind
{
    Fact,
    Decision,
    Preference,
    Note,
}

public sealed record MemoryRecord(
    long Id,
    string Content,
    MemoryKind Kind,
    string? Repo,
    string? Scope,
    string? Tags,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    DateTimeOffset? LastRecalledAt,
    int RecallCount,
    string? SourceSessionId = null,
    long? SourceHandoffId = null);

/// <summary>Where a memory came from. The server cannot see the calling session, so the agent supplies its ID.</summary>
public sealed record MemorySource(string? SessionId, long? HandoffId);

public enum HandoffStatus
{
    Open,
    Expired,
    Closed,
    Superseded,
}

public sealed record HandoffDraft(
    string Goal,
    string? Progress = null,
    string? Decisions = null,
    string? NextSteps = null,
    string? OpenQuestions = null,
    string? Links = null,
    string? Repo = null,
    string? Branch = null,
    string? WorkItem = null,
    string? SourceSessionId = null);

public sealed record HandoffRecord(
    long Id,
    HandoffStatus Status,
    string? Repo,
    string? Branch,
    string? WorkItem,
    string Goal,
    string? Progress,
    string? Decisions,
    string? NextSteps,
    string? OpenQuestions,
    string? Links,
    string? SourceSessionId,
    long? SupersedesId,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    DateTimeOffset? ClosedAt);

public sealed record HandoffSaveResult(HandoffRecord Handoff, IReadOnlyList<long> Superseded);

public sealed record RecallHit(MemoryRecord Memory, double Score, double? Similarity, bool KeywordMatch);

public enum RememberOutcome
{
    Stored,
    Exists,
    PossibleDuplicate,
}

public sealed record RememberResult(MemoryRecord Memory, RememberOutcome Outcome, double? Similarity, bool Embedded);

public sealed record RecallResult(IReadOnlyList<RecallHit> Hits, bool SemanticSearch);

public interface IEmbedder
{
    string ModelId { get; }

    bool IsReady { get; }

    Task<float[]?> TryEmbedAsync(string text, bool isQuery, CancellationToken cancellationToken);
}

public sealed record MemoryOptions
{
    public double DuplicateSimilarity { get; init; } = 0.92;

    public double MinimumSimilarity { get; init; } = 0.35;

    public double CurrentRepoBoost { get; init; } = 1.25;

    public int MaxLazyEmbeddingsPerRecall { get; init; } = 25;

    public TimeSpan HandoffExpiry { get; init; } = TimeSpan.FromDays(30);
}

public sealed class MemoryStore
{
    private const int RrfK = 60;

    public const int SchemaVersion = 1;

    private readonly string databasePath;
    private readonly string connectionString;
    private readonly IEmbedder embedder;
    private readonly TimeProvider timeProvider;
    private readonly MemoryOptions options;

    public MemoryStore(string databasePath, IEmbedder embedder, TimeProvider timeProvider, MemoryOptions? options = null)
    {
        this.databasePath = Path.GetFullPath(databasePath);
        Directory.CreateDirectory(Path.GetDirectoryName(this.databasePath)!);
        connectionString = new SqliteConnectionStringBuilder { DataSource = databasePath, Pooling = false }.ToString();
        this.embedder = embedder;
        this.timeProvider = timeProvider;
        this.options = options ?? new MemoryOptions();
        Initialize();
    }

    public Task<RememberResult> RememberAsync(
        string content,
        MemoryKind kind,
        string? repo,
        string? scope,
        string? tags,
        bool allowDuplicate,
        CancellationToken cancellationToken) =>
        RememberAsync(content, kind, repo, scope, tags, allowDuplicate, null, cancellationToken);

    public async Task<RememberResult> RememberAsync(
        string content,
        MemoryKind kind,
        string? repo,
        string? scope,
        string? tags,
        bool allowDuplicate,
        MemorySource? source,
        CancellationToken cancellationToken)
    {
        content = content.Trim();
        if (content.Length == 0)
        {
            throw new ArgumentException("Content is empty.", nameof(content));
        }

        repo = Normalize(repo);
        scope = Normalize(scope);
        tags = Normalize(tags);
        var sourceSessionId = Normalize(source?.SessionId);
        var sourceHandoffId = source?.HandoffId;
        EnsureNoSecrets(content, repo, scope, tags, sourceSessionId);
        cancellationToken.ThrowIfCancellationRequested();
        var now = timeProvider.GetUtcNow();
        var vector = await embedder.TryEmbedAsync(content, isQuery: false, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();

        using var connection = Open();
        using var transaction = connection.BeginTransaction(deferred: false);
        cancellationToken.ThrowIfCancellationRequested();
        if (sourceHandoffId is { } handoffId && GetHandoff(connection, transaction, handoffId) is null)
        {
            throw new ArgumentException($"Handoff {handoffId} was not found.", nameof(source));
        }

        var duplicate = FindDuplicate(
            connection,
            transaction,
            content,
            vector,
            repo,
            scope);

        // An exact normalized match is the same statement, so it is returned unchanged rather than copied or rewritten.
        // A semantic near-duplicate may contradict the existing memory, so it is never overwritten without the user's choice.
        if (duplicate is { } match && (match.ExactText || !allowDuplicate))
        {
            var existing = Get(connection, match.Id, transaction)
                ?? throw new InvalidOperationException("The existing memory could not be read.");
            transaction.Commit();
            return new RememberResult(
                existing,
                match.ExactText ? RememberOutcome.Exists : RememberOutcome.PossibleDuplicate,
                match.Similarity,
                Embedded: vector is not null);
        }

        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO memories (content, kind, repo, scope, tags, created_at, updated_at, embedding, embedding_model, embedding_dim,
                source_session_id, source_handoff_id)
            VALUES ($content, $kind, $repo, $scope, $tags, $now, $now, $embedding, $model, $dim, $sourceSession, $sourceHandoff)
            RETURNING id;
            """;
        command.Parameters.AddWithValue("$sourceSession", (object?)sourceSessionId ?? DBNull.Value);
        command.Parameters.AddWithValue("$sourceHandoff", (object?)sourceHandoffId ?? DBNull.Value);
        command.Parameters.AddWithValue("$content", content);
        command.Parameters.AddWithValue("$kind", kind.ToString());
        command.Parameters.AddWithValue("$repo", (object?)repo ?? DBNull.Value);
        command.Parameters.AddWithValue("$scope", (object?)scope ?? DBNull.Value);
        command.Parameters.AddWithValue("$tags", (object?)tags ?? DBNull.Value);
        command.Parameters.AddWithValue("$now", now.ToString("O"));
        AddVectorParameters(command, vector);
        var id = (long)(command.ExecuteScalar() ?? throw new InvalidOperationException("The memory could not be stored."));
        var memory = Get(connection, id, transaction)
            ?? throw new InvalidOperationException("The stored memory could not be read.");
        transaction.Commit();
        return new RememberResult(memory, RememberOutcome.Stored, duplicate?.Similarity, Embedded: vector is not null);
    }

    public async Task<RecallResult> RecallAsync(
        string query,
        string? currentRepo,
        string? scope,
        int top,
        CancellationToken cancellationToken)
    {
        currentRepo = Normalize(currentRepo);
        scope = Normalize(scope);
        top = Math.Clamp(top, 1, 50);

        cancellationToken.ThrowIfCancellationRequested();
        await EmbedMissingAsync(options.MaxLazyEmbeddingsPerRecall, cancellationToken);
        var queryVector = await embedder.TryEmbedAsync(query, isQuery: true, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();

        using var connection = Open();
        var keywordRanks = KeywordRanks(connection, query, scope);
        var candidates = LoadCandidates(connection, scope);

        var similarities = new Dictionary<long, double>();
        if (queryVector is not null)
        {
            foreach (var candidate in candidates)
            {
                if (candidate.Vector is { } vector && vector.Length == queryVector.Length)
                {
                    similarities[candidate.Record.Id] = TensorPrimitives.CosineSimilarity(queryVector, vector);
                }
            }
        }

        var vectorRanks = similarities
            .Where(pair => pair.Value >= options.MinimumSimilarity)
            .OrderByDescending(pair => pair.Value)
            .Select((pair, index) => (pair.Key, Rank: index + 1))
            .ToDictionary(item => item.Key, item => item.Rank);

        var hits = new List<RecallHit>();
        foreach (var candidate in candidates)
        {
            var id = candidate.Record.Id;
            var hasKeyword = keywordRanks.TryGetValue(id, out var keywordRank);
            var hasVector = vectorRanks.TryGetValue(id, out var vectorRank);
            if (!hasKeyword && !hasVector)
            {
                continue;
            }

            var score = (hasKeyword ? 1.0 / (RrfK + keywordRank) : 0) + (hasVector ? 1.0 / (RrfK + vectorRank) : 0);
            if (currentRepo is not null && string.Equals(candidate.Record.Repo, currentRepo, StringComparison.OrdinalIgnoreCase))
            {
                score *= options.CurrentRepoBoost;
            }

            hits.Add(new RecallHit(
                candidate.Record,
                score,
                similarities.TryGetValue(id, out var similarity) ? similarity : null,
                hasKeyword));
        }

        var result = hits.OrderByDescending(hit => hit.Score).Take(top).ToList();
        MarkRecalled(connection, result.Select(hit => hit.Memory.Id));
        return new RecallResult(result, queryVector is not null);
    }

    public IReadOnlyList<MemoryRecord> List(string? repo, string? scope, MemoryKind? kind, int limit)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = $"""
            SELECT {RecordColumns} FROM memories
            WHERE ($repo IS NULL OR repo = $repo COLLATE NOCASE)
              AND ($scope IS NULL OR scope = $scope COLLATE NOCASE)
              AND ($kind IS NULL OR kind = $kind)
            ORDER BY updated_at DESC
            LIMIT $limit;
            """;
        command.Parameters.AddWithValue("$repo", (object?)Normalize(repo) ?? DBNull.Value);
        command.Parameters.AddWithValue("$scope", (object?)Normalize(scope) ?? DBNull.Value);
        command.Parameters.AddWithValue("$kind", (object?)kind?.ToString() ?? DBNull.Value);
        command.Parameters.AddWithValue("$limit", Math.Clamp(limit, 1, 500));
        return ReadRecords(command);
    }

    public MemoryRecord? Get(long id)
    {
        using var connection = Open();
        return Get(connection, id);
    }

    public bool Forget(long id)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM memories WHERE id = $id;";
        command.Parameters.AddWithValue("$id", id);
        return command.ExecuteNonQuery() > 0;
    }

    public async Task<MemoryRecord?> UpdateAsync(long id, string content, CancellationToken cancellationToken)
    {
        content = content.Trim();
        if (content.Length == 0)
        {
            throw new ArgumentException("Content is empty.", nameof(content));
        }

        EnsureNoSecrets(content);
        cancellationToken.ThrowIfCancellationRequested();
        using var connection = Open();
        var existing = Get(connection, id);
        if (existing is null)
        {
            return null;
        }

        var vector = await embedder.TryEmbedAsync(content, isQuery: false, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        UpdateRow(
            connection,
            null,
            id,
            content,
            existing.Kind,
            existing.Tags,
            vector,
            timeProvider.GetUtcNow());
        return Get(connection, id);
    }

    public Task<int> ReindexAsync(CancellationToken cancellationToken) =>
        EmbedMissingAsync(int.MaxValue, cancellationToken);

    public (int Total, int Embedded) Stats()
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*), COUNT(CASE WHEN embedding_model = $model THEN 1 END) FROM memories;";
        command.Parameters.AddWithValue("$model", embedder.ModelId);
        using var reader = command.ExecuteReader();
        reader.Read();
        return (reader.GetInt32(0), reader.GetInt32(1));
    }

    public HandoffSaveResult SaveHandoff(HandoffDraft draft)
    {
        var goal = Normalize(draft.Goal)
            ?? throw new ArgumentException("Goal is empty.", nameof(draft));
        var repo = Normalize(draft.Repo);
        var branch = Normalize(draft.Branch);
        var workItem = NormalizeWorkItem(draft.WorkItem);
        if (workItem is null && (repo is null || branch is null))
        {
            throw new ArgumentException("A handoff needs a work item, or both a repo and a branch.", nameof(draft));
        }

        var progress = Normalize(draft.Progress);
        var decisions = Normalize(draft.Decisions);
        var nextSteps = Normalize(draft.NextSteps);
        var openQuestions = Normalize(draft.OpenQuestions);
        var links = Normalize(draft.Links);
        var sessionId = Normalize(draft.SourceSessionId);
        EnsureNoSecrets(goal, progress, decisions, nextSteps, openQuestions, links, repo, branch, workItem, sessionId);
        var now = timeProvider.GetUtcNow().ToString("O");

        using var connection = Open();
        using var transaction = connection.BeginTransaction(deferred: false);
        var superseded = new List<long>();
        using (var select = connection.CreateCommand())
        {
            select.Transaction = transaction;
            select.CommandText = """
                SELECT id FROM handoffs
                WHERE status = 'open'
                  AND (($workItem IS NOT NULL AND work_item = $workItem COLLATE NOCASE)
                    OR ($repo IS NOT NULL AND $branch IS NOT NULL
                        AND repo = $repo COLLATE NOCASE AND branch = $branch COLLATE NOCASE))
                ORDER BY id DESC;
                """;
            AddKeyParameters(select, repo, branch, workItem);
            using var reader = select.ExecuteReader();
            while (reader.Read())
            {
                superseded.Add(reader.GetInt64(0));
            }
        }

        foreach (var id in superseded)
        {
            using var update = connection.CreateCommand();
            update.Transaction = transaction;
            update.CommandText = "UPDATE handoffs SET status = 'superseded', updated_at = $now WHERE id = $id;";
            update.Parameters.AddWithValue("$id", id);
            update.Parameters.AddWithValue("$now", now);
            update.ExecuteNonQuery();
        }

        using var insert = connection.CreateCommand();
        insert.Transaction = transaction;
        insert.CommandText = """
            INSERT INTO handoffs (repo, branch, work_item, goal, progress, decisions, next_steps, open_questions, links,
                source_session_id, status, supersedes_id, created_at, updated_at)
            VALUES ($repo, $branch, $workItem, $goal, $progress, $decisions, $nextSteps, $openQuestions, $links,
                $session, 'open', $supersedes, $now, $now)
            RETURNING id;
            """;
        AddKeyParameters(insert, repo, branch, workItem);
        insert.Parameters.AddWithValue("$goal", goal);
        insert.Parameters.AddWithValue("$progress", (object?)progress ?? DBNull.Value);
        insert.Parameters.AddWithValue("$decisions", (object?)decisions ?? DBNull.Value);
        insert.Parameters.AddWithValue("$nextSteps", (object?)nextSteps ?? DBNull.Value);
        insert.Parameters.AddWithValue("$openQuestions", (object?)openQuestions ?? DBNull.Value);
        insert.Parameters.AddWithValue("$links", (object?)links ?? DBNull.Value);
        insert.Parameters.AddWithValue("$session", (object?)sessionId ?? DBNull.Value);
        insert.Parameters.AddWithValue("$supersedes", superseded.Count > 0 ? superseded[0] : DBNull.Value);
        insert.Parameters.AddWithValue("$now", now);
        var newId = (long)(insert.ExecuteScalar() ?? throw new InvalidOperationException("The handoff could not be stored."));
        var handoff = GetHandoff(connection, transaction, newId)
            ?? throw new InvalidOperationException("The stored handoff could not be read.");
        transaction.Commit();
        return new HandoffSaveResult(handoff, superseded);
    }

    public HandoffRecord? GetHandoff(long id)
    {
        using var connection = Open();
        return GetHandoff(connection, null, id);
    }

    /// <summary>Returns the latest open (possibly expired) handoff for a work item, or else for repo and branch.</summary>
    public HandoffRecord? FindOpenHandoff(string? repo, string? branch, string? workItem)
    {
        repo = Normalize(repo);
        branch = Normalize(branch);
        workItem = NormalizeWorkItem(workItem);
        if (workItem is null && (repo is null || branch is null))
        {
            throw new ArgumentException("Provide a handoff id, a work item, or both a repo and a branch.");
        }

        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = $"""
            SELECT {HandoffColumns} FROM handoffs
            WHERE status = 'open'
              AND (($workItem IS NOT NULL AND work_item = $workItem COLLATE NOCASE)
                OR ($workItem IS NULL AND repo = $repo COLLATE NOCASE AND branch = $branch COLLATE NOCASE))
            ORDER BY id DESC
            LIMIT 1;
            """;
        AddKeyParameters(command, repo, branch, workItem);
        return ReadHandoffs(command).FirstOrDefault();
    }

    /// <summary>Lists handoffs newest first. A null status lists every handoff.</summary>
    public IReadOnlyList<HandoffRecord> ListHandoffs(string? repo, HandoffStatus? status, int limit)
    {
        var cutoff = (timeProvider.GetUtcNow() - options.HandoffExpiry).ToString("O");
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = $"""
            SELECT {HandoffColumns} FROM handoffs
            WHERE ($repo IS NULL OR repo = $repo COLLATE NOCASE)
              AND ($status IS NULL
                OR ($status = 'open' AND status = 'open' AND updated_at >= $cutoff)
                OR ($status = 'expired' AND status = 'open' AND updated_at < $cutoff)
                OR ($status NOT IN ('open', 'expired') AND status = $status))
            ORDER BY id DESC
            LIMIT $limit;
            """;
        command.Parameters.AddWithValue("$repo", (object?)Normalize(repo) ?? DBNull.Value);
        command.Parameters.AddWithValue("$status", (object?)status?.ToString().ToLowerInvariant() ?? DBNull.Value);
        command.Parameters.AddWithValue("$cutoff", cutoff);
        command.Parameters.AddWithValue("$limit", Math.Clamp(limit, 1, 500));
        return ReadHandoffs(command);
    }

    /// <summary>Closes an open or expired handoff and returns it, or null when it does not exist.</summary>
    public HandoffRecord? CloseHandoff(long id)
    {
        using var connection = Open();
        using var transaction = connection.BeginTransaction(deferred: false);
        var existing = GetHandoff(connection, transaction, id);
        if (existing is null)
        {
            return null;
        }

        if (existing.Status is not (HandoffStatus.Open or HandoffStatus.Expired))
        {
            throw new InvalidOperationException(
                $"Handoff {id} is {existing.Status.ToString().ToLowerInvariant()}; only open or expired handoffs can be closed.");
        }

        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "UPDATE handoffs SET status = 'closed', updated_at = $now, closed_at = $now WHERE id = $id;";
        command.Parameters.AddWithValue("$id", id);
        command.Parameters.AddWithValue("$now", timeProvider.GetUtcNow().ToString("O"));
        command.ExecuteNonQuery();
        var closed = GetHandoff(connection, transaction, id);
        transaction.Commit();
        return closed;
    }

    private const string RecordColumns =
        "id, content, kind, repo, scope, tags, created_at, updated_at, last_recalled_at, recall_count, source_session_id, source_handoff_id";

    private const string HandoffColumns =
        "id, status, repo, branch, work_item, goal, progress, decisions, next_steps, open_questions, links, "
        + "source_session_id, supersedes_id, created_at, updated_at, closed_at";

    private SqliteConnection Open()
    {
        var connection = new SqliteConnection(connectionString);
        connection.Open();
        using var pragma = connection.CreateCommand();
        pragma.CommandText = "PRAGMA busy_timeout = 5000; PRAGMA foreign_keys = ON;";
        pragma.ExecuteNonQuery();
        return connection;
    }

    private void Initialize()
    {
        using var connection = Open();
        var existingDatabase = TableExists(connection, "memories");
        using var command = connection.CreateCommand();
        command.CommandText = """
            PRAGMA journal_mode = WAL;
            CREATE TABLE IF NOT EXISTS memories (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                content TEXT NOT NULL,
                kind TEXT NOT NULL,
                repo TEXT NULL,
                scope TEXT NULL,
                tags TEXT NULL,
                created_at TEXT NOT NULL,
                updated_at TEXT NOT NULL,
                last_recalled_at TEXT NULL,
                recall_count INTEGER NOT NULL DEFAULT 0,
                embedding BLOB NULL,
                embedding_model TEXT NULL,
                embedding_dim INTEGER NULL
            );
            CREATE INDEX IF NOT EXISTS ix_memories_repo ON memories (repo COLLATE NOCASE);
            CREATE VIRTUAL TABLE IF NOT EXISTS memories_fts USING fts5(
                content, tags, content='memories', content_rowid='id', tokenize='unicode61 remove_diacritics 2');
            CREATE TRIGGER IF NOT EXISTS memories_ai AFTER INSERT ON memories BEGIN
                INSERT INTO memories_fts (rowid, content, tags) VALUES (new.id, new.content, new.tags);
            END;
            CREATE TRIGGER IF NOT EXISTS memories_ad AFTER DELETE ON memories BEGIN
                INSERT INTO memories_fts (memories_fts, rowid, content, tags) VALUES ('delete', old.id, old.content, old.tags);
            END;
            CREATE TRIGGER IF NOT EXISTS memories_au AFTER UPDATE OF content, tags ON memories BEGIN
                INSERT INTO memories_fts (memories_fts, rowid, content, tags) VALUES ('delete', old.id, old.content, old.tags);
                INSERT INTO memories_fts (rowid, content, tags) VALUES (new.id, new.content, new.tags);
            END;
            """;
        command.ExecuteNonQuery();
        Migrate(connection, existingDatabase);
    }

    // The statements above are schema version 0. Later changes are versioned with PRAGMA user_version so that an
    // existing database is upgraded in place. Each step is idempotent and runs in a write transaction, so concurrent
    // server processes migrate the database once.
    private void Migrate(SqliteConnection connection, bool existingDatabase)
    {
        if (ReadUserVersion(connection, null) >= SchemaVersion)
        {
            return;
        }

        // The backup API cannot read the source inside its own write transaction, so the backup is taken first. Two
        // processes starting together may both create one; only one of them migrates.
        if (existingDatabase)
        {
            BackUp(connection, ReadUserVersion(connection, null));
        }

        using var transaction = connection.BeginTransaction(deferred: false);
        var version = ReadUserVersion(connection, transaction);
        if (version >= SchemaVersion)
        {
            return;
        }

        if (version < 1)
        {
            Execute(connection, transaction, """
                CREATE TABLE IF NOT EXISTS handoffs (
                    id INTEGER PRIMARY KEY AUTOINCREMENT,
                    repo TEXT NULL,
                    branch TEXT NULL,
                    work_item TEXT NULL,
                    goal TEXT NOT NULL,
                    progress TEXT NULL,
                    decisions TEXT NULL,
                    next_steps TEXT NULL,
                    open_questions TEXT NULL,
                    links TEXT NULL,
                    source_session_id TEXT NULL,
                    status TEXT NOT NULL,
                    supersedes_id INTEGER NULL REFERENCES handoffs (id),
                    created_at TEXT NOT NULL,
                    updated_at TEXT NOT NULL,
                    closed_at TEXT NULL
                );
                CREATE INDEX IF NOT EXISTS ix_handoffs_repo_branch ON handoffs (repo COLLATE NOCASE, branch COLLATE NOCASE);
                CREATE INDEX IF NOT EXISTS ix_handoffs_work_item ON handoffs (work_item COLLATE NOCASE);
                """);
            if (!ColumnExists(connection, transaction, "memories", "source_session_id"))
            {
                Execute(connection, transaction, "ALTER TABLE memories ADD COLUMN source_session_id TEXT NULL;");
            }

            if (!ColumnExists(connection, transaction, "memories", "source_handoff_id"))
            {
                Execute(connection, transaction, "ALTER TABLE memories ADD COLUMN source_handoff_id INTEGER NULL REFERENCES handoffs (id);");
            }
        }

        Execute(connection, transaction, $"PRAGMA user_version = {SchemaVersion};");
        transaction.Commit();
    }

    private void BackUp(SqliteConnection connection, int version)
    {
        var directory = Path.Combine(Path.GetDirectoryName(databasePath)!, "backups");
        Directory.CreateDirectory(directory);
        var name = $"{Path.GetFileNameWithoutExtension(databasePath)}-v{version}-{timeProvider.GetUtcNow():yyyyMMddHHmmssfff}";
        var path = Path.Combine(directory, $"{name}.db");
        if (File.Exists(path))
        {
            path = Path.Combine(directory, $"{name}-{Guid.NewGuid():N}.db");
        }

        using var destination = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString());
        connection.BackupDatabase(destination);
    }

    private static int ReadUserVersion(SqliteConnection connection, SqliteTransaction? transaction)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "PRAGMA user_version;";
        return Convert.ToInt32(command.ExecuteScalar());
    }

    private static bool TableExists(SqliteConnection connection, string table)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = $name;";
        command.Parameters.AddWithValue("$name", table);
        return Convert.ToInt64(command.ExecuteScalar()) > 0;
    }

    private static bool ColumnExists(SqliteConnection connection, SqliteTransaction transaction, string table, string column)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT COUNT(*) FROM pragma_table_info($table) WHERE name = $column;";
        command.Parameters.AddWithValue("$table", table);
        command.Parameters.AddWithValue("$column", column);
        return Convert.ToInt64(command.ExecuteScalar()) > 0;
    }

    private static void Execute(SqliteConnection connection, SqliteTransaction transaction, string sql)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    private async Task<int> EmbedMissingAsync(int max, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!embedder.IsReady)
        {
            return 0;
        }

        List<(long Id, string Content)> pending;
        using (var connection = Open())
        using (var command = connection.CreateCommand())
        {
            command.CommandText = """
                SELECT id, content FROM memories
                WHERE embedding IS NULL OR embedding_model IS NOT $model
                LIMIT $max;
                """;
            command.Parameters.AddWithValue("$model", embedder.ModelId);
            command.Parameters.AddWithValue("$max", max);
            pending = [];
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                pending.Add((reader.GetInt64(0), reader.GetString(1)));
            }
        }

        var count = 0;
        foreach (var (id, content) in pending)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var vector = await embedder.TryEmbedAsync(content, isQuery: false, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            if (vector is null)
            {
                break;
            }

            using var connection = Open();
            using var command = connection.CreateCommand();
            command.CommandText = """
                UPDATE memories SET embedding = $embedding, embedding_model = $model, embedding_dim = $dim
                WHERE id = $id AND content = $content AND (embedding IS NULL OR embedding_model IS NOT $model);
                """;
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$content", content);
            AddVectorParameters(command, vector);
            count += command.ExecuteNonQuery();
        }

        return count;
    }

    private (long Id, double Similarity, bool ExactText)? FindDuplicate(
        SqliteConnection connection,
        SqliteTransaction transaction,
        string content,
        float[]? vector,
        string? repo,
        string? scope)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            SELECT id, content, embedding, embedding_model FROM memories
            WHERE repo IS $repo COLLATE NOCASE AND scope IS $scope COLLATE NOCASE;
            """;
        command.Parameters.AddWithValue("$repo", (object?)repo ?? DBNull.Value);
        command.Parameters.AddWithValue("$scope", (object?)scope ?? DBNull.Value);
        using var reader = command.ExecuteReader();

        var normalized = NormalizeText(content);
        long? bestId = null;
        var bestSimilarity = options.DuplicateSimilarity;
        while (reader.Read())
        {
            var id = reader.GetInt64(0);
            if (NormalizeText(reader.GetString(1)) == normalized)
            {
                return (id, 1.0, true);
            }

            if (vector is null || reader.IsDBNull(2) || reader.IsDBNull(3) || reader.GetString(3) != embedder.ModelId)
            {
                continue;
            }

            var existing = ToVector((byte[])reader.GetValue(2));
            if (existing.Length != vector.Length)
            {
                continue;
            }

            var similarity = TensorPrimitives.CosineSimilarity(vector, existing);
            if (similarity >= bestSimilarity)
            {
                bestSimilarity = similarity;
                bestId = id;
            }
        }

        return bestId is { } best ? (best, bestSimilarity, false) : null;
    }

    private void UpdateRow(
        SqliteConnection connection,
        SqliteTransaction? transaction,
        long id,
        string content,
        MemoryKind kind,
        string? tags,
        float[]? vector,
        DateTimeOffset now)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            UPDATE memories
            SET content = $content, kind = $kind, tags = COALESCE($tags, tags), updated_at = $now,
                embedding = $embedding, embedding_model = $model, embedding_dim = $dim
            WHERE id = $id;
            """;
        command.Parameters.AddWithValue("$id", id);
        command.Parameters.AddWithValue("$content", content);
        command.Parameters.AddWithValue("$kind", kind.ToString());
        command.Parameters.AddWithValue("$tags", (object?)tags ?? DBNull.Value);
        command.Parameters.AddWithValue("$now", now.ToString("O"));
        AddVectorParameters(command, vector);
        command.ExecuteNonQuery();
    }

    private void AddVectorParameters(SqliteCommand command, float[]? vector)
    {
        command.Parameters.AddWithValue("$embedding", vector is null ? DBNull.Value : MemoryMarshal.AsBytes(vector.AsSpan()).ToArray());
        command.Parameters.AddWithValue("$model", vector is null ? DBNull.Value : embedder.ModelId);
        command.Parameters.AddWithValue("$dim", vector is null ? DBNull.Value : vector.Length);
    }

    private static Dictionary<long, int> KeywordRanks(SqliteConnection connection, string query, string? scope)
    {
        var ranks = new Dictionary<long, int>();
        var match = BuildFtsQuery(query);
        if (match is null)
        {
            return ranks;
        }

        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT m.id FROM memories_fts f
            JOIN memories m ON m.id = f.rowid
            WHERE memories_fts MATCH $match AND ($scope IS NULL OR m.scope = $scope COLLATE NOCASE)
            ORDER BY bm25(memories_fts)
            LIMIT 200;
            """;
        command.Parameters.AddWithValue("$match", match);
        command.Parameters.AddWithValue("$scope", (object?)scope ?? DBNull.Value);
        using var reader = command.ExecuteReader();
        var rank = 1;
        while (reader.Read())
        {
            ranks[reader.GetInt64(0)] = rank++;
        }

        return ranks;
    }

    private List<(MemoryRecord Record, float[]? Vector)> LoadCandidates(SqliteConnection connection, string? scope)
    {
        using var command = connection.CreateCommand();
        command.CommandText = $"""
            SELECT {RecordColumns}, embedding, embedding_model FROM memories
            WHERE $scope IS NULL OR scope = $scope COLLATE NOCASE;
            """;
        command.Parameters.AddWithValue("$scope", (object?)scope ?? DBNull.Value);
        using var reader = command.ExecuteReader();
        var candidates = new List<(MemoryRecord, float[]?)>();
        while (reader.Read())
        {
            var vector = !reader.IsDBNull(12) && !reader.IsDBNull(13) && reader.GetString(13) == embedder.ModelId
                ? ToVector((byte[])reader.GetValue(12))
                : null;
            candidates.Add((ReadRecord(reader), vector));
        }

        return candidates;
    }

    private void MarkRecalled(SqliteConnection connection, IEnumerable<long> ids)
    {
        var now = timeProvider.GetUtcNow().ToString("O");
        foreach (var id in ids)
        {
            using var command = connection.CreateCommand();
            command.CommandText = "UPDATE memories SET last_recalled_at = $now, recall_count = recall_count + 1 WHERE id = $id;";
            command.Parameters.AddWithValue("$now", now);
            command.Parameters.AddWithValue("$id", id);
            command.ExecuteNonQuery();
        }
    }

    private static MemoryRecord? Get(SqliteConnection connection, long id, SqliteTransaction? transaction = null)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = $"SELECT {RecordColumns} FROM memories WHERE id = $id;";
        command.Parameters.AddWithValue("$id", id);
        return ReadRecords(command).FirstOrDefault();
    }

    private static List<MemoryRecord> ReadRecords(SqliteCommand command)
    {
        using var reader = command.ExecuteReader();
        var records = new List<MemoryRecord>();
        while (reader.Read())
        {
            records.Add(ReadRecord(reader));
        }

        return records;
    }

    private static MemoryRecord ReadRecord(SqliteDataReader reader) => new(
        reader.GetInt64(0),
        reader.GetString(1),
        Enum.TryParse<MemoryKind>(reader.GetString(2), out var kind) ? kind : MemoryKind.Note,
        reader.IsDBNull(3) ? null : reader.GetString(3),
        reader.IsDBNull(4) ? null : reader.GetString(4),
        reader.IsDBNull(5) ? null : reader.GetString(5),
        DateTimeOffset.Parse(reader.GetString(6)),
        DateTimeOffset.Parse(reader.GetString(7)),
        reader.IsDBNull(8) ? null : DateTimeOffset.Parse(reader.GetString(8)),
        reader.GetInt32(9),
        reader.IsDBNull(10) ? null : reader.GetString(10),
        reader.IsDBNull(11) ? null : reader.GetInt64(11));

    private HandoffRecord? GetHandoff(SqliteConnection connection, SqliteTransaction? transaction, long id)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = $"SELECT {HandoffColumns} FROM handoffs WHERE id = $id;";
        command.Parameters.AddWithValue("$id", id);
        return ReadHandoffs(command).FirstOrDefault();
    }

    private List<HandoffRecord> ReadHandoffs(SqliteCommand command)
    {
        var expiredBefore = timeProvider.GetUtcNow() - options.HandoffExpiry;
        using var reader = command.ExecuteReader();
        var handoffs = new List<HandoffRecord>();
        while (reader.Read())
        {
            var updatedAt = DateTimeOffset.Parse(reader.GetString(14));
            var status = reader.GetString(1) switch
            {
                "closed" => HandoffStatus.Closed,
                "superseded" => HandoffStatus.Superseded,
                _ => updatedAt < expiredBefore ? HandoffStatus.Expired : HandoffStatus.Open,
            };
            handoffs.Add(new HandoffRecord(
                reader.GetInt64(0),
                status,
                ReadText(reader, 2),
                ReadText(reader, 3),
                ReadText(reader, 4),
                reader.GetString(5),
                ReadText(reader, 6),
                ReadText(reader, 7),
                ReadText(reader, 8),
                ReadText(reader, 9),
                ReadText(reader, 10),
                ReadText(reader, 11),
                reader.IsDBNull(12) ? null : reader.GetInt64(12),
                DateTimeOffset.Parse(reader.GetString(13)),
                updatedAt,
                reader.IsDBNull(15) ? null : DateTimeOffset.Parse(reader.GetString(15))));
        }

        return handoffs;
    }

    private static string? ReadText(SqliteDataReader reader, int ordinal) =>
        reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);

    private static void AddKeyParameters(SqliteCommand command, string? repo, string? branch, string? workItem)
    {
        command.Parameters.AddWithValue("$repo", (object?)repo ?? DBNull.Value);
        command.Parameters.AddWithValue("$branch", (object?)branch ?? DBNull.Value);
        command.Parameters.AddWithValue("$workItem", (object?)workItem ?? DBNull.Value);
    }

    private static string? NormalizeWorkItem(string? workItem) =>
        Normalize(Normalize(workItem)?.TrimStart('#'));

    private static float[] ToVector(byte[] bytes) => MemoryMarshal.Cast<byte, float>(bytes).ToArray();

    private static readonly HashSet<string> StopWords =
    [
        "a", "an", "and", "are", "as", "at", "be", "by", "can", "did", "do", "does", "for", "from", "how", "i", "in",
        "is", "it", "my", "of", "on", "or", "our", "should", "that", "the", "this", "to", "was", "we", "what", "when",
        "where", "which", "who", "why", "with", "you",
    ];

    // Prefix matching only for longer terms, so short terms such as "pr" do not match "prefers".
    internal static string? BuildFtsQuery(string query)
    {
        var terms = Regex.Matches(query, @"[\p{L}\p{N}_]{2,}")
            .Select(match => match.Value.ToLowerInvariant())
            .Where(term => !StopWords.Contains(term))
            .Distinct()
            .Take(32)
            .Select(term => term.Length >= 4 ? $"\"{term}\"*" : $"\"{term}\"")
            .ToList();
        return terms.Count == 0 ? null : string.Join(" OR ", terms);
    }

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static void EnsureNoSecrets(params string?[] values)
    {
        foreach (var value in values)
        {
            if (value is not null && SecretDetector.FindReason(value) is { } reason)
            {
                throw new InvalidOperationException($"Refusing to store content that looks like a secret ({reason}).");
            }
        }
    }

    private static string NormalizeText(string value)
    {
        var builder = new StringBuilder(value.Length);
        foreach (var character in value.ToLowerInvariant())
        {
            if (char.IsLetterOrDigit(character))
            {
                builder.Append(character);
            }
        }

        return builder.ToString();
    }
}

public static partial class SecretDetector
{
    private static readonly (string Reason, Regex Pattern)[] Patterns =
    [
        ("private key", PrivateKey()),
        ("GitHub token", GitHubToken()),
        ("AWS access key", AwsKey()),
        ("Slack token", SlackToken()),
        ("JWT", Jwt()),
        ("connection string credential", ConnectionString()),
        ("SAS signature", SasSignature()),
        ("credential assignment", CredentialAssignment()),
    ];

    public static string? FindReason(string content) =>
        Patterns.FirstOrDefault(pattern => pattern.Pattern.IsMatch(content)).Reason;

    [GeneratedRegex(@"-----BEGIN [A-Z ]*PRIVATE KEY-----")]
    private static partial Regex PrivateKey();

    [GeneratedRegex(@"\b(gh[pousr]_[A-Za-z0-9]{30,}|github_pat_[A-Za-z0-9_]{40,})\b")]
    private static partial Regex GitHubToken();

    [GeneratedRegex(@"\b(AKIA|ASIA)[0-9A-Z]{16}\b")]
    private static partial Regex AwsKey();

    [GeneratedRegex(@"\bxox[abprs]-[A-Za-z0-9-]{10,}")]
    private static partial Regex SlackToken();

    [GeneratedRegex(@"\beyJ[A-Za-z0-9_-]{10,}\.eyJ[A-Za-z0-9_-]{10,}\.[A-Za-z0-9_-]{10,}")]
    private static partial Regex Jwt();

    [GeneratedRegex(@"(AccountKey|SharedAccessKey|Password|Pwd)\s*=\s*[^;\s]{6,}", RegexOptions.IgnoreCase)]
    private static partial Regex ConnectionString();

    [GeneratedRegex(@"[?&]sig=[A-Za-z0-9%+/=]{20,}")]
    private static partial Regex SasSignature();

    [GeneratedRegex(@"\b(api[_-]?key|secret|token|password|passwd|client[_-]?secret)\b\s*[:=]\s*['""]?[A-Za-z0-9_\-+/=.]{12,}", RegexOptions.IgnoreCase)]
    private static partial Regex CredentialAssignment();
}
