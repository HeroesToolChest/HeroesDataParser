namespace HeroesDataParser.Infrastructure.Processors;

public class ProcessorService : IProcessorService
{
    private readonly RootOptions _options;
    private readonly IXmlDataParserProcessor _xmlDataParserProcessor;
    private readonly IJsonGameStringFileWriterProcessor _jsonGameStringFileWriterProcessor;

    public ProcessorService(
        IOptions<RootOptions> options,
        IXmlDataParserProcessor xmlDataParserProcessor,
        IJsonGameStringFileWriterProcessor jsonGameStringFileWriterProcessor)
    {
        _options = options.Value;
        _xmlDataParserProcessor = xmlDataParserProcessor;
        _jsonGameStringFileWriterProcessor = jsonGameStringFileWriterProcessor;
    }

    public async Task Start(CancellationToken cancellationToken = default)
    {
        await RunDataParsers(null, cancellationToken);
    }

    public async Task StartForMapSpecific(Map map, CancellationToken cancellationToken = default)
    {
        await RunDataParsers(map, cancellationToken);
    }

    private async Task RunDataParsers(Map? map, CancellationToken cancellationToken)
    {
        IEnumerable<ExtractDataOptions> associatedExtractDataParsers = _xmlDataParserProcessor.GetAssociatedExtractDataParsers();

        int parsedCount = 0;

        foreach (ExtractDataOptions option in associatedExtractDataParsers)
        {
            if (!_options.ExtractDataOptions.HasFlag(option))
                continue;

            // a cancel stops the parsing of the remaining data types; the ones already parsed are still written below, so their parsing is not thrown away
            if (cancellationToken.IsCancellationRequested)
                break;

            _xmlDataParserProcessor.ExecuteDataParser(option, map);
            parsedCount++;
        }

        // cancelled before anything was parsed, so there is nothing to write
        if (parsedCount == 0)
            cancellationToken.ThrowIfCancellationRequested();

        // write out the files (data and then gamestrings)
        await _xmlDataParserProcessor.ExecuteJsonDataFileWriteTasks();
        await _jsonGameStringFileWriterProcessor.WriteGameStringFile(map);

        // the files of the parsed data types are written, now the cancel stops the run
        cancellationToken.ThrowIfCancellationRequested();
    }
}
