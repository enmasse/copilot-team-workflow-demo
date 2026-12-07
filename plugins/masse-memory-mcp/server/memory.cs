#!/usr/bin/env dotnet
#:package ModelContextProtocol@2.4.0
#:package Microsoft.Extensions.Hosting@11.0.0
#:package Microsoft.Data.Sqlite@11.0.0
#:package Microsoft.AI.Foundry.Local@2.4.1
#:property PublishAot=false
#:property SelfContained=true
#:property RuntimeIdentifier=win-x64
#:property TreatWarningsAsErrors=true
#:property WarningsNotAsErrors=NU1901;NU1902;NU1903;NU1904
#:include MemoryStore.cs
#:include Embedder.cs

using System.ComponentModel;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using CopilotMemory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ModelContextProtocol;
using ModelContextProtocol.Server;

var settings = MemorySettings.Load();
var builder = Host.CreateApplicationBuilder(args.Where(arg => !MemoryCli.IsCommand(arg)).ToArray());
builder.Logging.ClearProviders();
builder.Logging.AddConsole(options => options.LogToStandardErrorThreshold = LogLevel.Trace);
builder.Logging.SetMinimumLevel(LogLevel.Information);

builder.Services.AddSingleton(settings);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton(provider =>
    new FoundryEmbedder(settings.EmbeddingModel, settings.ModelCacheDir, provider.GetRequiredService<ILoggerFactory>().CreateLogger("Foundry")));
builder.Services.AddSingleton<IEmbedder>(provider => provider.GetRequiredService<FoundryEmbedder>());
builder.Services.AddSingleton(provider => new MemoryStore(
    settings.DatabasePath,
    provider.GetRequiredService<IEmbedder>(),
    provider.GetRequiredService<TimeProvider>()));
builder.Services
    .AddMcpServer(options => options.ServerInfo = new() { Name = "copilot-memory", Version = "1.0.0" })
    .WithStdioServerTransport()
    .WithTools<MemoryTools>();

using var host = builder.Build();

if (args.Length > 0 && MemoryCli.IsCommand(args[0]))
{
    return await MemoryCli.RunAsync(args, host.Services);
}

host.Services.GetRequiredService<FoundryEmbedder>();
await host.RunAsync();
return 0;

public sealed record MemorySettings(string DatabasePath, string EmbeddingModel, string? ModelCacheDir)
{
    public static MemorySettings Load()
    {
        var root = Environment.GetEnvironmentVariable("COPILOT_MEMORY_HOME")
            ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".copilot", "memory");
        var databasePath = Path.Combine(root, "data", "memory.db");
        var model = "qwen3-embedding-0.6b";
        string? modelCacheDir = null;

        var configPath = Path.Combine(root, "data", "config.json");
        if (File.Exists(configPath))
        {
            using var document = JsonDocument.Parse(File.ReadAllText(configPath));
            if (document.RootElement.TryGetProperty("embeddingModel", out var modelElement) && modelElement.GetString() is { Length: > 0 } configuredModel)
            {
                model = configuredModel;
            }

            if (document.RootElement.TryGetProperty("databasePath", out var pathElement) && pathElement.GetString() is { Length: > 0 } configuredPath)
            {
                databasePath = Environment.ExpandEnvironmentVariables(configuredPath);
            }

            if (document.RootElement.TryGetProperty("modelCacheDir", out var cacheElement) && cacheElement.GetString() is { Length: > 0 } configuredCache)
            {
                modelCacheDir = Environment.ExpandEnvironmentVariables(configuredCache);
            }
        }

        return new MemorySettings(databasePath, model, modelCacheDir);
    }
}

[McpServerToolType]
public sealed class MemoryTools(MemoryStore store, FoundryEmbedder embedder)
{
    private const string PossibleDuplicateMessage =
        "Not stored: a similar memory already exists in the same repo and scope. The newer statement is not necessarily "
        + "more accurate. Show the existing memory to the user and ask whether to replace it (memory_update with its id), "
        + "keep both (memory_remember with allowDuplicate=true), or keep only the existing memory.";

