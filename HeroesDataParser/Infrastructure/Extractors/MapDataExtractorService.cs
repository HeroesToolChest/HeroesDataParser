using Serilog.Context;

namespace HeroesDataParser.Infrastructure.Extractors;

public class MapDataExtractorService : IMapDataExtractorService
{
    private readonly ILogger<MapDataExtractorService> _logger;
    private readonly RootOptions _options;
    private readonly IAnsiConsole _console;
    private readonly IHeroesStormLoaderService _heroesStormLoaderService;
    private readonly IDataParser<Map> _mapDataParser;
    private readonly IResultSummaryService _resultSummaryService;
    private readonly Stopwatch _stopwatch = new();

    public MapDataExtractorService(
        ILogger<MapDataExtractorService> logger,
        IOptions<RootOptions> options,
        IAnsiConsole console,
        IHeroesStormLoaderService heroesStormLoaderService,
        IDataParser<Map> mapDataParser,
        IResultSummaryService resultSummaryService)
    {
        _logger = logger;
        _options = options.Value;
        _console = console;
        _heroesStormLoaderService = heroesStormLoaderService;
        _mapDataParser = mapDataParser;
        _resultSummaryService = resultSummaryService;
    }

    public async Task<SortedDictionary<string, Map>> Extract(Func<Map, Task> dataParsers, CancellationToken cancellationToken = default)
    {
        _stopwatch.Restart();

        int currentXmlCount = _heroesStormLoaderService.HeroesLoader.GetCountOfXmlDataFiles();
        int currentFontStyleCount = _heroesStormLoaderService.HeroesLoader.GetCountOfFontStyleFiles();
        int currentGameStringCount = _heroesStormLoaderService.HeroesLoader.GetCountOfGameStringsFiles();

        _logger.LogDebug("Starting data extractor for data object type {DataObjectType}", _mapDataParser.DataObjectType);

        SortedDictionary<string, Map> parsedMaps = new(StringComparer.Ordinal);

        // the first call loads the depot cache (for an online storage it downloads it), which a cancel stops
        List<string> mapTitles = [.. _heroesStormLoaderService.HeroesLoader.GetMapTitles(cancellationToken).OrderBy(x => x)];

        _logger.LogDebug("Map ids: {@MapIds}", mapTitles);

        int totalCount = 0;

        // the position in the map titles, which unlike the total also counts the maps that are not added
        int mapNumber = 0;

        try
        {
            foreach (string mapTitle in mapTitles)
            {
                // a cancel during the previous map's data parsers is acted on before the next map is loaded
                cancellationToken.ThrowIfCancellationRequested();

                totalCount++;
                mapNumber++;

                using (LogContext.PushProperty("MapId", mapTitle))
                {
                    _console.WriteLine();
                    _console.Write(new Rule(ParsingContextFormatter.GetMapHeader(mapTitle, mapNumber, mapTitles.Count, _options.CurrentLocale, _options.Localizations))
                    {
                        Justification = Justify.Left,
                    });

                    _console.MarkupLineInterpolated($"[DarkSeaGreen2]{(_options.StorageLoad.Type == StorageType.Online ? "Downloading" : "Loading")} '{mapTitle}' mod[/]...");

                    // a cancel stops the loading between files (and for an online storage, its downloads)
                    _heroesStormLoaderService.HeroesLoader.LoadMapMod(mapTitle, cancellationToken);

                    _console.MarkupLineInterpolated($"{_heroesStormLoaderService.HeroesLoader.GetCountOfXmlDataFiles() - currentXmlCount,6} xml files loaded");
                    _console.MarkupLineInterpolated($"{_heroesStormLoaderService.HeroesLoader.GetCountOfFontStyleFiles() - currentFontStyleCount,6} storm style files loaded");
                    _console.MarkupLineInterpolated($"{_heroesStormLoaderService.HeroesLoader.GetCountOfGameStringsFiles() - currentGameStringCount,6} gamestring files loaded");

                    Map? map = null;

                    try
                    {
                        map = _mapDataParser.Parse(mapTitle);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error parsing map title {MapTitle}", mapTitle);
                        continue;
                    }

                    if (map is not null)
                    {
                        parsedMaps.Add(mapTitle, map);

                        if (_options.DisableMapSpecificJson)
                        {
                            _logger.LogWarning("Map specific JSON generation is disabled, skipping data processors for {MapId}", mapTitle);
                            continue;
                        }

                        _logger.LogDebug("Running data processors for {MapId}", mapTitle);

                        await dataParsers.Invoke(map);

                        _logger.LogDebug("Completed data processors for {MapId}", mapTitle);
                    }
                    else
                    {
                        totalCount--;
                        _logger.LogTrace("Return is null, map title {MapTitle} not adding", mapTitle);
                    }
                }
            }
        }
        finally
        {
            // also when a cancel or an error ends the loop early, so the last map's data does not stay loaded over the base data
            _heroesStormLoaderService.HeroesLoader.UnloadMapMod();
        }

        _stopwatch.Stop();
        _logger.LogDebug("Map data extractor complete for data object type {DataObjectType}", _mapDataParser.DataObjectType);

        if (totalCount < 1)
        {
            _console.MarkupLine("[yellow]No map items found to parse[/]");
            _console.WriteLine();

            return parsedMaps;
        }

        // not part of the last map, so it is set apart from that map's output
        _console.WriteLine();
        _console.Markup($"{ParsingContextFormatter.GetTag(_options.CurrentLocale, "(all maps)")} Finished parsing map data...");

        _resultSummaryService.AddSummaryDataItem("MapData", parsedMaps.Count, totalCount, stormLocale: _options.CurrentLocale);

        string message = $"{parsedMaps.Count} / {totalCount} ({(int)_stopwatch.Elapsed.TotalSeconds}s {_stopwatch.Elapsed.Milliseconds:0}ms)";
        if (parsedMaps.Count == totalCount)
            _console.MarkupLine(message);
        else
            _console.MarkupLineInterpolated($"[yellow]:warning:  {message}[/]");

        return parsedMaps;
    }
}
