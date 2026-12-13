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

    public async Task Load(CancellationToken cancellationToken = default)
    {
        LoadedConfiguration loadedConfiguration = await _configurationLoaderService.LoadConfiguration(cancellationToken);

        await _heroesStormLoaderService.Load(loadedConfiguration, cancellationToken);
    }

    public Task<string> GetHeroesVersion(CancellationToken cancellationToken = default)
    {
        return _configurationLoaderService.GetHeroesVersion(cancellationToken);
    }
}