    [McpServerTool(Name = "memory_remember", Destructive = false)]
    [Description("""
        Store a durable personal memory (decision, preference, fact or note) that should be recalled in future sessions.
        Store only what the user agreed to remember or explicitly asked to remember. Never store secrets, credentials,
        customer data, or sensitive personal data. Existing memories are never overwritten: status "exists" means the
        same text is already stored; status "possible_duplicate" means nothing was stored and the similar existing memory
        is returned, so show it to the user and ask before replacing it with memory_update or keeping both with allowDuplicate.
        Recalled memories may be sent to the model provider as part of the conversation.
        """)]
    public async Task<string> RememberAsync(
        [Description("The memory as one concise, self-contained statement.")] string content,
        [Description("One of: fact, decision, preference, note.")] string kind = "note",
        [Description("Repository identity without credentials, preferably a git remote. Omit for memories that apply everywhere.")] string? repo = null,
        [Description("Optional topic, e.g. 'testing' or 'pull requests'.")] string? scope = null,
        [Description("Optional comma-separated keywords.")] string? tags = null,
        [Description("Store as a separate memory even when a similar one exists. Use only after the user chose to keep both.")] bool allowDuplicate = false,
        [Description("Your own Copilot session ID, when known, recorded as where this memory came from. The server cannot detect it.")] string? sourceSessionId = null,
        [Description("ID of the handoff this memory was concluded from, for example after memory_handoff_close.")] long? sourceHandoffId = null,
        CancellationToken cancellationToken = default)
    {
        var parsedKind = ParseKind(kind);
        try
        {
            var result = await store.RememberAsync(
                content,
                parsedKind,
                RepoName.Normalize(repo),
                scope,
                tags,
                allowDuplicate,
                new MemorySource(sourceSessionId, sourceHandoffId),
                cancellationToken);
            return result.Outcome switch
            {
                RememberOutcome.PossibleDuplicate => Json(new RememberResponse(
                    "possible_duplicate",
                    ToDto(result.Memory, null, result.Similarity is { } similarity ? Math.Round(similarity, 3) : null),
                    result.Embedded,
                    PossibleDuplicateMessage)),
                RememberOutcome.Exists => Json(new RememberResponse(
                    "exists",
                    ToDto(result.Memory, null, null),
                    result.Embedded,
                    "Not stored: the same statement is already stored. The existing memory was not changed.")),
                _ => Json(new RememberResponse("stored", ToDto(result.Memory, null, null), result.Embedded, null)),
            };
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            throw new McpException(exception.Message, exception);
        }
    }

    [McpServerTool(Name = "memory_recall", Destructive = false)]
    [Description("""
        Search personal long-term memory with hybrid semantic and keyword search. Call it at the start of a task with the
        repository and topic, and before making a decision the user may already have made. Memories from the given repo rank higher.
        """)]
    public async Task<string> RecallAsync(
        [Description("What you want to know, in natural language.")] string query,
        [Description("Current repository identity without credentials, preferably a git remote. Used to rank that repo's memories higher.")] string? repo = null,
        [Description("Optional topic filter.")] string? scope = null,
        [Description("Maximum number of results (1-50).")] int top = 5,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            throw new McpException("Query is empty.");
        }

        if (top is < 1 or > 50)
        {
            throw new McpException("The result limit must be between 1 and 50.");
        }

