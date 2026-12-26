namespace HeroesDataParser.Infrastructure.Commands.CDNCacheCommands;

public class CDNCacheDeleteService : ICDNCacheDeleteService
{
    private readonly ILogger<CDNCacheDeleteService> _logger;
    private readonly CDNCacheDeleteOptions _options;
    private readonly IAnsiConsole _console;

    public CDNCacheDeleteService(ILogger<CDNCacheDeleteService> logger, IOptions<CDNCacheDeleteOptions> options, IAnsiConsole console)
    {
        _logger = logger;
        _options = options.Value;
        _console = console;
    }

    public async Task<bool> Delete(CancellationToken cancellationToken = default)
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
            CDNCacheFileTotals totals = CDNCacheFileTotals.Get(cacheDirectory);

            if (!_options.SkipConfirmation && !await Confirm(totals, cancellationToken))
                return false;

            cacheDirectory.Delete(true);

            _logger.LogInformation("Deleted the CDN cache directory {CacheDirectory} with {FileCount} files ({TotalSize} bytes)", cacheDirectory.FullName, totals.FileCount, totals.TotalSize);
            _console.WriteLine($"Deleted {totals.FileCount} file(s) ({FileSizeFormatter.Format(totals.TotalSize)})");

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

    private async Task<bool> Confirm(CDNCacheFileTotals totals, CancellationToken cancellationToken)
    {
        // can't be asked for, e.g. when run from a script
        if (!_console.Profile.Capabilities.Interactive)
        {
            _logger.LogError("Missing the --yes option in a non-interactive console");
            _console.MarkupLine("[red]The --yes option is required, since the console does not allow input[/]");

            return false;
        }

        bool isConfirmed = false;

        try
        {
            isConfirmed = await _console.ConfirmAsync($"Delete the directory with {totals.FileCount} file(s) ({FileSizeFormatter.Format(totals.TotalSize)})?", false, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // the same as answering no, on its own line as the prompt has no answer
            _console.WriteLine();
        }

        if (!isConfirmed)
        {
            _logger.LogWarning("Deletion of the CDN cache directory cancelled");
            _console.MarkupLine("[yellow]Cancelled, nothing was deleted[/]");
        }

        return isConfirmed;
    }
}
