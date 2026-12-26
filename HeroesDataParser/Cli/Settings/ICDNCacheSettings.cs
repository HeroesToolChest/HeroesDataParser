namespace HeroesDataParser.Cli.Settings;

// the cdn-cache options of the commands that open a CASC storage; see CDNCacheSettingsHelpers
public interface ICDNCacheSettings
{
    StorageType StorageType { get; }

    // why the cdn-cache options are not valid, following the name of the option in the error; null if the storage downloads files, so they are valid
    string? NoDownloadsReason { get; }

    bool DisableCDNCache { get; }

    // null uses the environment variable, or else the default of CDNCacheOptions
    long? CDNCacheMaxSizeMB { get; }

    // null uses the environment variable, or else the default of CDNCacheOptions
    int? CDNCacheMaxUnusedDays { get; }
}
