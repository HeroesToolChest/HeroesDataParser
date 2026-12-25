namespace HeroesDataParser.Infrastructure;

public class CASCStorageService : ICASCStorageService
{
    private const string TACTLibLogFileName = "tactlib.log";
    private const string TACTLibLogCategory = "TACTLib";

    private readonly ILogger<CASCStorageService> _logger;
    private readonly ILogger _tactLibLogger;
    private readonly IAnsiConsole _console;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly CDNCacheOptions _cdnCacheOptions;

    public CASCStorageService(ILogger<CASCStorageService> logger, ILoggerFactory loggerFactory, IAnsiConsole console, IHttpClientFactory httpClientFactory, IOptions<CDNCacheOptions> cdnCacheOptions)
    {
        _logger = logger;
        _tactLibLogger = loggerFactory.CreateLogger(TACTLibLogCategory);
        _console = console;
        _httpClientFactory = httpClientFactory;
        _cdnCacheOptions = cdnCacheOptions.Value;
    }

    public CASCStorageConfig GetCASCConfig(StorageLoadOptions storageLoadOptions)
    {
        CASCStorageConfig cascConfig = storageLoadOptions.Type switch
        {
            StorageType.Game => HeroesLoader.GetCASCConfig(storageLoadOptions.Path!),
            StorageType.Online => HeroesLoader.GetOnlineCASCConfig(storageLoadOptions.Ptr),
            _ => throw new InvalidOperationException($"Storage type {storageLoadOptions.Type} is not a CASC storage."),
        };

        // does nothing for an online storage, which downloads every file
        cascConfig.DownloadMissingLocalFiles = storageLoadOptions.DownloadMissing;

        cascConfig.LogFilePath = Path.Combine(SerilogLogging.LogDirectoryPath, TACTLibLogFileName);
        cascConfig.LogLevels = GetTACTLibLogLevels();

        // with no cache directory the downloaded files are not kept; the directory is not created then
        if (_cdnCacheOptions.Enabled)
        {
            cascConfig.CacheDirectory = AppPaths.GetDirectory(Constants.CDNCacheDirectory);

            // pruned when the storage is disposed
            cascConfig.CacheMaxSize = _cdnCacheOptions.MaxSizeBytes;
            cascConfig.CacheMaxUnusedAge = _cdnCacheOptions.MaxUnusedAge;
        }

        return cascConfig;
    }

    public async Task<HeroesDataVersion?> GetVersion(CASCStorageConfig cascConfig, CancellationToken cancellationToken = default)
    {
        string? versionName = await HeroesLoader.GetCASCVersionAsync(cascConfig, _httpClientFactory.CreateClient(Constants.HttpClientBlizzard), cancellationToken);

        return cascConfig.GetHeroesDataVersion(versionName);
    }

    public async Task<CASCStorage> Open(CASCStorageConfig cascConfig, CancellationToken cancellationToken = default)
    {
        CASCStorage? cascStorage = null;

        await _console.Progress()
            .Columns(
            [
                new TaskDescriptionColumn(),
                new ProgressBarColumn(),
                new PercentageColumn(),
            ])
            .StartAsync(async ctx =>
            {
                Dictionary<ProgressStage, ProgressTask> progressTasksByStage = [];

                if (!cascConfig.IsOnline)
                    progressTasksByStage[ProgressStage.LocalIndexes] = ctx.AddTask("Loading Local Indexes");
                else
                    progressTasksByStage[ProgressStage.CDNIndexes] = ctx.AddTask("Loading CDN Indexes");

                progressTasksByStage[ProgressStage.Encoding] = ctx.AddTask("Loading Encoding");
                progressTasksByStage[ProgressStage.Root] = ctx.AddTask("Loading Root");
                progressTasksByStage[ProgressStage.ListFile] = ctx.AddTask("Loading ListFile");

                foreach (ProgressTask progressTask in progressTasksByStage.Values.Skip(1))
                    progressTask.IsIndeterminate = true;

                Progress<ProgressInfo> progress = new(p =>
                {
                    if (!progressTasksByStage.TryGetValue(p.Stage, out ProgressTask? progressTask))
                        return;

                    progressTask.IsIndeterminate = false;
                    progressTask.Value = p.Percentage;
                });

                string httpClientName = cascConfig.IsOnline ? Constants.HttpClientBlizzard : Constants.HttpClientBlizzardMissingFiles;

                cascStorage = await HeroesLoader.OpenCASCStorageAsync(cascConfig, _httpClientFactory.CreateClient(httpClientName), progress, cancellationToken);

                // the last report of a stage may not be at 100%, so complete them all
                foreach (ProgressTask progressTask in progressTasksByStage.Values)
                {
                    progressTask.IsIndeterminate = false;
                    progressTask.Value = progressTask.MaxValue;
                }
            });

        _logger.LogInformation("Opened CASC storage {Product} version {Version} with {FileCount} files", cascStorage!.Product, cascStorage.VersionName, cascStorage.FileCount);

        return cascStorage;
    }

    // maps the levels enabled for the TACTLib category (Serilog MinimumLevel, or its "TACTLib" override) to TACTLib's log levels
    private TACTLib.LogLevels GetTACTLibLogLevels()
    {
        TACTLib.LogLevels logLevels = TACTLib.LogLevels.None;

        if (_tactLibLogger.IsEnabled(LogLevel.Debug))
            logLevels |= TACTLib.LogLevels.Debug;
        if (_tactLibLogger.IsEnabled(LogLevel.Information))
            logLevels |= TACTLib.LogLevels.Info;
        if (_tactLibLogger.IsEnabled(LogLevel.Warning))
            logLevels |= TACTLib.LogLevels.Warn;
        if (_tactLibLogger.IsEnabled(LogLevel.Error))
            logLevels |= TACTLib.LogLevels.Error;

        return logLevels;
    }
}