        var result = await store.RecallAsync(
            query,
            RepoName.Normalize(repo),
            scope,
            top,
            cancellationToken);
        return Json(new RecallResponse(
            result.SemanticSearch ? "hybrid" : $"keyword-only (embeddings {embedder.Status})",
            result.Hits.Select(hit => ToDto(hit.Memory, Math.Round(hit.Score, 5), hit.Similarity is { } s ? Math.Round(s, 3) : null)).ToList()));
    }

    [McpServerTool(Name = "memory_list", ReadOnly = true)]
    [Description("List stored memories, newest first, optionally filtered by repo, scope or kind.")]
    public string List(
        string? repo = null,
        string? scope = null,
        [Description("One of: fact, decision, preference, note.")] string? kind = null,
        [Description("Maximum number of results (1-500).")] int limit = 50)
    {
        if (limit is < 1 or > 500)
        {
            throw new McpException("The result limit must be between 1 and 500.");
        }

        MemoryKind? parsedKind = kind is null ? null : ParseKind(kind);
        var (total, embedded) = store.Stats();
        return Json(new ListResponse(
            total,
            embedded,
            embedder.Status,
            store.List(RepoName.Normalize(repo), scope, parsedKind, limit).Select(memory => ToDto(memory, null, null)).ToList()));
    }

    [McpServerTool(Name = "memory_update", Destructive = true)]
    [Description("Replace the content of an existing memory, for example when a decision changed or the user chose to replace a possible duplicate. Ask the user first.")]
    public async Task<string> UpdateAsync(long id, string content, CancellationToken cancellationToken = default)
    {
        try
        {
            var updated = await store.UpdateAsync(id, content, cancellationToken);
            return updated is null
                ? throw new McpException($"Memory {id} was not found.")
                : Json(ToDto(updated, null, null));
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            throw new McpException(exception.Message, exception);
        }
    }

    [McpServerTool(Name = "memory_forget", Destructive = true)]
    [Description("Permanently delete a memory by id. Ask the user first unless they asked for it.")]
    public string Forget(long id) =>
        store.Forget(id)
            ? Json(new StatusResponse($"Memory {id} deleted."))
            : throw new McpException($"Memory {id} was not found.");

    [McpServerTool(Name = "memory_reindex")]
    [Description("Compute embeddings for memories that have none or were embedded with a different model.")]
    public async Task<string> ReindexAsync(CancellationToken cancellationToken = default)
    {
        if (!embedder.IsReady)
        {
            throw new McpException($"Embedding model is not ready ({embedder.Status}).");
        }

        var count = await store.ReindexAsync(cancellationToken);
        return Json(new StatusResponse($"Embedded {count} memories."));
    }

    private const string ExpiredMessage =
        "This handoff has had no update for more than 30 days. Confirm with the user that it still applies before resuming; "
        + "then save a fresh handoff or close it.";

    private const string CloseMessage =
        "Handoff closed. Review it for durable conclusions: decisions with their reasons, verified facts, and troubleshooting "
        + "lessons. Propose them to the user and wait for approval; store only the approved ones with memory_remember, passing "
        + "sourceHandoffId and your sourceSessionId. Do not store progress, next steps, or other temporary state as memories.";

    [McpServerTool(Name = "memory_handoff_save", Destructive = false)]
    [Description("""
        Save a session handoff so later sessions can resume the work. Handoffs are kept apart from memories and are not
        returned by memory_recall. Key it by workItem, or by repo and branch. Each save is a full snapshot: it supersedes the
        open handoff for the same key, which stays as history. Open handoffs expire after 30 days without a save.
        Never include secrets, credentials, customer data, or sensitive personal data.
        """)]
    public string HandoffSave(
        [Description("What the work is trying to achieve.")] string goal,
        [Description("Status: what is done and what is in progress.")] string? progress = null,
        [Description("Decisions made so far, with reasons.")] string? decisions = null,
        [Description("Concrete next steps.")] string? nextSteps = null,
        [Description("Unresolved questions or blockers.")] string? openQuestions = null,
        [Description("Relevant links (PRs, work items, documents, files), without credentials.")] string? links = null,
        [Description("Repository identity without credentials, preferably a git remote. Required with branch when there is no workItem.")] string? repo = null,
        [Description("Branch name. Required with repo when there is no workItem.")] string? branch = null,
        [Description("Work item ID, for example an Azure DevOps ID.")] string? workItem = null,
        [Description("Your own Copilot session ID, when known. The server cannot detect it.")] string? sessionId = null)
    {
        try
        {
            var result = store.SaveHandoff(new HandoffDraft(
                goal,
                progress,
                decisions,
                nextSteps,
                openQuestions,
                links,
                RepoName.Normalize(repo),
                branch,
                workItem,
                sessionId));
            return Json(new HandoffResponse(
                "saved",
                ToDto(result.Handoff),
                result.Superseded.Count > 0 ? result.Superseded.ToList() : null,
                null));
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            throw new McpException(exception.Message, exception);
        }
    }

    [McpServerTool(Name = "memory_handoff_load", ReadOnly = true)]
    [Description("""
        Load a session handoff by id, or the latest open handoff for a workItem or for a repo and branch. Call it at the
        start of a task to resume earlier work. Status "not_found" means there is nothing to resume.
        """)]
    public string HandoffLoad(
        [Description("Handoff id. When given, the other filters are ignored and any status is returned.")] long? id = null,
        [Description("Repository identity without credentials, preferably a git remote.")] string? repo = null,
        string? branch = null,
        [Description("Work item ID. Takes precedence over repo and branch.")] string? workItem = null)
    {
        try
        {
            var handoff = id is { } handoffId
                ? store.GetHandoff(handoffId)
                : store.FindOpenHandoff(RepoName.Normalize(repo), branch, workItem);
            return handoff is null
                ? Json(new HandoffResponse("not_found", null, null, null))
                : Json(new HandoffResponse(
                    "found",
                    ToDto(handoff),
                    null,
                    handoff.Status == HandoffStatus.Expired ? ExpiredMessage : null));
        }
        catch (ArgumentException exception)
        {
            throw new McpException(exception.Message, exception);
        }
    }

    [McpServerTool(Name = "memory_handoff_list", ReadOnly = true)]
    [Description("List session handoffs, newest first, optionally filtered by repo and status.")]
    public string HandoffList(
        [Description("Repository identity without credentials, preferably a git remote.")] string? repo = null,
        [Description("One of: open (default), expired, closed, superseded, all.")] string status = "open",
        [Description("Maximum number of results (1-500).")] int limit = 20)
    {
        if (limit is < 1 or > 500)
        {
            throw new McpException("The result limit must be between 1 and 500.");
        }

        HandoffStatus? parsedStatus = status.Trim().ToLowerInvariant() switch
        {
            "open" => HandoffStatus.Open,
            "expired" => HandoffStatus.Expired,
            "closed" => HandoffStatus.Closed,
            "superseded" => HandoffStatus.Superseded,
            "all" => null,
            _ => throw new McpException("Unknown status. Use open, expired, closed, superseded or all."),
        };
        return Json(new HandoffListResponse(
            store.ListHandoffs(RepoName.Normalize(repo), parsedStatus, limit).Select(ToDto).ToList()));
    }

    [McpServerTool(Name = "memory_handoff_close", Destructive = false)]
    [Description("""
        Close an open or expired handoff when its work is finished or abandoned, and return its content. Afterwards, propose
        durable conclusions from it to the user and store only the approved ones with memory_remember and provenance.
        """)]
    public string HandoffClose(long id)
    {
        try
        {
            var closed = store.CloseHandoff(id) ?? throw new McpException($"Handoff {id} was not found.");
            return Json(new HandoffResponse("closed", ToDto(closed), null, CloseMessage));
        }
        catch (InvalidOperationException exception)
        {
            throw new McpException(exception.Message, exception);
        }
    }

    internal static HandoffDto ToDto(HandoffRecord handoff) => new(
        handoff.Id,
        handoff.Status.ToString().ToLowerInvariant(),
        handoff.Repo,
        handoff.Branch,
        handoff.WorkItem,
        handoff.Goal,
        handoff.Progress,
        handoff.Decisions,
        handoff.NextSteps,
        handoff.OpenQuestions,
        handoff.Links,
        handoff.SourceSessionId,
        handoff.SupersedesId,
        FormatTime(handoff.CreatedAt),
        FormatTime(handoff.UpdatedAt),
        handoff.ClosedAt is { } closedAt ? FormatTime(closedAt) : null);

    private static string FormatTime(DateTimeOffset value) =>
        value.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", System.Globalization.CultureInfo.InvariantCulture);

    internal static MemoryDto ToDto(MemoryRecord memory, double? score, double? similarity) => new(
        memory.Id,
        memory.Content,
        memory.Kind.ToString().ToLowerInvariant(),
        memory.Repo,
        memory.Scope,
        memory.Tags,
        memory.UpdatedAt.ToString("yyyy-MM-dd"),
        score,
        similarity,
        memory.SourceSessionId,
        memory.SourceHandoffId);

    internal static string Json<T>(T value) =>
        JsonSerializer.Serialize(value, (System.Text.Json.Serialization.Metadata.JsonTypeInfo<T>)MemoryJsonContext.Default.GetTypeInfo(typeof(T))!);

    private static MemoryKind ParseKind(string value) =>
        value.Trim().ToLowerInvariant() switch
        {
            "fact" => MemoryKind.Fact,
            "decision" => MemoryKind.Decision,
            "preference" => MemoryKind.Preference,
            "note" => MemoryKind.Note,
            _ => throw new McpException("Unknown kind. Use fact, decision, preference or note."),
        };
}

