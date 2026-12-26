namespace HeroesDataParser;

// paths for the creation of files and directories; logs, casc cdn cache, etc.
public static class AppPaths
{
    private const string DataDirectoryVariable = $"{Constants.EnvironmentVariablePrefix}DATA_DIR";

    private static IConfiguration? _configuration;

    public static void Initialize(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public static string GetDirectory(string subDirectory)
    {
        string fullPath = GetDirectoryPath(subDirectory);

        Directory.CreateDirectory(fullPath);

        return fullPath;
    }

    // does not create the directory
    public static string GetDirectoryPath(string subDirectory)
    {
        return Path.Combine(ResolveBaseDirectory(), subDirectory);
    }

    /// <summary>
    /// Checks if files can be created in a sub-directory, which is created if it does not exist. Prints an error if they cannot.
    /// </summary>
    /// <param name="subDirectory">The name of the sub-directory.</param>
    /// <param name="console">The console to print the error to.</param>
    /// <returns><see langword="true"/> if files can be created; otherwise <see langword="false"/>.</returns>
    public static bool CanWriteTo(string subDirectory, IAnsiConsole console)
    {
        try
        {
            // a directory that exists may not be writable, which is only known by creating a file in it
            string testFilePath = Path.Combine(GetDirectory(subDirectory), Path.GetRandomFileName());
            using FileStream testFile = new(testFilePath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose);

            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            console.MarkupLineInterpolated($"[red]Error: The directory for the logs and the CDN cache cannot be used: {ResolveBaseDirectory()}[/]");
            console.MarkupLineInterpolated($"[red]{ex.Message}[/]");
            console.MarkupLineInterpolated($"[yellow]Set the {DataDirectoryVariable} environment variable to a directory that can be written to[/]");

            return false;
        }
    }

    private static string ResolveBaseDirectory()
    {
        string? environmentalPath = Environment.GetEnvironmentVariable(DataDirectoryVariable);
        if (!string.IsNullOrWhiteSpace(environmentalPath))
            return environmentalPath;

        string exeDirectory = AppContext.BaseDirectory;

#if DEBUG
        return exeDirectory;
#else
        // for development/zip installs
        if (_configuration is not null && _configuration.GetValue<bool>(Constants.PortableConfigurationKey))
            return exeDirectory;

        // tool install
        string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.Create);
        return Path.Combine(localAppData, Constants.AppNameShort);
#endif
    }
}
