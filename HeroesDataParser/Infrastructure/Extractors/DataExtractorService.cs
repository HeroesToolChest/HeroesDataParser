using Serilog.Context;

namespace HeroesDataParser.Infrastructure.Extractors;

public class DataExtractorService : IDataExtractorService
{
    private readonly ILogger<DataExtractorService> _logger;
    private readonly RootOptions _options;
    private readonly IAnsiConsole _console;
    private readonly IHeroesStormLoaderService _heroesStormLoaderService;
    private readonly IParsingConfigurationService _parsingConfigurationService;
    private readonly IResultSummaryService _resultSummaryService;
    private readonly Stopwatch _stopwatch = new();

    public DataExtractorService(
        ILogger<DataExtractorService> logger,
        IOptions<RootOptions> options,
        IAnsiConsole console,
        IHeroesStormLoaderService heroesStormLoaderService,
        IParsingConfigurationService parsingConfigurationService,
        IResultSummaryService resultSummaryService)
    {
        _logger = logger;
        _options = options.Value;
        _console = console;
        _heroesStormLoaderService = heroesStormLoaderService;
        _parsingConfigurationService = parsingConfigurationService;
        _resultSummaryService = resultSummaryService;
    }

    public SortedDictionary<string, TElement> Extract<TElement, TParser>(TParser parser, Map? map = null)
        where TElement : IElementObject
        where TParser : IDataParser<TElement>
    {
        ConcurrentDictionary<string, TElement> parsedItems = new(StringComparer.Ordinal);

        int totalCount = ExtractInternal<TElement, TParser>(parser, typeof(TElement).Name, map, (id, element) =>
        {
            // a dropped duplicate still counts in the total, so the summary shows a warning; this says why
            if (!parsedItems.TryAdd(id, element))
                _logger.LogWarning("Duplicate id {ElementId} for data object type {DataObjectType}, not adding", id, parser.DataObjectType);
        });

        DisplayExtractionSummary(totalCount, parsedItems.Count, parser.DataObjectType, map);

        return new SortedDictionary<string, TElement>(parsedItems, StringComparer.Ordinal);
    }

    public SortedDictionary<int, string> ExtractAbilLinks(IAbilLinkParser parser, Map? map = null)
    {
        _stopwatch.Restart();

        _logger.LogDebug("Starting data extractor for data object type {DataObjectType}", parser.DataObjectType);
        DisplayExtractionStart(parser.DataObjectType, map);

        SortedDictionary<int, string> idsByAbilLink = [];
        int totalCount;

        try
        {
            idsByAbilLink = parser.Parse();

            // every ability link that has an id is parsed, so the count is the total
            totalCount = idsByAbilLink.Count;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error parsing data object type {DataObjectType}", parser.DataObjectType);

            // they are parsed all at once, so how many there are is unknown; counted as one, so the failure is in the summary
            totalCount = 1;
        }

        _stopwatch.Stop();
        _logger.LogDebug("Data extractor complete for data object type {DataObjectType}", parser.DataObjectType);

        DisplayExtractionSummary(totalCount, idsByAbilLink.Count, parser.DataObjectType, map);

        return idsByAbilLink;
    }

    private int ExtractInternal<TElement, TParser>(TParser parser, string nameOfElement, Map? map, Action<string, TElement> itemAdder)
        where TElement : IElementObject
        where TParser : IDataParser<TElement>
    {
        _stopwatch.Restart();

        _logger.LogDebug("Starting data extractor for data object type {DataObjectType}", parser.DataObjectType);
        DisplayExtractionStart(nameOfElement, map);

        IEnumerable<string> elementIds = _heroesStormLoaderService.HeroesLoader.StormCatalog.GetElementIds(parser.DataObjectType);

        List<string> itemIds = [.. _parsingConfigurationService.FilterAllowedItems(nameOfElement, elementIds).Order(StringComparer.Ordinal)];

        _logger.LogDebug("Element ids: {@ItemIds}", itemIds);

        int totalCount = 0;

        // the same for every item, so it is pushed once
        using IDisposable localeLogProperty = LogContext.PushProperty("Locale", _options.CurrentLocale);

        Parallel.ForEach(itemIds, new ParallelOptions() { MaxDegreeOfParallelism = _options.Threads }, id =>
        {
            Interlocked.Increment(ref totalCount);

            using (LogContext.PushProperty("Id", id))
            {
                try
                {
                    TElement? element = parser.Parse(id);
                    if (element is not null)
                    {
                        itemAdder.Invoke(element.Id, element);
                    }
                    else
                    {
                        Interlocked.Decrement(ref totalCount);
                        _logger.LogTrace("Return is null, Id {id} not adding", id);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error parsing id {Id} for data object type {DataObjectType}", id, parser.DataObjectType);
                }
            }
        });

        _stopwatch.Stop();
        _logger.LogDebug("Data extractor complete for data object type {DataObjectType}", parser.DataObjectType);

        return totalCount;
    }

    // tagged with the locale and the map, since the headers that name them scroll out of view
    private void DisplayExtractionStart(string name, Map? map)
    {
        if (!IsDisplayed(map))
            return;

        _console.Markup($"{ParsingContextFormatter.GetTag(_options.CurrentLocale, map?.Id)} ");
        _console.Write($"Parsing '{name}' data...");
    }

    // a map has one line for all of its data types, unless the map details are displayed
    private bool IsDisplayed(Map? map) => map is null || _options.ShowMapDetails;

    private void DisplayExtractionSummary(int totalCount, int parsedItemsCount, string dataObjectType, Map? map)
    {
        if (totalCount < 1)
        {
            if (IsDisplayed(map))
                _console.MarkupLine("[yellow]No items found to parse[/]");
        }
        else
        {
            // the id is the untranslated title, so a map has the same name in every locale
            _resultSummaryService.AddSummaryDataItem(dataObjectType, parsedItemsCount, totalCount, _options.CurrentLocale, map?.Id);

            if (!IsDisplayed(map))
                return;

            if (parsedItemsCount == totalCount)
                _console.MarkupInterpolated($"{parsedItemsCount} / {totalCount}");
            else
                _console.MarkupInterpolated($"[yellow]:warning:  {parsedItemsCount} / {totalCount}[/]");

            _console.WriteLine($" (in {(int)_stopwatch.Elapsed.TotalSeconds}s {_stopwatch.Elapsed.Milliseconds:0}ms)");
        }
    }
}
