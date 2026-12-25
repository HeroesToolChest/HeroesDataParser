using Heroes.MpqTool;
using Microsoft.Extensions.FileSystemGlobbing;

namespace HeroesDataParser.Infrastructure.Commands.MpqExtractCommands;

public class MpqExtractService : IMpqExtractService
{
    // files an MPQ has for itself, which its list of file names does not include
    private static readonly string[] _unlistedFileNames = ["(attributes)", "(signature)"];

    private readonly ILogger<MpqExtractService> _logger;
    private readonly MpqExtractOptions _options;
    private readonly IAnsiConsole _console;

    public MpqExtractService(ILogger<MpqExtractService> logger, IOptions<MpqExtractOptions> options, IAnsiConsole console)
    {
        _logger = logger;
        _options = options.Value;
        _console = console;
    }

    public async Task<bool> Extract(CancellationToken cancellationToken = default)
    {
        string fullOutputDirectory = Path.GetFullPath(_options.OutputDirectory);

        _logger.LogInformation("Extracting {FilePath} to {OutputDirectory}", _options.FilePath, fullOutputDirectory);
        _console.MarkupLineInterpolated($"[aqua]File: {_options.FilePath}[/]");
        DisplayFileFilters();
        _console.MarkupLineInterpolated($"[aqua]Output Directory: {fullOutputDirectory}[/]");

        MpqHeroesArchive mpqArchive;

        try
        {
            mpqArchive = MpqHeroesFile.Open(_options.FilePath);
        }
        catch (Exception ex)
        {
            // a file that is not an MPQ, or a damaged one, can fail in many ways
            _logger.LogError(ex, "Could not open the MPQ file {FilePath}", _options.FilePath);
            _console.MarkupLineInterpolated($"[red]Error: Could not open the MPQ file: {ex.Message}[/]");

            return false;
        }

        using (mpqArchive)
        {
            return await ExtractFiles(mpqArchive, fullOutputDirectory, cancellationToken);
        }
    }

    // the entry of each file in the MPQ by its path, which uses '/' as the separator
    private static Dictionary<string, MpqHeroesArchiveEntry> GetEntries(MpqHeroesArchive mpqArchive)
    {
        List<(string FileName, MpqHeroesArchiveEntry Entry)> unlistedFiles = [];

        foreach (string fileName in _unlistedFileNames)
        {
            if (mpqArchive.TryGetEntry(fileName, out MpqHeroesArchiveEntry? entry))
                unlistedFiles.Add((fileName, entry.Value));
        }

        Dictionary<string, MpqHeroesArchiveEntry> entryByFilePath = new(StringComparer.OrdinalIgnoreCase);

        for (int i = 0; i < mpqArchive.MpqArchiveEntries.Length; i++)
        {
            MpqHeroesArchiveEntry entry = mpqArchive.MpqArchiveEntries[i];

            // a deleted file
            if (!entry.Exists)
                continue;

            string? filePath = entry.FileName?.Replace('\\', '/') ?? unlistedFiles.Find(file => file.Entry.Equals(entry)).FileName;

            // an MPQ only stores the hashes of the names, so a file that is not in its list of file names has no known name.
            // two names can only be the same path if they differ by their separators
            if (filePath is null || !entryByFilePath.TryAdd(filePath, entry))
                entryByFilePath[$"unknown_{i:D4}"] = entry;
        }

        return entryByFilePath;
    }

    private void DisplayFileFilters()
    {
        if (IsExtractingAllFiles())
            _console.MarkupLineInterpolated($"[aqua]Filters: {CASCExtractSettings.AllIncludePattern} (extracting all files)[/]");
        else
            _console.MarkupLineInterpolated($"[aqua]Filters: {string.Join(", ", _options.IncludeFilters)}[/]");

        if (_options.ExcludeFilters.Count > 0)
            _console.MarkupLineInterpolated($"[aqua]Exclude Filters: {string.Join(", ", _options.ExcludeFilters)}[/]");
    }

    private bool IsExtractingAllFiles() => _options.IncludeFilters.Contains(CASCExtractSettings.AllIncludePattern) && _options.ExcludeFilters.Count == 0;

    private IEnumerable<string> FilterFiles(IEnumerable<string> filePaths)
    {
        // the matcher never matches a path that leads outside of its directory, so without filters it is not used, and such a file is reported instead of left out
        if (IsExtractingAllFiles())
            return filePaths;

        Matcher matcher = new(StringComparison.OrdinalIgnoreCase);
        matcher.AddIncludePatterns(_options.IncludeFilters);
        matcher.AddExcludePatterns(_options.ExcludeFilters);

        return filePaths.Where(filePath => matcher.Match(filePath).HasMatches);
    }

