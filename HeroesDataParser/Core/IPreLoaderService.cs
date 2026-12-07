namespace HeroesDataParser.Core;

public interface IPreLoaderService
{
    Task Load();

    Task<string> GetHeroesVersion();
}
