namespace HeroesDataParser.Core;

public interface IXmlMapDataParserProcessor
{
    Task ExecuteMapParser(CancellationToken cancellationToken = default);

    Task ExecuteJsonDataFileWriteTask();
}
