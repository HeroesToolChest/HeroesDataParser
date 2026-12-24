using Spectre.Console.Rendering;

namespace HeroesDataParser.Infrastructure;

public class ResultSummaryService : IResultSummaryService
{
    private readonly ILogger<ResultSummaryService> _logger;
    private readonly RootOptions _options;
    private readonly IAnsiConsole _console;

    private readonly List<SummaryDataItem> _summaryDataItems = [];
    private readonly List<SummaryImageItem> _summaryImageItems = [];

    public ResultSummaryService(ILogger<ResultSummaryService> logger, IOptions<RootOptions> options, IAnsiConsole console)
    {
        _logger = logger;
        _options = options.Value;
        _console = console;
    }

    public int JsonDataFilesWritten { get; set; }

    public int JsonDataFilesTotal { get; set; }

    public int ImageFilesWritten { get; set; }

    public int ImageFilesTotal { get; set; }

    public int GameStringFilesWritten { get; set; }

    public int GameStringFilesTotal { get; set; }

    public bool IsCancelled { get; set; }

    public bool HasFailures =>
        _summaryDataItems.Any(x => x.ParseCount.Parsed == 0 && x.ParseCount.Total > 0)
        || _summaryDataItems.Any(x => x.Name == Constants.MapDataSummaryName && x.ParseCount.Parsed < x.ParseCount.Total) // a map that is not parsed is missing all of its data
        || JsonDataFilesWritten < JsonDataFilesTotal
        || GameStringFilesWritten < GameStringFilesTotal
        || (ImageFilesWritten == 0 && ImageFilesTotal > 0);

    public bool HasWarnings =>
        _summaryDataItems.Any(x => x.ParseCount.Parsed < x.ParseCount.Total)
        || ImageFilesWritten < ImageFilesTotal;

    public TimeSpan TotalParsingTime { get; set; }

    public IReadOnlyList<SummaryDataItem> SummaryDataItems => _summaryDataItems;

    public void AddSummaryDataItem(string dataType, int parsedCount, int totalCount, StormLocale stormLocale, string? mapName = null)
    {
        SummaryDataItem item = new()
        {
            Name = dataType,
            MapName = mapName,
            Locale = stormLocale,
            ParseCount = (parsedCount, totalCount),
        };

        _logger.LogDebug("Adding summary data item: {@SummaryItem}", item);

        _summaryDataItems.Add(item);
    }

    public void AddSummaryImageItem(string dataType, int parsedCount, int totalCount, int failedCount = 0)
    {
        SummaryImageItem item = new()
        {
            Name = dataType,
            ParseCount = (parsedCount, totalCount),
            FailedCount = failedCount,
        };

        _logger.LogDebug("Adding summary image item: {@SummaryItem}", item);

        _summaryImageItems.Add(item);
    }

    public void PrintSummary()
    {
        List<IRenderable> renderables = [];

        if (IsCancelled)
            renderables.Add(new Markup("[bold yellow]:warning:  Cancelled, the run did not finish[/]"));

        RenderDataSummary(renderables);
        RenderImageSummary(renderables);
        FileCountWrittenSummary(renderables);
        TotalParsingTimeSummary(renderables);

        _console.WriteLine();
        _console.Write(new Panel(new Rows(renderables))
        {
            Border = BoxBorder.Square,
            Header = new PanelHeader("Result Summary"),
            Padding = new Padding(1, 1, 1, 1),
        });

        _console.WriteLine();
    }

    private void RenderDataSummary(List<IRenderable> renderables)
    {
        if (_summaryDataItems.Count == 0)
            return;

        List<SummaryDataItem> warningDataItems = [.. _summaryDataItems.Where(x => x.ParseCount.Parsed < x.ParseCount.Total)];

        if (warningDataItems.Count == 0)
        {
            // a cancelled run did not parse all the data, but what it did parse succeeded
            if (IsCancelled)
                renderables.Add(new Markup("[green]The data parsed before the cancel was successful[/]"));
            else
                renderables.Add(new Markup("[bold green]All data parsed successfully[/]"));
        }
        else
        {
            renderables.Add(new Markup($"[bold yellow]:warning:  Has unsuccessful data parsing[/]"));
            renderables.Add(DataPrintSummary(warningDataItems));
        }
    }

    private void RenderImageSummary(List<IRenderable> renderables)
    {
        if (_summaryImageItems.Count == 0)
            return;

        List<SummaryImageItem> warningImageItems = [.. _summaryImageItems.Where(x => x.ParseCount.Parsed < x.ParseCount.Total)];

        if (warningImageItems.Count == 0)
        {
            renderables.Add(new Markup($"{Environment.NewLine}[bold green]All images parsed successfully[/]"));
        }
        else if (IsCancelled)
        {
            // the images that were not written include the ones the cancel stopped, so the failures are counted apart from them
            renderables.Add(new Markup($"{Environment.NewLine}[bold yellow]Not all images were written[/]"));
            renderables.Add(CancelledImagePrintSummary(warningImageItems));
        }
        else
        {
            renderables.Add(new Markup($"{Environment.NewLine}[bold yellow]Has unsuccessful image parsing[/]"));
            renderables.Add(ImagePrintSummary(warningImageItems));
        }
    }

