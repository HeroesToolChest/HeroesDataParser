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

        foreach (ExtractDataOptions option in associatedExtractDataParsers)
        {
            if (!_options.ExtractDataOptions.HasFlag(option))
                continue;

            cancellationToken.ThrowIfCancellationRequested();

            _xmlDataParserProcessor.ExecuteDataParser(option, map);
        }

        // cancellation token is not checked again here: once every data type is parsed, its files are written, so the parsing is not thrown away
        // write out the files (data and then gamestrings)
        await _xmlDataParserProcessor.ExecuteJsonDataFileWriteTasks();
        await _jsonGameStringFileWriterProcessor.WriteGameStringFile(map);
    }
}
