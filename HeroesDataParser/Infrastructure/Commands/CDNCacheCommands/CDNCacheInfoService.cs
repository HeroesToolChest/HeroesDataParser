namespace HeroesDataParser.Infrastructure.Commands.CDNCacheCommands;

public class CDNCacheInfoService : ICDNCacheInfoService
{
    private readonly ILogger<CDNCacheInfoService> _logger;
    private readonly IAnsiConsole _console;

    public CDNCacheInfoService(ILogger<CDNCacheInfoService> logger, IAnsiConsole console)
    {
        _logger = logger;
        _console = console;
    }

    public bool DisplayInfo()
    {
        DirectoryInfo cacheDirectory = new(AppPaths.GetDirectoryPath(Constants.CDNCacheDirectory));

        _console.MarkupLineInterpolated($"[aqua]CDN Cache Directory: {cacheDirectory.FullName}[/]");

        if (!cacheDirectory.Exists)
        {
            _logger.LogInformation("The CDN cache directory {CacheDirectory} does not exist", cacheDirectory.FullName);
            _console.WriteLine("The directory does not exist, nothing is cached");

            return true;
        }

        try
        {
            CDNCacheFileTotals totals = CDNCacheFileTotals.Get(cacheDirectory);

            _logger.LogInformation("The CDN cache directory {CacheDirectory} has {FileCount} files ({TotalSize} bytes)", cacheDirectory.FullName, totals.FileCount, totals.TotalSize);
            _console.WriteLine($"Files: {totals.FileCount}");
            _console.WriteLine($"Size: {FileSizeFormatter.Format(totals.TotalSize)}");

            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogError(ex, "Could not read the CDN cache directory {CacheDirectory}", cacheDirectory.FullName);
            _console.MarkupLineInterpolated($"[red]Error: Could not read the directory: {ex.Message}[/]");

            return false;
        }
    }
}
