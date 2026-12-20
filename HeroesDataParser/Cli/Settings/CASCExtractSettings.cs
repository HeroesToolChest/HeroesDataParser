using System.ComponentModel;

namespace HeroesDataParser.Cli.Settings;

public class CASCExtractSettings : CommandSettings, ICDNCacheSettings
{
    public const string AllIncludePattern = "**/*";
    public const string ConcurrencyOption = "--concurrency";
    public const string DeprecatedThreadsOption = "--threads";

    [CommandArgument(0, "<storage-type>")]
    [Description("Storage type to load from (game or online)")]
    public StorageType StorageType { get; init; }

    [CommandOption("-s|--storage-path <PATH>")]
    [Description("Path to the Heroes of the Storm directory")]
    public DirectoryInfo? StorageDirectory { get; init; }

    [CommandOption("--download-ptr")]
    [Description("Download from the PTR server instead of live (online storage-type only)")]
    public bool IsPtr { get; init; }

    [CommandOption("-i|--include-filter <PATTERN>")]
    [Description("Glob pattern to include file paths for extraction (can be specified multiple times)")]
    [DefaultValue(new[] { AllIncludePattern })]
    public string[] IncludeFilters { get; init; } = [];

    [CommandOption("-e|--exclude-filter <PATTERN>")]
    [Description("Glob pattern to exclude file paths from extraction (can be specified multiple times)")]
    public string[] ExcludeFilters { get; init; } = [];

    [CommandOption("--flatten")]
    [Description("Extract all files into a single directory instead of preserving the directory structure")]
    [DefaultValue(false)]
    public bool Flatten { get; init; }

    [CommandOption("--duplicates <MODE>")]
    [Description("How to handle duplicate file names (--flatten option only, defaults to error)")]
    public CascExtractDuplicateHandling? DuplicateHandling { get; init; }

    // no DefaultValue, so it is null when it is not given and an explicit -1 can be told apart from the default (it cannot be given with --threads).
    // the help shows no default for it, so the description gives it
    [CommandOption("-c|" + ConcurrencyOption + " <NUMBER>")]
    [Description("Number of files extracted at a time (defaults to -1, which is max processors, or 16 for online)")]
    public int? Concurrency { get; init; }

    // deprecated in 5.3 for --concurrency, as it is the number of files extracted at a time, not a number of threads. To be removed in 6.0.
    // hidden from the help, but still accepted, so existing scripts keep working. Null when it is not given
    [CommandOption("-t|" + DeprecatedThreadsOption + " <NUMBER>", IsHidden = true)]
    [Description("Deprecated, use " + ConcurrencyOption + " instead")]
    public int? Threads { get; init; }

    /// <summary>
    /// Gets the number of files extracted at a time, from <see cref="Concurrency"/> or the deprecated <see cref="Threads"/>, -1 for the default.
    /// </summary>
    public int EffectiveConcurrency => Concurrency ?? Threads ?? -1;

    [CommandOption("--http-timeout <SECONDS>")]
    [Description("Timeout in seconds for HTTP requests, 0 for infinite timeout")]
    [DefaultValue(Constants.HttpClientTimeoutSeconds)]
    public int HttpTimeout { get; init; }

    [CommandOption(CDNCacheSettingsHelpers.NoCDNCacheOption)]
    [Description("Disable keeping downloaded files in the cdn-cache directory, so every file is downloaded again (online storage-type only)")]
    public bool DisableCDNCache { get; init; }

    [CommandOption(CDNCacheSettingsHelpers.CDNCacheMaxSizeOption + " <SIZE>")]
    [Description("Most MiB (1024 x 1024 bytes) the cdn-cache directory keeps, deleting the least recently used files, 0 for no limit (online storage-type only)")]
    public long? CDNCacheMaxSizeMB { get; init; }

    [CommandOption(CDNCacheSettingsHelpers.CDNCacheMaxUnusedDaysOption + " <DAYS>")]
    [Description("Days a file in the cdn-cache directory can go unused before it is deleted, 0 for no limit (online storage-type only)")]
    public int? CDNCacheMaxUnusedDays { get; init; }

    [CommandOption("-o|--output-path <PATH>")]
    [Description("Output directory for extracted files (defaults to current directory)")]
    public DirectoryInfo? OutputDirectory { get; init; }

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
        }

        if (StorageType == StorageType.Online && StorageDirectory is not null)
            return ValidationResult.Error("--storage-path must not be specified when storage-type is 'online'");

        if (IsPtr && StorageType != StorageType.Online)
            return ValidationResult.Error("--download-ptr is only valid when storage-type is 'online'");

        ValidationResult cdnCacheResult = CDNCacheSettingsHelpers.Validate(this);
        if (!cdnCacheResult.Successful)
            return cdnCacheResult;

        if (DuplicateHandling is not null && !Flatten)
            return ValidationResult.Error("--duplicates is only valid when --flatten is specified");

        if (Threads is not null && Concurrency is not null)
            return ValidationResult.Error($"{DeprecatedThreadsOption} and {ConcurrencyOption} cannot both be specified, use only {ConcurrencyOption}");

        if (EffectiveConcurrency == 0 || EffectiveConcurrency < -1)
            return ValidationResult.Error($"{(Threads is not null ? DeprecatedThreadsOption : ConcurrencyOption)} must be -1 or a positive integer");

        if (HttpTimeout < 0)
            return ValidationResult.Error("--http-timeout must be 0 or a positive integer");

        if (OutputDirectory is not null && File.Exists(OutputDirectory.FullName))
            return ValidationResult.Error("The provided --output-path is an existing file and not a directory");

        return ValidationResult.Success();
    }
}
