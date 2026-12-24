using Heroes.MpqTool;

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

    // the path of each file in the MPQ along with its entry
    private static List<(string FilePath, MpqHeroesArchiveEntry Entry)> GetFiles(MpqHeroesArchive mpqArchive)
    {
        List<(string FilePath, MpqHeroesArchiveEntry Entry)> unlistedFiles = [];

        foreach (string fileName in _unlistedFileNames)
        {
            if (mpqArchive.TryGetEntry(fileName, out MpqHeroesArchiveEntry? entry))
                unlistedFiles.Add((fileName, entry.Value));
        }

        List<(string FilePath, MpqHeroesArchiveEntry Entry)> files = [];

        for (int i = 0; i < mpqArchive.MpqArchiveEntries.Length; i++)
        {
            MpqHeroesArchiveEntry entry = mpqArchive.MpqArchiveEntries[i];

            // a deleted file
            if (!entry.Exists)
                continue;

            // an MPQ only stores the hashes of the names, so a file that is not in its list of file names has no known name
            string filePath = entry.FileName
                ?? unlistedFiles.Find(file => file.Entry.Equals(entry)).FilePath
                ?? $"unknown_{i:D4}";

            files.Add((filePath, entry));
        }

        return files;
    }

    private static string NormalizePath(string filePath) => filePath.Replace('\\', Path.DirectorySeparatorChar).Replace('/', Path.DirectorySeparatorChar);

    private async Task<bool> ExtractFiles(MpqHeroesArchive mpqArchive, string fullOutputDirectory, CancellationToken cancellationToken)
    {
        Stopwatch stopwatch = Stopwatch.StartNew();

        List<(string FilePath, MpqHeroesArchiveEntry Entry)> files = GetFiles(mpqArchive);

        _console.WriteLine($"Total files to extract: {files.Count} ({FileSizeFormatter.Format(files.Sum(file => (long)file.Entry.FileSize))})");
        _logger.LogInformation("Total files to extract: {FileCount}", files.Count);

        int extractedCount = 0;
        int failedCount = 0;
        long extractedSize = 0;

        try
        {
            // one at a time, as the archive reads all of its files from the same stream
            foreach ((string filePath, MpqHeroesArchiveEntry entry) in files)
            {
                cancellationToken.ThrowIfCancellationRequested();

                try
                {
                    extractedSize += await ExtractFile(mpqArchive, entry, fullOutputDirectory, filePath, cancellationToken);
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
            int notExtractedCount = files.Count - extractedCount - failedCount;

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
    private async Task<long> ExtractFile(MpqHeroesArchive mpqArchive, MpqHeroesArchiveEntry entry, string fullOutputDirectory, string filePath, CancellationToken cancellationToken)
    {
        // full, so a ".." in the path is resolved before the check
        string outputFilePath = Path.GetFullPath(Path.Combine(fullOutputDirectory, NormalizePath(filePath)));

        // the names come from the MPQ, so one could point anywhere
        if (!CASCExtractService.IsPathInDirectory(fullOutputDirectory, outputFilePath))
            throw new InvalidOperationException("The path is outside the output directory");

        // checked here, as the library returns the encrypted data of some entries instead of throwing
        if (entry.IsEncrypted)
            throw new NotSupportedException("The file is encrypted");

        _logger.LogTrace("Extracting file: {FilePath} to {OutputFilePath}", filePath, outputFilePath);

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