    private async Task<bool> ExtractFiles(MpqHeroesArchive mpqArchive, string fullOutputDirectory, CancellationToken cancellationToken)
    {
        Stopwatch stopwatch = Stopwatch.StartNew();

        Dictionary<string, MpqHeroesArchiveEntry> entryByFilePath = GetEntries(mpqArchive);
        IEnumerable<string> filteredFiles = FilterFiles(entryByFilePath.Keys);

        // key is the file path in the MPQ, value is the output path. The names keep their casing
        Dictionary<string, string>? outputPathByFilePath = _options.Flatten
            ? FlattenedOutputPaths.Create(filteredFiles, filePath => Path.GetFileName(filePath), _options.DuplicateHandling, _logger, _console)
            : filteredFiles.ToDictionary(filePath => filePath, filePath => filePath.Replace('/', Path.DirectorySeparatorChar), StringComparer.OrdinalIgnoreCase);

        if (outputPathByFilePath is null)
            return false;

        int totalFiles = outputPathByFilePath.Count;
        long totalSize = outputPathByFilePath.Keys.Sum(filePath => (long)entryByFilePath[filePath].FileSize);

        _console.WriteLine($"Total files to extract: {totalFiles} ({FileSizeFormatter.Format(totalSize)})");
        _logger.LogInformation("Total files to extract: {FileCount} ({TotalSize} bytes)", totalFiles, totalSize);

        if (totalFiles == 0)
        {
            _logger.LogWarning("No files matched the filters");
            _console.MarkupLine("[yellow]No files matched the filters[/]");

            return true;
        }

        int extractedCount = 0;
        int failedCount = 0;
        long extractedSize = 0;

        try
        {
            // one at a time, as the archive reads all of its files from the same stream
            foreach ((string filePath, string outputPath) in outputPathByFilePath)
            {
                cancellationToken.ThrowIfCancellationRequested();

                try
                {
                    extractedSize += await ExtractFile(mpqArchive, entryByFilePath[filePath], fullOutputDirectory, outputPath, cancellationToken);
                    extractedCount++;
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogError(ex, "Failed to extract file: {FilePath}", filePath);
                    _console.MarkupLineInterpolated($"[yellow]Failed to extract {filePath}: {ex.Message}[/]");

                    failedCount++;
                }
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            int notExtractedCount = totalFiles - extractedCount - failedCount;

            _logger.LogWarning("Extraction cancelled, {NotExtractedCount} file(s) were not extracted", notExtractedCount);
            _console.MarkupLineInterpolated($"[yellow]Extraction cancelled, {notExtractedCount} file(s) were not extracted[/]");

            return false;
        }

        if (failedCount > 0)
        {
            _logger.LogWarning("Failed to extract {FailedCount} file(s)", failedCount);
            _console.MarkupLineInterpolated($"[yellow]Failed to extract {failedCount} file(s)[/]");
        }

        _logger.LogInformation("Total files extracted: {ExtractedCount} ({TotalSize} bytes)", extractedCount, extractedSize);
        _console.MarkupLineInterpolated($"Total files extracted: {extractedCount} ({FileSizeFormatter.Format(extractedSize)})");
        _console.MarkupLineInterpolated($"Extraction completed in {stopwatch.Elapsed.TotalSeconds:0.####} seconds");

        return failedCount == 0;
    }

    // returns the number of bytes written
    private async Task<long> ExtractFile(MpqHeroesArchive mpqArchive, MpqHeroesArchiveEntry entry, string fullOutputDirectory, string outputPath, CancellationToken cancellationToken)
    {
        // full, so a ".." in the path is resolved before the check
        string outputFilePath = Path.GetFullPath(Path.Combine(fullOutputDirectory, outputPath));

        // the names come from the MPQ, so one could point anywhere
        if (!CASCExtractService.IsPathInDirectory(fullOutputDirectory, outputFilePath))
            throw new InvalidOperationException("The path is outside the output directory");

        // checked here, as the library returns the encrypted data of some entries instead of throwing
        if (entry.IsEncrypted)
            throw new NotSupportedException("The file is encrypted");

        _logger.LogTrace("Extracting file to {OutputFilePath}", outputFilePath);

        // decompressed into memory first, so a file that can't be read leaves no empty file behind
        await using Stream entryStream = mpqArchive.DecompressEntry(entry);

        Directory.CreateDirectory(Path.GetDirectoryName(outputFilePath)!);

        // created outside the try, so a file that could not be created (e.g. one in use) is not deleted
        FileStream fileStream = File.Create(outputFilePath);

        try
        {
            await using (fileStream)
            {
                await entryStream.CopyToAsync(fileStream, cancellationToken);

                return fileStream.Length;
            }
        }
        catch
        {
            // disposed by now, so it can be deleted; a partly written file is not left behind
            TryDeleteFile(outputFilePath);
            throw;
        }
    }

    private void TryDeleteFile(string filePath)
    {
        try
        {
            File.Delete(filePath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(ex, "Could not delete the partly written file {FilePath}", filePath);
        }
    }
}
