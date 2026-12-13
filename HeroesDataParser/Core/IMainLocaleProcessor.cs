namespace HeroesDataParser.Core;

public interface IMainLocaleProcessor
{
    Task Run(CancellationToken cancellationToken = default);
}
