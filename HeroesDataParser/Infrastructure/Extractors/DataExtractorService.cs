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

        int totalCount = ExtractInternal<TElement, TParser>(parser, typeof(TElement).Name, (id, element) =>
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
        _console.Write($"Parsing '{parser.DataObjectType}' data...");

        SortedDictionary<int, string> idsByAbilLink = [];

        try
        {
            idsByAbilLink = parser.Parse();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error parsing data object type {DataObjectType}", parser.DataObjectType);
        }

        _stopwatch.Stop();
        _logger.LogDebug("Data extractor complete for data object type {DataObjectType}", parser.DataObjectType);

        // every ability link that has an id is parsed, so the count is the total
        DisplayExtractionSummary(idsByAbilLink.Count, idsByAbilLink.Count, parser.DataObjectType, map);

        return idsByAbilLink;
    }

    private int ExtractInternal<TElement, TParser>(TParser parser, string nameOfElement, Action<string, TElement> itemAdder)
        where TElement : IElementObject
        where TParser : IDataParser<TElement>
    {
        _stopwatch.Restart();

        _logger.LogDebug("Starting data extractor for data object type {DataObjectType}", parser.DataObjectType);
        _console.Write($"Parsing '{nameOfElement}' data...");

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

    private void DisplayExtractionSummary(int totalCount, int parsedItemsCount, string dataObjectType, Map? map)
    {
        if (totalCount < 1)
        {
            _console.MarkupLine("[yellow]No items found to parse[/]");
            _console.WriteLine();
        }
        else
        {
            _resultSummaryService.AddSummaryDataItem(dataObjectType, parsedItemsCount, totalCount, _options.CurrentLocale, map?.Name?.PlainText);

            if (parsedItemsCount == totalCount)
                _console.MarkupInterpolated($"{parsedItemsCount} / {totalCount}");
            else
                _console.MarkupInterpolated($"[yellow]:warning:  {parsedItemsCount} / {totalCount}[/]");

            _console.WriteLine($" (in {(int)_stopwatch.Elapsed.TotalSeconds}s {_stopwatch.Elapsed.Milliseconds:0}ms)");
        }
    }
}