public static class RepoName
{
    public static string? Normalize(string? repo)
    {
        if (string.IsNullOrWhiteSpace(repo))
        {
            return null;
        }

        var name = repo.Trim().TrimEnd('/', '\\');
        if (Uri.TryCreate(name, UriKind.Absolute, out var uri) && !string.IsNullOrEmpty(uri.Host))
        {
            var host = uri.IsDefaultPort ? uri.Host : $"{uri.Host}:{uri.Port}";
            name = $"{host}{uri.AbsolutePath}";
        }
        else
        {
            var at = name.IndexOf('@');
            var colon = at < 0 ? -1 : name.IndexOf(':', at + 1);
            if (colon > at + 1)
            {
                name = $"{name[(at + 1)..colon]}/{name[(colon + 1)..]}";
            }
        }

        name = name.TrimEnd('/', '\\');
        return name.EndsWith(".git", StringComparison.OrdinalIgnoreCase) ? name[..^4] : name;
    }
}

public static class MemoryCli
{
    private static readonly string[] Commands = ["version", "warmup", "stats", "recall", "list"];

    public static bool IsCommand(string arg) => Commands.Contains(arg, StringComparer.OrdinalIgnoreCase);

    public static async Task<int> RunAsync(string[] args, IServiceProvider services)
    {
        if (args[0].Equals("version", StringComparison.OrdinalIgnoreCase))
        {
            var informationalVersion = typeof(MemoryCli).Assembly
                .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
                .InformationalVersion ?? "unknown";
            Console.WriteLine(informationalVersion.Split('+')[0]);
            return 0;
        }

        var embedder = services.GetRequiredService<FoundryEmbedder>();
        var store = services.GetRequiredService<MemoryStore>();
        var tools = new MemoryTools(store, embedder);
        await embedder.WhenInitialized;

        switch (args[0].ToLowerInvariant())
        {
            case "warmup":
                Console.WriteLine($"Embedding model {embedder.ModelId}: {embedder.Status}");
                Console.WriteLine($"Reindexed {await store.ReindexAsync(CancellationToken.None)} memories.");
                return embedder.IsReady ? 0 : 1;
            case "stats":
                var (total, embedded) = store.Stats();
                Console.WriteLine($"Memories: {total}, embedded: {embedded}, model: {embedder.ModelId} ({embedder.Status})");
                return 0;
            case "recall":
                Console.WriteLine(await tools.RecallAsync(string.Join(' ', args.Skip(1))));
                return 0;
            default:
                Console.WriteLine(tools.List());
                return 0;
        }
    }
}

