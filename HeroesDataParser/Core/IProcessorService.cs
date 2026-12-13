namespace HeroesDataParser.Core;

public interface IProcessorService
{
    Task Start(CancellationToken cancellationToken = default);

    Task StartForMapSpecific(Map map, CancellationToken cancellationToken = default);
}
