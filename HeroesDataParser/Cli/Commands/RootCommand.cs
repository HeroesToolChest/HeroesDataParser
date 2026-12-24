namespace HeroesDataParser.Cli.Commands;

public class RootCommand : AsyncCommand<RootSettings>
{
    private readonly ILogger<RootCommand> _logger;
    private readonly RootOptions _options;
    private readonly HttpClientOptions _httpClientOptions;
    private readonly CDNCacheOptions _cdnCacheOptions;
    private readonly IAnsiConsole _console;
    private readonly IPreLoaderService _preLoaderService;
    private readonly IMainService _mainService;
    private readonly IPostCleanupService _postCleanupService;
    private readonly IResultSummaryService _resultSummaryService;

    public RootCommand(
        ILogger<RootCommand> logger,
        IOptions<RootOptions> options,
        IOptions<HttpClientOptions> httpClientOptions,
        IOptions<CDNCacheOptions> cdnCacheOptions,
        IAnsiConsole console,
        IPreLoaderService preLoaderService,
        IMainService mainService,
        IPostCleanupService postCleanupService,
        IResultSummaryService resultSummaryService)
    {
        _logger = logger;
        _options = options.Value;
        _httpClientOptions = httpClientOptions.Value;
        _cdnCacheOptions = cdnCacheOptions.Value;
        _console = console;
        _preLoaderService = preLoaderService;
        _mainService = mainService;
        _postCleanupService = postCleanupService;
        _resultSummaryService = resultSummaryService;
    }

    public override async Task<int> ExecuteAsync(CommandContext context, RootSettings settings, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Starting {CommandName}", nameof(RootCommand));

        SetOptions(settings);

        _httpClientOptions.TimeoutSeconds = settings.HttpTimeout;

        CDNCacheSettingsHelpers.SetOptions(settings, _cdnCacheOptions);

        try
        {
            if (_options.ShowHeroesVersion)
            {
                _console.WriteLine(await _preLoaderService.GetHeroesVersion(cancellationToken));
                return 0;
            }

            _console.MarkupLine("~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~");
            _console.MarkupLine($"[bold]{Constants.AppName} v{AppVersion.GetAppVersion()}[/]");
            _console.MarkupLine("  --[link]https://github.com/HeroesToolChest/HeroesDataParser[/]");
            _console.MarkupLine("~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~");
            _console.WriteLine();

            await _preLoaderService.Load(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // cancelled before anything was written
            _logger.LogWarning("Loading cancelled");
            _console.MarkupLine("[yellow]Loading cancelled[/]");

            return 1;
        }

        await _mainService.Start(cancellationToken);
        _postCleanupService.Start();
        _resultSummaryService.PrintSummary();

        // cancelled is set by the services that stopped early, so a cancel that came after all the files were written is not counted
        if (_resultSummaryService.IsCancelled || _resultSummaryService.HasFailures)
            return 1;

        // finished and the output is usable, but some of the data items or images are missing
        return _resultSummaryService.HasWarnings ? 2 : 0;
    }

    private void SetOptions(RootSettings settings)
    {
        _options.StorageLoad.Type = settings.StorageType;
        _options.StorageLoad.Path = settings.StorageDirectory?.FullName;
        _options.StorageLoad.Ptr = settings.IsPtr;

        _options.ShowHeroesVersion = settings.ShowHeroesVersion;

        if (settings.OutputDirectory is not null)
            _options.OutputDirectory = settings.OutputDirectory.FullName;
        else
            _options.OutputDirectory = ".";

        if (!string.IsNullOrWhiteSpace(settings.SetHeroesVersion) && HeroesDataVersion.TryParse(settings.SetHeroesVersion, out HeroesDataVersion? heroesDataVersion))
        {
            _options.HeroesVersion.Major = heroesDataVersion.Major;
            _options.HeroesVersion.Minor = heroesDataVersion.Minor;
            _options.HeroesVersion.Revision = heroesDataVersion.Revision;
            _options.HeroesVersion.Build = heroesDataVersion.Build;
            _options.HeroesVersion.IsPtr = heroesDataVersion.IsPtr;
        }
        else
        {
            _options.HeroesVersion.Major = -1;
            _options.HeroesVersion.Minor = -1;
            _options.HeroesVersion.Revision = -1;
            _options.HeroesVersion.Build = -1;
            _options.HeroesVersion.IsPtr = true;
        }

        foreach (string extractor in settings.Extractors)
        {
            ParseExtractor(extractor);
        }

        if (settings.StormLocales.Length > 0)
            _options.Localizations.Clear();

        if (settings.StormLocales.Any(x => x.Equals("all", StringComparison.OrdinalIgnoreCase)))
        {
            foreach (StormLocale stormLocale in Enum.GetValues<StormLocale>())
            {
                _options.Localizations.Add(stormLocale);
            }
        }
        else
        {
            foreach (string locale in settings.StormLocales)
            {
                if (Enum.TryParse(locale, true, out StormLocale stormLocale))
                    _options.Localizations.Add(stormLocale);
            }
        }

        _options.GameStringText.Type = settings.GameStringTextType;
        _options.GameStringText.ReplaceFontConstantVars = settings.GameStringReplaceConstantVars;
        _options.GameStringText.ReplaceFontStylesVars = settings.GameStringReplaceStyleVars;
        _options.GameStringText.PreserveFontConstantVars = settings.GameStringPreserveConstantVars;
        _options.GameStringText.PreserveFontStyleVars = settings.GameStringPreserveStyleVars;
        _options.GameStringText.RemoveLevelExpressions = settings.GameStringRemoveLevelExpressions;

        if (settings.GameStringPreserveConstantVars || settings.GameStringPreserveStyleVars)
            _options.GameStringText.ReplaceFontStylesVars = true;

        _options.LocalizedText = settings.LocalizedTextOption;
        _options.DisableMapSpecificJson = settings.DisableMapSpecificJson;
        _options.MapSpecificWriterJsonOutputType = settings.MapSpecificWriterJsonOutputType;
        _options.AllowEmptyMapSpecificPatchFiles = settings.AllowEmptyMapSpecificPatchFiles;
        _options.AllowEmptyMapSpecificDirectories = settings.AllowEmptyMapSpecificDirectories;
        _options.ShowLoadedCustomConfigFiles = settings.ShowLoadedCustomConfigFiles;
        _options.ShowMapDetails = settings.ShowMapDetails;
        _options.JsonIndent = !settings.DisableJsonIndent;
        _options.Threads = settings.Threads;
    }

    private void ParseExtractor(ReadOnlySpan<char> extractor)
    {
        Span<Range> keyPair = stackalloc Range[2];

        extractor.Split(keyPair, ':', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        ReadOnlySpan<char> key = extractor[keyPair[0]];
        ReadOnlySpan<char> imageValue = extractor[keyPair[1]]; // images

        if (!Enum.TryParse(key, true, out ExtractDataOptions extractorName))
            return;

        if (extractorName == ExtractDataOptions.All)
        {
            foreach (ExtractDataOptions option in Enum.GetValues<ExtractDataOptions>())
            {
                if (option == ExtractDataOptions.None || option == ExtractDataOptions.All)
                    continue;

                _options.Extractors[option] = new ExtractorOptions()
                {
                    IsEnabled = true,
                    Images = !imageValue.IsEmpty && option != ExtractDataOptions.AbilLink, // should already be validated, abil links have no images
                };
            }

            return;
        }

        _options.Extractors[extractorName] = new ExtractorOptions()
        {
            IsEnabled = true,
            Images = !imageValue.IsEmpty, // should already be validated
        };
    }
}