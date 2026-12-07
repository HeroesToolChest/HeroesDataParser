namespace HeroesDataParser.Infrastructure;

public class PreLoaderService : IPreLoaderService
{
    private readonly IConfigurationLoaderService _configurationLoaderService;
    private readonly IHeroesStormLoaderService _heroesStormLoaderService;

    public PreLoaderService(
        IConfigurationLoaderService configurationLoaderService,
        IHeroesStormLoaderService heroesStormLoaderService)
    {
        _configurationLoaderService = configurationLoaderService;
        _heroesStormLoaderService = heroesStormLoaderService;
    }

    public async Task Load()
    {
        LoadedConfiguration loadedConfiguration = await _configurationLoaderService.LoadConfiguration();

        await _heroesStormLoaderService.Load(loadedConfiguration);
    }

    public Task<string> GetHeroesVersion()
    {
        return _configurationLoaderService.GetHeroesVersion();
    }
}
