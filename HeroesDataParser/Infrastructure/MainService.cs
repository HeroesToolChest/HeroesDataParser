namespace HeroesDataParser.Infrastructure;

public class MainService : IMainService
{
    private readonly ILogger<MainService> _logger;
    private readonly RootOptions _options;
    private readonly IAnsiConsole _console;
    private readonly IMainLocalePreProcessor _mainLocalePreProcess;
    private readonly IMainLocaleProcessor _mainLocaleProcess;
    private readonly IImageWriterService _imageWriterService;
    private readonly IHeroesStormLoaderService _heroesStormLoaderService;
    private readonly IResultSummaryService _resultSummaryService;

    private readonly Stopwatch _stopwatch = new();

    public MainService(
        ILogger<MainService> logger,
        IOptions<RootOptions> options,
        IAnsiConsole console,
        IMainLocalePreProcessor mainLocalePreProcess,
        IMainLocaleProcessor mainLocaleProcess,
        IImageWriterService imageWriterService,
        IHeroesStormLoaderService heroesStormLoaderService,
        IResultSummaryService resultSummaryService)
    {
        _logger = logger;
        _options = options.Value;
        _console = console;
        _mainLocalePreProcess = mainLocalePreProcess;
        _mainLocaleProcess = mainLocaleProcess;
        _imageWriterService = imageWriterService;
        _heroesStormLoaderService = heroesStormLoaderService;
        _resultSummaryService = resultSummaryService;
    }

    public async Task Start(CancellationToken cancellationToken = default)
    {
        long startTimestamp = Stopwatch.GetTimestamp();
        int count = 1;

        if (_options.LocalizedText == LocalizedTextOption.Extract)
            _options.IsLocalizedExtractFirstRun = true;

        try
        {
            foreach (StormLocale locale in _options.Localizations)
            {
                cancellationToken.ThrowIfCancellationRequested();

                _mainLocalePreProcess.Run();

                _options.CurrentLocale = locale;
                _logger.LogDebug("Localization: {Locale}", locale);

                // set apart from the previous locale's output, the first locale already has a blank line above it from the loading
                if (count > 1)
                    _console.WriteLine();

                _console.Write(new Rule($"[[ [DarkSeaGreen3_1]Locale: {locale}[/] ... [LightSkyBlue3_1]{count} of {_options.Localizations.Count}[/] ]]")
                {
                    Justification = Justify.Left,
                });

                // a cancel stops the loading between files (and for an online storage, its downloads)
                LoadGameStrings(cancellationToken);

                // a cancel that came after the last gamestrings file is acted on here, before the locale's data is parsed
                cancellationToken.ThrowIfCancellationRequested();

                await _mainLocaleProcess.Run(cancellationToken);

                _options.IsLocalizedExtractFirstRun = false;

                count++;
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // the files already written are kept; the images are not written, since their data was not all parsed
            _resultSummaryService.IsCancelled = true;
            _resultSummaryService.TotalParsingTime = Stopwatch.GetElapsedTime(startTimestamp);

            _logger.LogWarning("Data parsing cancelled");
            _console.WriteLine();
            _console.MarkupLine("[yellow]Data parsing cancelled[/]");

            return;
        }

        // write out all images
        await _imageWriterService.Write(cancellationToken);

        _resultSummaryService.TotalParsingTime = Stopwatch.GetElapsedTime(startTimestamp);
    }

    private void LoadGameStrings(CancellationToken cancellationToken)
    {
        _logger.LogDebug("Loading gamestrings...");
        _console.Write("Loading gamestrings...");

        _stopwatch.Restart();
        _heroesStormLoaderService.HeroesLoader.LoadGameStrings(_options.CurrentLocale, cancellationToken);
        _stopwatch.Stop();

        _logger.LogDebug("GameStrings {Locale} loaded", _options.CurrentLocale);
        _console.WriteLine($"{_heroesStormLoaderService.HeroesLoader.GetCountOfGameStringsFiles()} text files (in {(int)_stopwatch.Elapsed.TotalSeconds}s {_stopwatch.Elapsed.Milliseconds:0}ms)");
    }
}
