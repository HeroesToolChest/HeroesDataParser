namespace HeroesDataParser.Core;

public interface IConfigurationLoaderService
{
    Task<LoadedConfiguration> LoadConfiguration(CancellationToken cancellationToken = default);

    Task<string> GetHeroesVersion(CancellationToken cancellationToken = default);
}
