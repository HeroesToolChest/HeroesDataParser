namespace HeroesDataParser.Core;

public interface IMainService
{
    Task Start(CancellationToken cancellationToken = default);
}
