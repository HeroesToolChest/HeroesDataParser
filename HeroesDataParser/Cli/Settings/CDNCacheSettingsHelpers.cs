namespace HeroesDataParser.Cli.Settings;

public static class CDNCacheSettingsHelpers
{
    public const string NoCDNCacheOption = "--no-cdn-cache";
    public const string CDNCacheMaxSizeOption = "--cdn-cache-max-size";
    public const string CDNCacheMaxUnusedDaysOption = "--cdn-cache-max-unused-days";

    public const string NoCDNCacheVariable = $"{Constants.EnvironmentVariablePrefix}NO_CDN_CACHE";
    public const string CDNCacheMaxSizeVariable = $"{Constants.EnvironmentVariablePrefix}CDN_CACHE_MAX_SIZE";
    public const string CDNCacheMaxUnusedDaysVariable = $"{Constants.EnvironmentVariablePrefix}CDN_CACHE_MAX_UNUSED_DAYS";

    public static ValidationResult Validate(ICDNCacheSettings settings)
    {
        if (settings.NoDownloadsReason is string noDownloadsReason)
        {
            if (settings.DisableCDNCache)
                return ValidationResult.Error($"{NoCDNCacheOption} {noDownloadsReason}");

            if (settings.CDNCacheMaxSizeMB is not null)
                return ValidationResult.Error($"{CDNCacheMaxSizeOption} {noDownloadsReason}");

            if (settings.CDNCacheMaxUnusedDays is not null)
                return ValidationResult.Error($"{CDNCacheMaxUnusedDaysOption} {noDownloadsReason}");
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

        // finds an environment variable that is not valid
        return ApplyTo(new CDNCacheOptions(), settings);
    }

    // an option that was not given uses its environment variable, or else keeps the default of CDNCacheOptions
    public static void SetOptions(ICDNCacheSettings settings, CDNCacheOptions options)
    {
        // the settings are valid by now, so the result is not needed
        _ = ApplyTo(options, settings);
    }

    // the environment variables are for every run, so unlike the options, they are ignored instead of an error when they do not apply
    private static ValidationResult ApplyTo(CDNCacheOptions options, ICDNCacheSettings settings)
    {
        if (settings.DisableCDNCache)
        {
            options.Enabled = false;
            return ValidationResult.Success();
        }

        if (settings.NoDownloadsReason is not null)
            return ValidationResult.Success();

        // a limit option is for using the cache, so it overrides the environment variable that disables it
        if (settings.CDNCacheMaxSizeMB is null && settings.CDNCacheMaxUnusedDays is null && GetVariable(NoCDNCacheVariable) is string noCDNCache)
        {
            if (!TryParseBoolean(noCDNCache, out bool isDisabled))
                return ValidationResult.Error($"The {NoCDNCacheVariable} environment variable must be true, false, 1, or 0");

            if (isDisabled)
            {
                options.Enabled = false;
                return ValidationResult.Success();
            }
        }

        if (settings.CDNCacheMaxSizeMB is long maxSizeMB)
        {
            options.MaxSizeMB = maxSizeMB;
        }
        else if (GetVariable(CDNCacheMaxSizeVariable) is string maxSize)
        {
            if (!long.TryParse(maxSize, CultureInfo.InvariantCulture, out long value) || value < 0)
                return ValidationResult.Error($"The {CDNCacheMaxSizeVariable} environment variable must be 0 or a positive integer");

            options.MaxSizeMB = value;
        }

        if (settings.CDNCacheMaxUnusedDays is int maxUnusedDays)
        {
            options.MaxUnusedDays = maxUnusedDays;
        }
        else if (GetVariable(CDNCacheMaxUnusedDaysVariable) is string maxUnused)
        {
            if (!int.TryParse(maxUnused, CultureInfo.InvariantCulture, out int value) || value < 0)
                return ValidationResult.Error($"The {CDNCacheMaxUnusedDaysVariable} environment variable must be 0 or a positive integer");

            options.MaxUnusedDays = value;
        }

        return ValidationResult.Success();
    }

    // null if it is not set or is empty
    private static string? GetVariable(string name)
    {
        string? value = Environment.GetEnvironmentVariable(name);

        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static bool TryParseBoolean(string value, out bool result)
    {
        result = value == "1";

        return value is "0" or "1" || bool.TryParse(value, out result);
    }
}
