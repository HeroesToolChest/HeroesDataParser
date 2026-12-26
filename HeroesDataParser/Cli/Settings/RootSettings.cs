using System.ComponentModel;

namespace HeroesDataParser.Cli.Settings;

public class RootSettings : CommandSettings, ICDNCacheSettings
{
    [CommandArgument(0, "<storage-type>")]
    [Description("Storage type to load from (mods, game, or online)")]
    public StorageType StorageType { get; init; }

    [CommandOption("-s|--storage-path <PATH>")]
    [Description("Path to the Heroes of the Storm directory or an already extracted mods directory")]
    public DirectoryInfo? StorageDirectory { get; init; }

    [CommandOption("--download-ptr")]
    [Description("Download from the PTR server instead of live (online storage-type only)")]
    public bool IsPtr { get; init; }

    [CommandOption("--heroes-version")]
    [Description("Display the Heroes of the Storm version")]
    public bool ShowHeroesVersion { get; init; }

    [CommandOption("-e|--extractor <EXTRACTOR>")]
    [Description("Extractors to enable, add :i or :images to enable image extraction (can be specified multiple times)")]
    [DefaultValue("Hero")]
    public string[] Extractors { get; init; } = [];

    [CommandOption("-l|--localization <LOCALE>")]
    [DefaultValue("enUS")]
    [Description("Locales for gamestrings to process (can be specified multiple times)")]
    public string[] StormLocales { get; init; } = [];

    [CommandOption("-o|--output-path <PATH>")]
    [Description("Output directory for created files (defaults to current directory)")]
    public DirectoryInfo? OutputDirectory { get; init; }

    [CommandOption("--no-indent")]
    [Description("Disable indentation in output JSON files")]
    public bool DisableJsonIndent { get; init; }

    [CommandOption("-g|--gamestring-text <FORMAT>")]
    [Description("Format of the gamestrings")]
    [DefaultValue(GameStringTextType.RawText)]
    public GameStringTextType GameStringTextType { get; init; }

    [CommandOption("--gs-replace-constant-vars")]
    [Description("Replace constant variables in gamestrings with color hex values")]
    public bool GameStringReplaceConstantVars { get; init; }

    [CommandOption("--gs-replace-style-vars")]
    [Description("Replace font style variables in gamestrings with color hex values")]
    public bool GameStringReplaceStyleVars { get; init; }

    [CommandOption("--gs-preserve-constant-vars")]
    [Description("Preserve constant variables in gamestrings")]
    public bool GameStringPreserveConstantVars { get; init; }

    [CommandOption("--gs-preserve-style-vars")]
    [Description("Preserve style variables in gamestrings")]
    public bool GameStringPreserveStyleVars { get; init; }

    [CommandOption("--gs-remove-level-expressions")]
    [Description("Remove level expressions in gamestrings, leaving only their values")]
    public bool GameStringRemoveLevelExpressions { get; init; }

    [CommandOption("--localized-text <OPTION>")]
    [Description("Action for gamestring property extraction")]
    [DefaultValue(LocalizedTextOption.None)]
    public LocalizedTextOption LocalizedTextOption { get; init; }

    [CommandOption("--no-map-specific")]
    [Description("Disable map-specific JSON file creation when map extractor is specified")]
    public bool DisableMapSpecificJson { get; init; }

    [CommandOption("--map-specific-json-output <TYPE>")]
    [Description("Action to handle map-specific JSON file creation")]
    [DefaultValue(MapSpecificWriterJsonOutputType.Patch)]
    public MapSpecificWriterJsonOutputType MapSpecificWriterJsonOutputType { get; init; }

    [CommandOption("--map-specific-empty-patch")]
    [Description("Allow map-specific patch files without item changes to be created")]
    public bool AllowEmptyMapSpecificPatchFiles { get; init; }

    [CommandOption("--map-specific-empty-directories")]
    [Description("Allow empty map-specific directories to be created")]
    public bool AllowEmptyMapSpecificDirectories { get; init; }

    [CommandOption("--map-details")]
    [Description("Display every step of each map instead of one line per map")]
    public bool ShowMapDetails { get; init; }

    [CommandOption("--set-heroes-version <VERSION>")]
    [Description("Manually set the Heroes of the Storm version as major.minor.revision.build[[_ptr]] (e.g. 1.2.3.4 or 1.2.3.4_ptr)")]
    public string? SetHeroesVersion { get; init; }

    [CommandOption("--custom-configs")]
    [Description("Display loaded custom config files")]
    public bool ShowLoadedCustomConfigFiles { get; init; }

    [CommandOption("-t|--threads <NUMBER>")]
    [Description("Number of threads for data parsing and image writing (defaults to max processors)")]
    [DefaultValue(-1)]
    public int Threads { get; init; }

    [CommandOption("--http-timeout <SECONDS>")]
    [Description("Timeout in seconds for each try of an HTTP request, 0 for infinite timeout")]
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

    public string? NoDownloadsReason => StorageType == StorageType.Online ? null : "is only valid when storage-type is 'online'";

