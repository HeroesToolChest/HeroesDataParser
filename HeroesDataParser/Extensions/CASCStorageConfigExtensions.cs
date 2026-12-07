namespace HeroesDataParser.Extensions;

public static class CASCStorageConfigExtensions
{
    extension(CASCStorageConfig cascConfig)
    {
        /// <summary>
        /// Gets the <see cref="HeroesDataVersion"/> from the version name of the storage.
        /// </summary>
        /// <param name="versionName">The version name of the storage (e.g. <c>2.57.1.98785</c>).</param>
        /// <returns><see cref="HeroesDataVersion"/> or <see langword="null"/> if parsing fails.</returns>
        public HeroesDataVersion? GetHeroesDataVersion(string? versionName)
        {
            if (string.IsNullOrWhiteSpace(versionName))
                return null;

            string version;

            if (cascConfig.Product.Equals(HeroesLoader.ProductPtrName, StringComparison.OrdinalIgnoreCase))
                version = $"{versionName}_ptr";
            else
                version = versionName;

            if (!HeroesDataVersion.TryParse(version, out HeroesDataVersion? parsedVersion))
                return null;

            return parsedVersion;
        }
    }
}
