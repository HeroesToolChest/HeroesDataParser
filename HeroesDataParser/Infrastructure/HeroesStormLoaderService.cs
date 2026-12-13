namespace HeroesDataParser.Infrastructure;

public class HeroesStormLoaderService : IHeroesStormLoaderService, IDisposable
{
    private readonly ILogger<HeroesStormLoaderService> _logger;
    private readonly RootOptions _options;
    private readonly IAnsiConsole _console;
    private readonly ICustomConfigurationService _customConfigurationService;
    private readonly ICASCStorageService _cascStorageService;
    private readonly Stopwatch _stopwatch = new();

    private HeroesLoader? _heroesLoader;
    private CASCStorage? _cascStorage;

    public HeroesStormLoaderService(
        ILogger<HeroesStormLoaderService> logger,
        IOptions<RootOptions> options,
        IAnsiConsole console,
        ICustomConfigurationService customConfigurationService,
        ICASCStorageService cascStorageService)
    {
        _logger = logger;
        _options = options.Value;
        _console = console;
        _customConfigurationService = customConfigurationService;
        _cascStorageService = cascStorageService;
    }

    public HeroesLoader HeroesLoader => _heroesLoader ?? throw new InvalidOperationException("The heroes data has not been loaded.");

    public async Task Load(LoadedConfiguration preloadData, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Loading heroes data...");

        if (!preloadData.HasCascStorageConfig && !preloadData.HasModsInfoFile)
        {
            _logger.LogCritical("No valid preload data found to load from.");
            _console.Markup("[red]Error: No valid preload data found to load from.[/]");
            Environment.Exit(1);
            return;
        }

        await ExecuteLoader(preloadData, cancellationToken);

        // opening the storage can finish even after a cancel, so it is checked before the much longer loading of the storm mods
        cancellationToken.ThrowIfCancellationRequested();

        // the storm mods are loaded with the token, so a cancel stops them between files (and for an online storage, its downloads)
        await ExecuteDataLoading(cancellationToken);

        // a cancel that came after the last storm mod file is acted on here, before anything is parsed or written
        cancellationToken.ThrowIfCancellationRequested();

        _console.MarkupLineInterpolated($"{HeroesLoader.GetCountOfXmlDataFiles(),6} xml files loaded");
        _console.MarkupLineInterpolated($"{HeroesLoader.GetCountOfFontStyleFiles(),6} storm style files loaded");
        _console.MarkupLineInterpolated($"[green bold]Loading completed in {_stopwatch.Elapsed.TotalSeconds:0.####} seconds[/]");
        _console.WriteLine();
    }

    public void Dispose()
    {
        _cascStorage?.Dispose();
        _cascStorage = null;

        GC.SuppressFinalize(this);
    }

    private async Task ExecuteLoader(LoadedConfiguration preloadData, CancellationToken cancellationToken)
    {
        _stopwatch.Start();

        if (_options.StorageLoad.Type == StorageType.Mods && preloadData.HasModsInfoFile)
        {
            _logger.LogInformation("Loading heroes data by extracted mods directory");
            _console.MarkupLine("[gold1 bold]Loading from extracted 'mods' directory[/]...");

            _heroesLoader = HeroesLoader.LoadWithFile(_options.StorageLoad.Path!, preloadData.ModsInfoFile);
        }
        else if (preloadData.HasCascStorageConfig)
        {
            if (_options.StorageLoad.Type == StorageType.Game)
            {
                _logger.LogInformation("Loading heroes data by game storage");
                _console.MarkupLine("[gold1 bold]Loading from local CASC storage[/]...");
            }
            else
            {
                _logger.LogInformation("Downloading heroes data by online storage");
                _console.MarkupLine("[gold1 bold]Downloading from online CASC storage[/]");
            }

            // the storage stays open (owned by this service) as the loader reads its files from it
            _cascStorage = await _cascStorageService.Open(preloadData.CascStorageConfig, cancellationToken);
            _heroesLoader = HeroesLoader.LoadWithCASC(_cascStorage);
        }

        _stopwatch.Stop();

        if (_heroesLoader is null)
            throw new InvalidOperationException("Failed to load from casc or file.");

        _console.MarkupLineInterpolated($"Load time: {_stopwatch.Elapsed.TotalSeconds:0.####} seconds");
        _console.WriteLine();
    }

    private async Task ExecuteDataLoading(CancellationToken cancellationToken)
    {
        await _console.Status()
            .Spinner(Spinner.Known.Default)
            .SpinnerStyle(Style.Parse("yellow bold"))
            .StartAsync("[yellow bold]Initializing[/]", async ctx =>
            {
                _logger.LogInformation("Loading data from stormmods...");

                if (_options.StorageLoad.Type == StorageType.Online)
                    _console.MarkupLine("Loading data from stormmods (this might take a while)...");
                else
                    _console.MarkupLine("Loading data from stormmods...");

                _stopwatch.Restart();

                await Task.Run(() =>
                {
                    HeroesLoader.LoadStormMods(cancellationToken);
                    LoadCustomStormMod(cancellationToken);
                });

                _stopwatch.Stop();
            });

        _logger.LogInformation("Heroes data loaded");
    }

    private void LoadCustomStormMod(CancellationToken cancellationToken)
    {
        IReadOnlyList<string> files = _customConfigurationService.SelectedCustomDataFilePaths;

        if (files.Count < 1)
        {
            _logger.LogInformation("No custom configuration files found");
            return;
        }

        _console.MarkupLine("Loading data from custommods...");

        ManualModLoader manualModLoader = new("hdp");

        foreach (string filePath in files)
        {
            if (!Path.Exists(filePath))
            {
                _logger.LogWarning("Custom configuration file {FilePath} does not exist", filePath);
                continue;
            }

            XDocument xDoc = XDocument.Load(filePath);
            if (xDoc.Root is null)
            {
                _logger.LogWarning("Custom configuration file {FilePath} root does not exist", filePath);
                continue;
            }

            manualModLoader.AddElements(xDoc.Root.Elements());
        }

        HeroesLoader.LoadCustomMod(manualModLoader, cancellationToken);
    }
}
