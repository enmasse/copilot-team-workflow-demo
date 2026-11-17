using Microsoft.AI.Foundry.Local;
using Microsoft.Extensions.Logging;

namespace CopilotMemory;

public sealed class FoundryEmbedder : IEmbedder, IAsyncDisposable
{
    private const string QueryInstruction =
        "Instruct: Given a question or topic, retrieve stored notes, decisions and preferences that are relevant to it\nQuery: ";

    private readonly string modelAlias;
    private readonly string? modelCacheDir;
    private readonly ILogger logger;
    private readonly SemaphoreSlim gate = new(1, 1);
    private readonly Task initialization;
    private IModel? model;
    private EmbeddingsSession? session;

    public FoundryEmbedder(string modelAlias, string? modelCacheDir, ILogger logger)
    {
        this.modelAlias = modelAlias;
        this.modelCacheDir = modelCacheDir;
        this.logger = logger;
        initialization = Task.Run(InitializeAsync);
    }

    public string ModelId => modelAlias;

    public bool IsReady => session is not null;

    public string Status { get; private set; } = "starting";

    public Task WhenInitialized => initialization;

    public async Task<float[]?> TryEmbedAsync(string text, bool isQuery, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (session is null)
        {
            return null;
        }

        await gate.WaitAsync(cancellationToken);
        try
        {
            using var request = new Request();
            request.AddItem(new TextItem(isQuery ? QueryInstruction + text : text));
            using var response = await session.ProcessRequestAsync(request, cancellationToken);
            return ((TensorItem)response.GetItem(0)).ToArray<float>();
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogWarning(exception, "Embedding failed; falling back to keyword search.");
            return null;
        }
        finally
        {
            gate.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            await initialization;
        }
        catch
        {
            // Initialization errors are already logged.
        }

        session?.Dispose();
        if (model is not null)
        {
            try
            {
                await model.UnloadAsync();
            }
            catch (Exception exception)
            {
                logger.LogDebug(exception, "Unloading the embedding model failed.");
            }
        }

        gate.Dispose();
    }

    private static readonly Lock ManagerLock = new();
    private static Task? managerCreation;

    private static Task EnsureManagerAsync(string? modelCacheDir, ILogger logger)
    {
        lock (ManagerLock)
        {
            var configuration = new Configuration
            {
                AppName = "copilot-memory",
                LogLevel = Microsoft.AI.Foundry.Local.LogLevel.Warning,
                ModelCacheDir = string.IsNullOrWhiteSpace(modelCacheDir) ? null : modelCacheDir,
                DisableNonessentialTelemetry = true,
            };

            return managerCreation ??= FoundryLocalManager.CreateAsync(configuration, logger);
        }
    }

    private async Task InitializeAsync()
    {
        try
        {
            await EnsureManagerAsync(modelCacheDir, logger);

            var catalog = await FoundryLocalManager.Instance.GetCatalogAsync();
            var candidate = await catalog.GetModelAsync(modelAlias)
                ?? throw new InvalidOperationException($"Embedding model '{modelAlias}' was not found in the Foundry Local catalog.");

            Status = "loading";
            await LoadBestVariantAsync(candidate);
            model = candidate;
            session = new EmbeddingsSession(candidate);
            Status = "ready";
            logger.LogInformation("Embedding model {Model} is ready.", candidate.Id);
        }
        catch (Exception exception)
        {
            Status = $"unavailable: {exception.Message}";
            logger.LogError(exception, "Foundry Local initialization failed; memory recall uses keyword search only.");
        }
    }

    // Prefer variants already in the cache (the default variant first) and skip any whose execution
    // provider is not registered, such as a CUDA variant without CUDA; download only when nothing cached loads.
    private async Task LoadBestVariantAsync(IModel candidate)
    {
        var defaultVariant = candidate.Variants.FirstOrDefault(variant => variant.Id == candidate.Id);
        var ordered = candidate.Variants.OrderByDescending(variant => variant.Id == candidate.Id).ToList();

        foreach (var variant in ordered)
        {
            if (!await variant.IsCachedAsync())
            {
                continue;
            }

            try
            {
                candidate.SelectVariant(variant);
                await candidate.LoadAsync();
                return;
            }
            catch (FoundryLocalException exception)
            {
                logger.LogWarning("Cached variant {Variant} could not be loaded: {Reason}", variant.Id, exception.Message);
            }
        }

        if (defaultVariant is not null)
        {
            candidate.SelectVariant(defaultVariant);
        }

        Status = "downloading";
        await candidate.DownloadAsync(_ => { });
        Status = "loading";
        await candidate.LoadAsync();
    }
}