    public override ValidationResult Validate()
    {
        if (StorageType == StorageType.Game || StorageType == StorageType.Mods)
        {
            if (StorageDirectory is null)
                return ValidationResult.Error("--storage-path is required when storage-type is 'game' or 'mods'");

            if (!StorageDirectory.Exists)
                return ValidationResult.Error("The provided --storage-path does not exist");

            if (StorageType == StorageType.Game && !File.Exists(Path.Join(StorageDirectory.FullName, CASCStorageConfigExtensions.BuildInfoFileName)))
                return ValidationResult.Error($"The provided --storage-path has no '{CASCStorageConfigExtensions.BuildInfoFileName}' file, it must be the main directory of a Heroes of the Storm installation");
        }

        if (StorageType == StorageType.Online && StorageDirectory is not null)
            return ValidationResult.Error("--storage-path must not be specified when storage-type is 'online'");

        if (IsPtr && StorageType != StorageType.Online)
            return ValidationResult.Error("--download-ptr is only valid when storage-type is 'online'");

        ValidationResult cdnCacheResult = CDNCacheSettingsHelpers.Validate(this);
        if (!cdnCacheResult.Successful)
            return cdnCacheResult;

        if (ShowHeroesVersion)
            return ValidationResult.Success();

        // without the info file, there is nothing to load, even if the version is set by --set-heroes-version
        if (StorageType == StorageType.Mods && !File.Exists(Path.Join(StorageDirectory!.FullName, HeroesLoader.ModsHdpInfoFileName)))
            return ValidationResult.Error($"The provided --storage-path has no '{HeroesLoader.ModsHdpInfoFileName}' file, it must be a 'mods' directory that was extracted with the casc-extract command");

        if (!string.IsNullOrWhiteSpace(SetHeroesVersion) && !HeroesDataVersion.TryParse(SetHeroesVersion, out _))
            return ValidationResult.Error("--set-heroes-version is not in the correct format");

        foreach (string extractor in Extractors)
        {
            ValidationResult result = ParseExtractor(extractor);
            if (!result.Successful)
                return result;
        }

        foreach (string locale in StormLocales)
        {
            if (locale.Equals("all", StringComparison.OrdinalIgnoreCase))
                continue;

            // checked by name, since parsing it as an enum also accepts numbers and comma-separated names, which can be another locale
            if (!Enum.GetNames<StormLocale>().Contains(locale, StringComparer.OrdinalIgnoreCase))
            {
                string hint = locale.Contains(',') ? ", specify the option multiple times to select multiple localizations" : string.Empty;

                return ValidationResult.Error($"--localization has an invalid locale '{locale}'{hint}");
            }
        }

        if (GameStringPreserveConstantVars && !GameStringReplaceConstantVars)
            return ValidationResult.Error("--gs-preserve-constant-vars cannot be used without --gs-replace-constant-vars");

        if (GameStringPreserveStyleVars && !GameStringReplaceStyleVars)
            return ValidationResult.Error("--gs-preserve-style-vars cannot be used without --gs-replace-style-vars");

        if ((int)GameStringTextType > 6)
            return ValidationResult.Error("--gamestring-text must be a value less than 7");

        if ((int)LocalizedTextOption > 2)
            return ValidationResult.Error("--localized-text must be a value less than 3");

        if ((int)MapSpecificWriterJsonOutputType > 3)
            return ValidationResult.Error("--map-specific-json-output must be a value less than 4");

        if (Threads == 0 || Threads < -1)
            return ValidationResult.Error("--threads must be -1 or a positive integer");

        if (HttpTimeout < 0)
            return ValidationResult.Error("--http-timeout must be 0 or a positive integer");

        if (OutputDirectory is not null && File.Exists(OutputDirectory.FullName))
            return ValidationResult.Error("The provided --output-path is an existing file and not a directory");

        return ValidationResult.Success();
    }

    private ValidationResult ParseExtractor(ReadOnlySpan<char> extractor)
    {
        Span<Range> keyPair = stackalloc Range[2];

        extractor.Split(keyPair, ':', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        ReadOnlySpan<char> key = extractor[keyPair[0]];
        ReadOnlySpan<char> value = extractor[keyPair[1]]; // images

        // checked by name, since parsing it as an enum also accepts numbers and comma-separated names
        if (!Enum.GetNames<ExtractDataOptions>().Contains(key.ToString(), StringComparer.OrdinalIgnoreCase) || !Enum.TryParse(key, true, out ExtractDataOptions extractorName))
        {
            string hint = key.Contains(',') ? ", specify the option multiple times to select multiple extractors" : string.Empty;

            return ValidationResult.Error($"--extractor has an invalid extractor '{key}'{hint}");
        }

        if (!value.IsEmpty && !value.Equals("i", StringComparison.OrdinalIgnoreCase) && !value.Equals("images", StringComparison.OrdinalIgnoreCase))
            return ValidationResult.Error($"--extractor has an invalid extractor option '{value}'");

        // abil links have no images
        if (!value.IsEmpty && extractorName == ExtractDataOptions.AbilLink)
            return ValidationResult.Error($"--extractor '{key}' has no images, it cannot have the option '{value}'");

        return ValidationResult.Success();
    }
}
