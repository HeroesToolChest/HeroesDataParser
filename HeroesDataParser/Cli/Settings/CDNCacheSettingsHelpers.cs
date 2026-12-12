namespace HeroesDataParser.Cli.Settings;

public static class CDNCacheSettingsHelpers
{
    public const string NoCDNCacheOption = "--no-cdn-cache";
    public const string CDNCacheMaxSizeOption = "--cdn-cache-max-size";
    public const string CDNCacheMaxUnusedDaysOption = "--cdn-cache-max-unused-days";

    public static ValidationResult Validate(ICDNCacheSettings settings)
    {
        // only an online storage downloads files
        if (settings.StorageType != StorageType.Online)
        {
            if (settings.DisableCDNCache)
                return ValidationResult.Error($"{NoCDNCacheOption} is only valid when storage-type is 'online'");

            if (settings.CDNCacheMaxSizeMB is not null)
                return ValidationResult.Error($"{CDNCacheMaxSizeOption} is only valid when storage-type is 'online'");

            if (settings.CDNCacheMaxUnusedDays is not null)
                return ValidationResult.Error($"{CDNCacheMaxUnusedDaysOption} is only valid when storage-type is 'online'");
        }

        if (settings.DisableCDNCache)
        {
            if (settings.CDNCacheMaxSizeMB is not null)
                return ValidationResult.Error($"{CDNCacheMaxSizeOption} cannot be used with {NoCDNCacheOption}");

            if (settings.CDNCacheMaxUnusedDays is not null)
                return ValidationResult.Error($"{CDNCacheMaxUnusedDaysOption} cannot be used with {NoCDNCacheOption}");
        }

        if (settings.CDNCacheMaxSizeMB < 0)
            return ValidationResult.Error($"{CDNCacheMaxSizeOption} must be 0 or a positive integer");

        if (settings.CDNCacheMaxUnusedDays < 0)
            return ValidationResult.Error($"{CDNCacheMaxUnusedDaysOption} must be 0 or a positive integer");

        return ValidationResult.Success();
    }

    // an option that was not given keeps the default of CDNCacheOptions
    public static void SetOptions(ICDNCacheSettings settings, CDNCacheOptions options)
    {
        if (settings.DisableCDNCache)
            options.Enabled = false;

        if (settings.CDNCacheMaxSizeMB is long maxSizeMB)
            options.MaxSizeMB = maxSizeMB;

        if (settings.CDNCacheMaxUnusedDays is int maxUnusedDays)
            options.MaxUnusedDays = maxUnusedDays;
    }
}
