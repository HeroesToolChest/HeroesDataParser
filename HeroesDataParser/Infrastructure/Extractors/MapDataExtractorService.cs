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

    // whether the line of the current map was started and not ended, only when the map details are not displayed
    private bool _isMapLineOpen;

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
                    long mapStartTimestamp = Stopwatch.GetTimestamp();
                    int currentSummaryDataItemCount = _resultSummaryService.SummaryDataItems.Count;
                    (int currentFilesWritten, int currentFilesTotal) = GetFileCounts();

                    if (_options.ShowMapDetails)
                        DisplayMapHeader(mapTitle, mapNumber, mapTitles.Count);
                    else
                        StartMapLine(mapTitle, mapNumber, mapTitles);

                    // a cancel stops the loading between files (and for an online storage, its downloads)
                    _heroesStormLoaderService.HeroesLoader.LoadMapMod(mapTitle, cancellationToken);

                    if (_options.ShowMapDetails)
                    {
                        _console.MarkupLineInterpolated($"{_heroesStormLoaderService.HeroesLoader.GetCountOfXmlDataFiles() - currentXmlCount,6} xml files loaded");
                        _console.MarkupLineInterpolated($"{_heroesStormLoaderService.HeroesLoader.GetCountOfFontStyleFiles() - currentFontStyleCount,6} storm style files loaded");
                        _console.MarkupLineInterpolated($"{_heroesStormLoaderService.HeroesLoader.GetCountOfGameStringsFiles() - currentGameStringCount,6} gamestring files loaded");
                    }

                    Map? map = null;

                    try
                    {
                        map = _mapDataParser.Parse(mapTitle);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error parsing map title {MapTitle}", mapTitle);
                        EndMapLine("[yellow]:warning:  Failed to parse, check logs for more details[/]");
                        continue;
                    }

                    if (map is not null)
                    {
                        parsedMaps.Add(mapTitle, map);

                        if (_options.DisableMapSpecificJson)
                        {
                            _logger.LogWarning("Map specific JSON generation is disabled, skipping data processors for {MapId}", mapTitle);
                            EndMapLine($"({FormatElapsed(Stopwatch.GetElapsedTime(mapStartTimestamp))})");
                            continue;
                        }

                        _logger.LogDebug("Running data processors for {MapId}", mapTitle);

                        await dataParsers.Invoke(map);

                        _logger.LogDebug("Completed data processors for {MapId}", mapTitle);

                        (int filesWritten, int filesTotal) = GetFileCounts();

                        EndMapLine(GetMapResult(
                            [.. _resultSummaryService.SummaryDataItems.Skip(currentSummaryDataItemCount)],
                            filesWritten - currentFilesWritten,
                            filesTotal - currentFilesTotal,
                            Stopwatch.GetElapsedTime(mapStartTimestamp)));
                    }
                    else
                    {
                        totalCount--;
                        _logger.LogTrace("Return is null, map title {MapTitle} not adding", mapTitle);
                        EndMapLine("[yellow]No map data found, skipped[/]");
                    }
                }
            }
        }
        finally
        {
            // also when a cancel or an error ends the loop early, so the last map's data does not stay loaded over the base data
            _heroesStormLoaderService.HeroesLoader.UnloadMapMod();

            // so what is displayed next is not on the line of the map that was stopped
            EndMapLine(string.Empty);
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

        _resultSummaryService.AddSummaryDataItem(Constants.MapDataSummaryName, parsedMaps.Count, totalCount, stormLocale: _options.CurrentLocale);

        string message = $"{parsedMaps.Count} / {totalCount} ({FormatElapsed(_stopwatch.Elapsed)})";
        if (parsedMaps.Count == totalCount)
            _console.MarkupLine(message);
        else
            _console.MarkupLineInterpolated($"[yellow]:warning:  {message}[/]");

        return parsedMaps;
    }

    private static string FormatElapsed(TimeSpan elapsed) => $"{(int)elapsed.TotalSeconds}s {elapsed.Milliseconds:0}ms";

    private static string FormatCount(int count, string name) => $"{count} {name}{(count == 1 ? string.Empty : "s")}";

    private (int Written, int Total) GetFileCounts() =>
        (_resultSummaryService.JsonDataFilesWritten + _resultSummaryService.GameStringFilesWritten,
        _resultSummaryService.JsonDataFilesTotal + _resultSummaryService.GameStringFilesTotal);

    private void DisplayMapHeader(string mapTitle, int mapNumber, int mapCount)
    {
        _console.WriteLine();
        _console.Write(new Rule(ParsingContextFormatter.GetMapHeader(mapTitle, mapNumber, mapCount, _options.CurrentLocale, _options.Localizations))
        {
            Justification = Justify.Left,
        });

        _console.MarkupLineInterpolated($"[DarkSeaGreen2]{(_options.StorageLoad.Type == StorageType.Online ? "Downloading" : "Loading")} '{mapTitle}' mod[/]...");
    }

    // written before the map is loaded, so the map that is being worked on is always displayed
    private void StartMapLine(string mapTitle, int mapNumber, List<string> mapTitles)
    {
        // set the maps apart from the base data
        if (mapNumber == 1)
            _console.WriteLine();

        string number = $"{mapNumber}".PadLeft($"{mapTitles.Count}".Length);
        string title = mapTitle.PadRight(mapTitles.Max(x => x.Length));

        _console.Markup($"{ParsingContextFormatter.GetTag(_options.CurrentLocale)} [LightSkyBlue3_1]{number}/{mapTitles.Count}[/] [DarkSeaGreen2]{Markup.Escape(title)}[/] ");
        _isMapLineOpen = true;
    }

    private void EndMapLine(string resultMarkup)
    {
        if (!_isMapLineOpen)
            return;

        _console.MarkupLine(resultMarkup);
        _isMapLineOpen = false;
    }

    private string GetMapResult(List<SummaryDataItem> dataItems, int filesWritten, int filesTotal, TimeSpan elapsed)
    {
        string fileName = _options.MapSpecificWriterJsonOutputType == MapSpecificWriterJsonOutputType.Patch ? "patch file" : "file";

        List<string> results = [FormatCount(dataItems.Count, "type"), FormatCount(filesWritten, fileName)];

        // the only data types that are named are the ones that were not all parsed
        foreach (SummaryDataItem dataItem in dataItems.Where(x => x.ParseCount.Parsed < x.ParseCount.Total))
        {
            results.Add($"[yellow]:warning:  {Markup.Escape(dataItem.Name)} {dataItem.ParseCount.Parsed} / {dataItem.ParseCount.Total}[/]");
        }

        if (filesWritten < filesTotal)
            results.Add($"[yellow]:warning:  {FormatCount(filesTotal - filesWritten, fileName)} not written[/]");

        return $"{string.Join(", ", results)} ({FormatElapsed(elapsed)})";
    }
}
