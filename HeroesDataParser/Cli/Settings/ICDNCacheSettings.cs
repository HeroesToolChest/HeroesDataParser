namespace HeroesDataParser.Cli.Settings;

// the cdn-cache options of the commands that open a CASC storage; see CDNCacheSettingsHelpers
public interface ICDNCacheSettings
{
    StorageType StorageType { get; }

    bool DisableCDNCache { get; }

    // null keeps the default of CDNCacheOptions
    long? CDNCacheMaxSizeMB { get; }

    // null keeps the default of CDNCacheOptions
    int? CDNCacheMaxUnusedDays { get; }
}
