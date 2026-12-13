namespace HeroesDataParser.Core;

public interface IMapProcessorService
{
    Task Start(CancellationToken cancellationToken = default);
}
