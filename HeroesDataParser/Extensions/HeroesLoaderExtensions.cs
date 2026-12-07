namespace HeroesDataParser.Extensions;

public static class HeroesLoaderExtensions
{
    extension(HeroesLoader heroesLoader)
    {
        /// <summary>
        /// Gets the number of xml data files loaded across all the loaded stormmods.
        /// </summary>
        /// <returns>The number of xml data files.</returns>
        public int GetCountOfXmlDataFiles() => heroesLoader.GetLoadedStormModContainers().Sum(x => x.LoadedXmlFiles.Count);

        /// <summary>
        /// Gets the number of storm style files loaded across all the loaded stormmods.
        /// </summary>
        /// <returns>The number of storm style files.</returns>
        public int GetCountOfFontStyleFiles() => heroesLoader.GetLoadedStormModContainers().Sum(x => x.LoadedFontStylesFiles.Count);

        /// <summary>
        /// Gets the number of gamestrings files loaded across all the loaded stormmods.
        /// </summary>
        /// <returns>The number of gamestrings files.</returns>
        public int GetCountOfGameStringsFiles() => heroesLoader.GetLoadedStormModContainers().Sum(x => x.LoadedGameStringFiles.Count);
    }
}
