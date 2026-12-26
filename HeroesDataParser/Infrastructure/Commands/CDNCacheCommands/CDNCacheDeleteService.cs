namespace HeroesDataParser.Infrastructure.Commands.CDNCacheCommands;

public class CDNCacheDeleteService : ICDNCacheDeleteService
{
    private readonly ILogger<CDNCacheDeleteService> _logger;
    private readonly IAnsiConsole _console;

    public CDNCacheDeleteService(ILogger<CDNCacheDeleteService> logger, IAnsiConsole console)
    {
        _logger = logger;
        _console = console;
    }

    public bool Delete()
    {
        DirectoryInfo cacheDirectory = new(AppPaths.GetDirectoryPath(Constants.CDNCacheDirectory));

        _console.MarkupLineInterpolated($"[aqua]CDN Cache Directory: {cacheDirectory.FullName}[/]");

        if (!cacheDirectory.Exists)
        {
            _logger.LogInformation("The CDN cache directory {CacheDirectory} does not exist", cacheDirectory.FullName);
            _console.WriteLine("The directory does not exist, there is nothing to delete");

            return true;
        }

        try
        {
            (int fileCount, long totalSize) = GetFileTotals(cacheDirectory);

            cacheDirectory.Delete(true);

            _logger.LogInformation("Deleted the CDN cache directory {CacheDirectory} with {FileCount} files ({TotalSize} bytes)", cacheDirectory.FullName, fileCount, totalSize);
            _console.WriteLine($"Deleted {fileCount} file(s) ({FileSizeFormatter.Format(totalSize)})");

            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // the files that could be deleted are gone by now, which is fine as the missing ones are downloaded again
            _logger.LogError(ex, "Could not delete the CDN cache directory {CacheDirectory}", cacheDirectory.FullName);
            _console.MarkupLineInterpolated($"[red]Error: Could not delete all of the directory: {ex.Message}[/]");
            _console.MarkupLine("[yellow]Make sure that no other instance is running and try again[/]");

            return false;
        }
    }

    private static (int FileCount, long TotalSize) GetFileTotals(DirectoryInfo directory)
    {
        // links are not followed, as deleting the directory does not delete what they point to
        EnumerationOptions enumerationOptions = new()
        {
            RecurseSubdirectories = true,
            AttributesToSkip = FileAttributes.ReparsePoint,
        };

        int fileCount = 0;
        long totalSize = 0;

        foreach (FileInfo file in directory.EnumerateFiles("*", enumerationOptions))
        {
            fileCount++;
            totalSize += file.Length;
        }

        return (fileCount, totalSize);
    }
}
