using Serilog;

namespace HeroesDataParser;

// the settings of the appsettings.json file and the optional appsettings.release.json file that overrides it
internal static class AppSettings
{
    public const string FileName = "appsettings.json";
    public const string OverrideFileName = "appsettings.release.json";

    /// <summary>
    /// Loads the settings files. Prints an error if a file or one of its settings is not valid.
    /// </summary>
    /// <param name="directory">The directory of the settings files.</param>
    /// <param name="console">The console to print the errors to.</param>
    /// <returns>The settings, or <see langword="null"/> if they are not valid.</returns>
    public static IConfigurationRoot? Load(string directory, IAnsiConsole console)
    {
        try
        {
            IConfigurationRoot configuration = Build(directory);

            Validate(configuration);

            return configuration;
        }
        catch (InvalidDataException ex)
        {
            // the message has the path of the file, and the innermost one has the position of the error
            console.MarkupLineInterpolated($"[red]Error: {ex.Message}[/]");
            console.MarkupLineInterpolated($"[red]{ex.GetBaseException().Message}[/]");
        }
        catch (InvalidOperationException ex)
        {
            string overrideFilePath = Path.Join(directory, OverrideFileName);
            string filePath = File.Exists(overrideFilePath) ? overrideFilePath : Path.Join(directory, FileName);

            console.MarkupLineInterpolated($"[red]Error: {ex.Message}[/]");
            console.MarkupLineInterpolated($"[yellow]Check the settings in '{filePath}'[/]");
        }

        return null;
    }

    private static IConfigurationRoot Build(string directory)
    {
        return new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(directory, FileName), optional: false, reloadOnChange: false)
#if DEBUG
            .AddJsonFile(Path.Combine(directory, "appsettings.Development.json"), optional: true, reloadOnChange: false)
#endif
            .AddJsonFile(Path.Combine(directory, OverrideFileName), optional: true, reloadOnChange: false)
            .Build();
    }

    // reads the settings, so that a value that is not valid is found here instead of when it is first used
    private static void Validate(IConfigurationRoot configuration)
    {
        _ = configuration.GetSection(nameof(RootOptions)).Get<RootOptions>();
        _ = configuration.GetValue<bool>(Constants.PortableConfigurationKey);
        _ = new LoggerConfiguration().ReadFrom.Configuration(configuration);
    }
}
