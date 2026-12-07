namespace HeroesDataParser.Core;

public interface IConfigurationLoaderService
{
    Task<LoadedConfiguration> LoadConfiguration();

    Task<string> GetHeroesVersion();
}
