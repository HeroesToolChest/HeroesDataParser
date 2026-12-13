namespace HeroesDataParser.Core;

public interface IPreLoaderService
{
    Task Load(CancellationToken cancellationToken = default);

    Task<string> GetHeroesVersion(CancellationToken cancellationToken = default);
}