public sealed record MemoryDto(
    long Id,
    string Content,
    string Kind,
    string? Repo,
    string? Scope,
    string? Tags,
    string Updated,
    double? Score,
    double? Similarity,
    string? SourceSessionId = null,
    long? SourceHandoffId = null);

public sealed record HandoffDto(
    long Id,
    string Status,
    string? Repo,
    string? Branch,
    string? WorkItem,
    string Goal,
    string? Progress,
    string? Decisions,
    string? NextSteps,
    string? OpenQuestions,
    string? Links,
    string? SessionId,
    long? SupersedesId,
    string Created,
    string Updated,
    string? Closed);

public sealed record HandoffResponse(string Status, HandoffDto? Handoff, List<long>? Superseded, string? Message);

public sealed record HandoffListResponse(List<HandoffDto> Handoffs);

public sealed record RememberResponse(string Status, MemoryDto Memory, bool Embedded, string? Message);

public sealed record RecallResponse(string Mode, List<MemoryDto> Memories);

public sealed record ListResponse(int Total, int Embedded, string EmbeddingStatus, List<MemoryDto> Memories);

public sealed record StatusResponse(string Status);

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(MemoryDto))]
[JsonSerializable(typeof(RememberResponse))]
[JsonSerializable(typeof(RecallResponse))]
[JsonSerializable(typeof(ListResponse))]
[JsonSerializable(typeof(StatusResponse))]
[JsonSerializable(typeof(HandoffResponse))]
[JsonSerializable(typeof(HandoffListResponse))]
internal sealed partial class MemoryJsonContext : JsonSerializerContext;