    private void FileCountWrittenSummary(List<IRenderable> renderables)
    {
        // the data and gamestrings totals only count the files whose writing was started, so in a cancelled run they are what was done before the cancel, not a whole run
        renderables.Add(new Markup($"{Environment.NewLine}{(IsCancelled ? "Files Written before the cancel:" : "Files Written:")}"));

        // a data or gamestrings file that was started and not written failed
        renderables.Add(FileCountLine("data", JsonDataFilesWritten, JsonDataFilesTotal, JsonDataFilesWritten < JsonDataFilesTotal));
        renderables.Add(FileCountLine("gamestrings", GameStringFilesWritten, GameStringFilesTotal, GameStringFilesWritten < GameStringFilesTotal));

        if (IsCancelled && _options.ExtractImageOptions != ExtractImageOptions.None && _summaryImageItems.Count == 0)
        {
            // the image writer does not run once the data parsing is cancelled
            renderables.Add(new Markup("  [SteelBlue1]images[/]: not started"));
        }
        else
        {
            // the images total includes the images a cancel skipped, so in a cancelled run only the images that were tried and not written are failures
            bool hasImageFailures = IsCancelled
                ? _summaryImageItems.Any(x => x.FailedCount > 0)
                : ImageFilesWritten < ImageFilesTotal;

            renderables.Add(FileCountLine("images", ImageFilesWritten, ImageFilesTotal, hasImageFailures));
        }
    }

    private void TotalParsingTimeSummary(List<IRenderable> renderables)
    {
        // all the locales and maps can take minutes, unlike the times of the single data types
        string minutes = TotalParsingTime.TotalMinutes >= 1 ? $"{(int)TotalParsingTime.TotalMinutes}m " : string.Empty;
        string totalParsingTime = $"{minutes}{TotalParsingTime.Seconds}s {TotalParsingTime.Milliseconds}ms";

        _logger.LogInformation("Total parsing time: {TotalParsingTime}", totalParsingTime);

        renderables.Add(new Markup($"{Environment.NewLine}Total parsing time: {totalParsingTime}"));
    }

    private Markup FileCountLine(string name, int written, int total, bool hasFailures)
    {
        if (hasFailures)
            return new Markup($"  [SteelBlue1]{name}[/]: [[[yellow]:warning:  {written}/{total}[/]]]");

        // a cancelled run's counts are not a whole run, so they are not shown in green as complete
        if (IsCancelled)
            return new Markup($"  [SteelBlue1]{name}[/]: [[{written}/{total}]]");

        return new Markup($"  [SteelBlue1]{name}[/]: [[[green]{written}/{total}[/]]]");
    }

    private Grid DataPrintSummary(IEnumerable<SummaryDataItem> warningDataItems)
    {
        _logger.LogDebug("Preparing data summary grid for items: {@WarningDataItems}", warningDataItems);

        Grid grid = new();
        grid.AddColumns(5);

        foreach (SummaryDataItem item in warningDataItems)
        {
            Text[] columns = new Text[grid.Columns.Count];

            if (item.Locale is not null)
                columns[0] = new Text($"{item.Locale}");
            else
                columns[0] = new Text("NOLG");

            if (!string.IsNullOrEmpty(item.MapName))
                columns[1] = new Text($"{item.MapName}");
            else
                columns[1] = new Text("(base)");

            columns[2] = new Text($"{item.Name}");
            columns[3] = new Text($"{item.ParseCount.Parsed,6} / {item.ParseCount.Total}");
            columns[4] = new Text($"({item.ParseCount.Total - item.ParseCount.Parsed})").Centered();

            grid.AddRow(columns);
        }

        return grid;
    }

    private Grid ImagePrintSummary(IEnumerable<SummaryImageItem> warningImageItems)
    {
        _logger.LogDebug("Preparing image summary grid for items: {@WarningImageItems}", warningImageItems);

        Grid grid = new();
        grid.AddColumns(3);

        foreach (SummaryImageItem item in warningImageItems)
        {
            Text[] columns = new Text[grid.Columns.Count];

            columns[0] = new Text($"{item.Name}");
            columns[1] = new Text($"{item.ParseCount.Parsed,6} / {item.ParseCount.Total}");
            columns[2] = new Text($"({item.ParseCount.Total - item.ParseCount.Parsed})").Centered();

            grid.AddRow(columns);
        }

        return grid;
    }

    private Grid CancelledImagePrintSummary(IEnumerable<SummaryImageItem> warningImageItems)
    {
        _logger.LogDebug("Preparing cancelled image summary grid for items: {@WarningImageItems}", warningImageItems);

        Grid grid = new();
        grid.AddColumns(3);

        foreach (SummaryImageItem item in warningImageItems)
        {
            int skippedCount = item.ParseCount.Total - item.ParseCount.Parsed - item.FailedCount;

            string notWritten = item.FailedCount > 0
                ? $"({skippedCount} skipped, {item.FailedCount} failed)"
                : $"({skippedCount} skipped)";

            Text[] columns = new Text[grid.Columns.Count];

            columns[0] = new Text($"{item.Name}");
            columns[1] = new Text($"{item.ParseCount.Parsed,6} / {item.ParseCount.Total}");
            columns[2] = new Text(notWritten);

            grid.AddRow(columns);
        }

        return grid;
    }
}
