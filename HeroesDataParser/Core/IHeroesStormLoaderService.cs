namespace HeroesDataParser.Core;

public interface IHeroesStormLoaderService
{
    /// <summary>
    /// Gets the loaded <see cref="Heroes.StormData.HeroesLoader"/>.
    /// </summary>
    /// <exception cref="InvalidOperationException">Nothing has been loaded yet.</exception>
    HeroesLoader HeroesLoader { get; }

    Task Load(LoadedConfiguration preloadData, CancellationToken cancellationToken = default);
}
