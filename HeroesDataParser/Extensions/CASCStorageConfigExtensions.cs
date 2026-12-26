using TACTLib.Config;

namespace HeroesDataParser.Extensions;

public static class CASCStorageConfigExtensions
{
    /// <summary>
    /// The name of the file that every Heroes of the Storm installation has in its main directory.
    /// </summary>
    public const string BuildInfoFileName = ".build.info";

    private const string BuildKeyName = "BuildKey";
    private const string BuildProductName = "build-uid";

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

            // for a local installation, the product of the config is always the live one
            string product = GetLocalBuildProduct(cascConfig) ?? cascConfig.Product;

            if (product.Equals(HeroesLoader.ProductPtrName, StringComparison.OrdinalIgnoreCase))
                version = $"{versionName}_ptr";
            else
                version = versionName;

            if (!HeroesDataVersion.TryParse(version, out HeroesDataVersion? parsedVersion))
                return null;

            return parsedVersion;
        }
    }

    // the product of the build that is installed, from its build config file, since the .build.info file does not have the product of a PTR installation
    // the opened storage also has it (CASCStorage.Product), but the version is needed before the storage is opened
    private static string? GetLocalBuildProduct(CASCStorageConfig cascConfig)
    {
        if (cascConfig.IsOnline || string.IsNullOrWhiteSpace(cascConfig.HeroesDirectoryPath))
            return null;

        string buildInfoFilePath = Path.Combine(cascConfig.HeroesDirectoryPath, BuildInfoFileName);

        if (!File.Exists(buildInfoFilePath))
            return null;

        InstallationInfo installationInfo = new(new InstallationInfoFile(buildInfoFilePath).Values, cascConfig.Product);

        if (!installationInfo.Values.TryGetValue(BuildKeyName, out string? buildKey) || buildKey.Length < 4)
            return null;

        string buildConfigFilePath = Path.Combine(cascConfig.HeroesDirectoryPath, "HeroesData", "config", buildKey[..2], buildKey[2..4], buildKey);

        if (!File.Exists(buildConfigFilePath))
            return null;

        // each line is "name = value"; TACTLib's BuildConfig is not used, since it throws if any of the values to open the storage are missing
        foreach (string line in File.ReadLines(buildConfigFilePath))
        {
            string[] nameAndValue = line.Split('=', 2, StringSplitOptions.TrimEntries);

            if (nameAndValue.Length == 2 && nameAndValue[0] == BuildProductName)
                return nameAndValue[1];
        }

        return null;
    }
}
