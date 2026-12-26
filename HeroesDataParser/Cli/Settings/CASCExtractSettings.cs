using System.ComponentModel;

namespace HeroesDataParser.Cli.Settings;

public class CASCExtractSettings : CommandSettings, ICDNCacheSettings
{
    public const string AllIncludePattern = "**/*";

    private const string NoDownloadMissingOption = "--no-download-missing";

    [CommandArgument(0, "<storage-type>")]
    [Description("Storage type to load from (game or online)")]
    public StorageType StorageType { get; init; }

    [CommandOption("-s|--storage-path <PATH>")]
    [Description("Path to the Heroes of the Storm directory")]
    public DirectoryInfo? StorageDirectory { get; init; }

    [CommandOption("--download-ptr")]
    [Description("Download from the PTR server instead of live (online storage-type only)")]
    public bool IsPtr { get; init; }

    [CommandOption(NoDownloadMissingOption)]
    [Description("Skip the files that are missing from the Heroes of the Storm directory instead of downloading them (game storage-type only)")]
    public bool DisableDownloadMissing { get; init; }

    [CommandOption("-i|--include-filter <PATTERN>")]
    [Description("Glob pattern to include file paths for extraction (can be specified multiple times)")]
    [DefaultValue(new[] { AllIncludePattern })]
    public string[] IncludeFilters { get; init; } = [];

    [CommandOption("-e|--exclude-filter <PATTERN>")]
    [Description("Glob pattern to exclude file paths from extraction (can be specified multiple times)")]
    public string[] ExcludeFilters { get; init; } = [];

    [CommandOption("-o|--output-path <PATH>")]
    [Description("Output directory for extracted files (defaults to current directory)")]
    public DirectoryInfo? OutputDirectory { get; init; }

    [CommandOption("--flatten")]
    [Description("Extract all files into a single directory instead of preserving the directory structure")]
    [DefaultValue(false)]
    public bool Flatten { get; init; }

    [CommandOption("--duplicates <MODE>")]
    [Description("How to handle duplicate file names (--flatten option only, defaults to error)")]
    public ExtractDuplicateHandling? DuplicateHandling { get; init; }

    [CommandOption("-c|--concurrency <NUMBER>")]
    [Description("Number of files extracted at a time (defaults to max processors, or 16 for online)")]
    [DefaultValue(-1)]
    public int Concurrency { get; init; }

    [CommandOption("--http-timeout <SECONDS>")]
    [Description("Timeout in seconds for each try of an HTTP request, 0 for infinite timeout")]
    [DefaultValue(Constants.HttpClientTimeoutSeconds)]
    public int HttpTimeout { get; init; }

    [CommandOption(CDNCacheSettingsHelpers.NoCDNCacheOption)]
    [Description("Disable keeping downloaded files in the cdn-cache directory, so every file is downloaded again")]
    public bool DisableCDNCache { get; init; }

    [CommandOption(CDNCacheSettingsHelpers.CDNCacheMaxSizeOption + " <SIZE>")]
    [Description("Most MiB (1024 x 1024 bytes) the cdn-cache directory keeps, deleting the least recently used files, 0 for no limit")]
    public long? CDNCacheMaxSizeMB { get; init; }

    [CommandOption(CDNCacheSettingsHelpers.CDNCacheMaxUnusedDaysOption + " <DAYS>")]
    [Description("Days a file in the cdn-cache directory can go unused before it is deleted, 0 for no limit")]
    public int? CDNCacheMaxUnusedDays { get; init; }

    // both storage types download files, game only the missing ones
    public string? NoDownloadsReason => DisableDownloadMissing ? $"cannot be used with {NoDownloadMissingOption}" : null;

    public override ValidationResult Validate()
    {
        if (StorageType == StorageType.Mods)
            return ValidationResult.Error("storage-type 'mods' is not supported");

        if (StorageType == StorageType.Game)
        {
            if (StorageDirectory is null)
                return ValidationResult.Error("--storage-path is required when storage-type is 'game'");

            if (!StorageDirectory.Exists)
                return ValidationResult.Error("The provided --storage-path does not exist");

            if (!File.Exists(Path.Join(StorageDirectory.FullName, CASCStorageConfigExtensions.BuildInfoFileName)))
                return ValidationResult.Error($"The provided --storage-path has no '{CASCStorageConfigExtensions.BuildInfoFileName}' file, it must be the main directory of a Heroes of the Storm installation");
        }

        if (StorageType == StorageType.Online && StorageDirectory is not null)
            return ValidationResult.Error("--storage-path must not be specified when storage-type is 'online'");

        if (IsPtr && StorageType != StorageType.Online)
            return ValidationResult.Error("--download-ptr is only valid when storage-type is 'online'");

        if (DisableDownloadMissing && StorageType != StorageType.Game)
            return ValidationResult.Error($"{NoDownloadMissingOption} is only valid when storage-type is 'game'");

        ValidationResult cdnCacheResult = CDNCacheSettingsHelpers.Validate(this);
        if (!cdnCacheResult.Successful)
            return cdnCacheResult;

        if (DuplicateHandling is not null && !Flatten)
            return ValidationResult.Error("--duplicates is only valid when --flatten is specified");

        if (Concurrency == 0 || Concurrency < -1)
            return ValidationResult.Error("--concurrency must be -1 or a positive integer");

        if (HttpTimeout < 0)
            return ValidationResult.Error("--http-timeout must be 0 or a positive integer");

        if (OutputDirectory is not null && File.Exists(OutputDirectory.FullName))
            return ValidationResult.Error("The provided --output-path is an existing file and not a directory");

        return ValidationResult.Success();
    }
}
