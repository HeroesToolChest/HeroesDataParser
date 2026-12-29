using Microsoft.Extensions.FileSystemGlobbing;

namespace HeroesDataParser.Infrastructure.Commands.CASCExtractCommands;

public class CASCExtractService : ICASCExtractService
{
    private const string RootDirectory = "mods";

    private readonly ILogger<CASCExtractService> _logger;
    private readonly CASCExtractOptions _options;
    private readonly IAnsiConsole _console;
    private readonly ICASCStorageService _cascStorageService;
    private readonly ConnectionMonitor _connectionMonitor;
    private readonly ResiliencePipeline _pipeline;

    private readonly Stopwatch _stopwatch = new();

    private readonly JsonSerializerOptions _jsonSerializerOptions = new()
    {
        WriteIndented = true,
        NewLine = "\n",
    };

    public CASCExtractService(
        ILogger<CASCExtractService> logger,
        IOptions<CASCExtractOptions> options,
        IAnsiConsole console,
        ICASCStorageService cascStorageService,
        ConnectionMonitor connectionMonitor,
        ResiliencePipelineProvider<string> pipelineProvider)
    {
        _logger = logger;
        _options = options.Value;
        _console = console;
        _cascStorageService = cascStorageService;
        _connectionMonitor = connectionMonitor;
        _pipeline = pipelineProvider.GetPipeline(Constants.CASCFileExtractorPipeline);
    }

    public async Task<bool> RootDirectoryExtract(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Load storage type {StorageType}", _options.StorageLoad.Type);

        try
        {
            CASCStorageConfig cascConfig = _cascStorageService.GetCASCConfig(_options.StorageLoad);

            HeroesDataVersion? heroesDataVersion = await _cascStorageService.GetVersion(cascConfig, cancellationToken);

            DisplayHeroesVersion(heroesDataVersion);
            DisplayStorageType();
            DisplayFileFilters();
            DisplayOutputDirectory();
            DisplayDownloadMissingWarning();

            string fullOutputDirectory = Path.GetFullPath(_options.OutputDirectory);

            _stopwatch.Start();

            using CASCStorage cascStorage = await _cascStorageService.Open(cascConfig, cancellationToken);

            // opening can finish even after a cancel, so it is checked before the files are listed
            cancellationToken.ThrowIfCancellationRequested();

            _stopwatch.Stop();

            _console.MarkupLineInterpolated($"Load time: {_stopwatch.Elapsed.TotalSeconds:0.####} seconds");

            return await ExtractFiles(cascStorage, fullOutputDirectory, heroesDataVersion, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // cancelled before the extraction started; ExtractFiles reports a cancelled extraction itself
            _logger.LogWarning("Extraction cancelled");
            _console.MarkupLine("[yellow]Extraction cancelled[/]");

            return false;
        }
    }

    internal static string NormalizePath(ReadOnlySpan<char> filePath)
    {
        if (filePath.IsEmpty || filePath.IsWhiteSpace())
            return string.Empty;

        return string.Create(filePath.Length, filePath, static (buffer, path) =>
        {
            path.CopyTo(buffer);
            NormalizePath(buffer);
        });
    }

    // whether a file whose extraction threw this is tried again. These fail the same way every time, so retrying only delays the other files.
    // a failed download is retried: TACTLib throws a plain Exception once every CDN server has failed, so it can't be told apart by its type
    internal static bool IsRetryableException(Exception exception) =>
        exception is not (OperationCanceledException
            or FileNotFoundException
            or DirectoryNotFoundException
            or PathTooLongException
            or UnauthorizedAccessException
            or ArgumentException
            or NotSupportedException
            or ObjectDisposedException);

    // whether opening a file threw this because it is missing from a local storage and could not be downloaded.
    // TACTLib only downloads a file of a local storage if it can't be read from there, and throws a plain Exception if that fails
    internal static bool IsMissingFileDownloadFailure(Exception exception, CASCStorageConfig cascConfig) =>
        !cascConfig.IsOnline && cascConfig.DownloadMissingLocalFiles && exception.GetType() == typeof(Exception);

    // whether opening a file threw this because it is not installed in a local storage, and it was chosen to not download those files, so it is skipped.
    // a file that is installed but can't be read (e.g. damaged) throws another exception
    internal static bool IsNotInstalled(Exception exception, CASCStorageConfig cascConfig) =>
        !cascConfig.IsOnline && !cascConfig.DownloadMissingLocalFiles && exception is FileNotFoundException;

    // the number of files extracted at a time. concurrency is the --concurrency option, -1 for the default.
    // an online storage spends most of its time waiting on downloads, so by default it extracts as many files at a time as the storage downloads at a time.
    // a local storage is limited by the disk and decompression, so by default it uses one per processor (-1)
    internal static int GetMaxDegreeOfParallelism(int concurrency, CASCStorageConfig cascConfig)
    {
        if (concurrency > 0)
            return concurrency;

        return cascConfig.IsOnline ? cascConfig.PrefetchParallelism : -1;
    }

    // whether a file is inside a directory (at any depth); both are full paths. Comparing the start of the paths is not enough, as C:\out2\file starts with C:\out.
    internal static bool IsPathInDirectory(string fullDirectoryPath, string fullFilePath)
    {
        string relativePath = Path.GetRelativePath(fullDirectoryPath, fullFilePath);

        // "." is the directory itself, and a rooted path is on another drive
        if (relativePath == "." || Path.IsPathRooted(relativePath))
            return false;

        return relativePath != ".." && !relativePath.StartsWith($"..{Path.DirectorySeparatorChar}", StringComparison.Ordinal);
    }

    internal static ModsInfoFile CreateModsInfoFile(HeroesDataVersion heroesDataVersion, DateTimeOffset extractedDate)
    {
        // the version is written without the ptr suffix, as IsPtr is its own property
        HeroesDataVersion versionWithoutPtr = new(heroesDataVersion.Major, heroesDataVersion.Minor, heroesDataVersion.Revision, heroesDataVersion.Build, isPtr: false);

        return new ModsInfoFile()
        {
            Version = versionWithoutPtr.GetAsVersionString(),
            IsPtr = heroesDataVersion.IsPtr,
            HdpVersion = AppVersion.GetAppVersion(),
            ExtractedDate = extractedDate,
        };
    }

    internal static string GetInfoFilePath(string fullOutputDirectory) => Path.Combine(fullOutputDirectory, RootDirectory, HeroesLoader.ModsHdpInfoFileName);

    internal static Dictionary<string, string> GetOutputPaths(IEnumerable<string> filteredFiles)
    {
        Dictionary<string, string> outputPathByOriginalFilePath = new(StringComparer.OrdinalIgnoreCase);

        foreach (string file in filteredFiles)
        {
            outputPathByOriginalFilePath[file] = NormalizePath(file);
        }

        return outputPathByOriginalFilePath;
    }

    internal void DisplayHeroesVersion(HeroesDataVersion? heroesDataVersion)
    {
        if (heroesDataVersion is null)
        {
            _logger.LogWarning("Could not determine Heroes of the Storm data version from the selected storage");
            _console.MarkupLineInterpolated($"[yellow]Version: UNKNOWN[/]");
        }
        else
        {
            _console.MarkupLineInterpolated($"[aqua]Version: [bold]{heroesDataVersion}[/][/]");
        }
    }

    internal void DisplayStorageType()
    {
        if (_options.StorageLoad.Type == StorageType.Game)
        {
            _logger.LogInformation("Loading heroes data by game storage");

            string downloadMissing = _options.StorageLoad.DownloadMissing ? " (missing files are downloaded)" : string.Empty;

            _console.MarkupLineInterpolated($"[aqua]Storage: 'Heroes of the Storm' directory{downloadMissing}[/]");
        }
        else
        {
            _logger.LogInformation("Downloading heroes data by online storage");

            _console.MarkupLine("[aqua]Storage: Online[/]");
        }
    }

    internal void DisplayFileFilters()
    {
        if (_options.IncludeFilters.Count == 1 && _options.IncludeFilters.First() == CASCExtractSettings.AllIncludePattern)
        {
            _logger.LogInformation("No filters applied, extracting all files");
            _console.MarkupLineInterpolated($"[aqua]Filters: {CASCExtractSettings.AllIncludePattern} (extracting all files)[/]");
        }
        else
        {
            if (_logger.IsEnabled(LogLevel.Information))
                _logger.LogInformation("Applying filters: {FileFilters}", string.Join(", ", _options.IncludeFilters));

            _console.MarkupLineInterpolated($"[aqua]Filters: {string.Join(", ", _options.IncludeFilters)}[/]");
        }
    }

    internal void DisplayOutputDirectory()
    {
        string fullOutputDirectory = Path.GetFullPath(_options.OutputDirectory);

        _logger.LogInformation("Output directory: {OutputDirectory}", fullOutputDirectory);
        _console.MarkupLineInterpolated($"[aqua]Output Directory: {fullOutputDirectory}[/]");
    }

    // warns that extracting everything from a local storage can download a lot
    internal void DisplayDownloadMissingWarning()
    {
        // with an include filter, only the selected files are downloaded
        if (!_options.StorageLoad.DownloadMissing || !_options.IncludeFilters.Contains(CASCExtractSettings.AllIncludePattern))
            return;

        _logger.LogWarning("No include filter, so all the files that are not installed are downloaded");
        _console.MarkupLine("[yellow]Warning: Without an --include-filter, all the files that are not installed are also downloaded, such as the voices of the other languages. This can be more than 20 GiB and can take a very long time. Use --no-download-missing to only extract the installed files.[/]");
    }

    // whether the connection was lost since the snapshot. Only for an online storage, as the installed files of a local one can still be extracted
    internal bool IsConnectionLost(CASCStorageConfig cascConfig, ConnectionSnapshot connectionSnapshot) =>
        cascConfig.IsOnline && _connectionMonitor.IsLostSince(connectionSnapshot);

    // the extraction is stopped by a cancel or a lost connection
    internal void DisplayStopped(int notExtractedCount, bool isCancelled)
    {
        if (isCancelled)
        {
            _console.MarkupLineInterpolated($"[yellow]Extraction cancelled, {notExtractedCount} file(s) were not extracted[/]");
            _logger.LogWarning("Extraction cancelled, {NotExtractedCount} file(s) were not extracted", notExtractedCount);
        }
        else
        {
            _console.MarkupLineInterpolated($"[red]Error: The connection to Blizzard's servers was lost, {notExtractedCount} file(s) were not extracted[/]");
            _console.MarkupLine("[yellow]Check the internet connection and run the command again.[/]");
            _logger.LogError("The connection was lost, {NotExtractedCount} file(s) were not extracted", notExtractedCount);
        }
    }

    internal Dictionary<string, string>? GetFlattenedOutputPaths(IEnumerable<string> filteredFiles) =>
        FlattenedOutputPaths.Create(filteredFiles, filePath => Path.GetFileName(filePath).ToLowerInvariant(), _options.DuplicateHandling, _logger, _console);

    // deletes the info file of an earlier run in the mods directory, if there is one. Returns false if it could not be deleted.
    // it is kept if this run writes no files to the mods directory (none to extract, or they are flattened), as it is still correct for the files there
    internal bool TryDeleteExistingInfoFile(string fullOutputDirectory, int totalFiles)
    {
        if (_options.Flatten || totalFiles == 0)
            return true;

        string infoFilePath = GetInfoFilePath(fullOutputDirectory);

        // false for a directory of the same name, which is left for creating the new file to report
        if (!File.Exists(infoFilePath))
            return true;

        try
        {
            File.Delete(infoFilePath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogError(ex, "Could not delete the existing info file {InfoFilePath}", infoFilePath);
            _console.MarkupLineInterpolated($"[red]Error: Could not delete the existing {HeroesLoader.ModsHdpInfoFileName} file, so the extraction did not start: {ex.Message}[/]");

            return false;
        }

        _logger.LogInformation("Deleted the existing info file {InfoFilePath}", infoFilePath);

        return true;
    }

    // creates the info file in the mods directory, which a later parse of the directory reads the version from.
    // returns false if it could not be created; an unknown version is not a failure, it only leaves the file out
    internal async Task<bool> TryCreateInfoFile(string fullOutputDirectory, HeroesDataVersion? heroesDataVersion)
    {
        string infoFilePath = GetInfoFilePath(fullOutputDirectory);

        // a version of 0.0.0.0 would be read back as a real version when the mods directory is parsed, while no file leaves it unknown
        if (heroesDataVersion is null)
        {
            _logger.LogWarning("The version is unknown, so no {InfoFileName} file was created", HeroesLoader.ModsHdpInfoFileName);
            _console.MarkupLineInterpolated($"[yellow]The version is unknown, so no {HeroesLoader.ModsHdpInfoFileName} file was created[/]");

            return true;
        }

        FileStream fileStream;

        try
        {
            fileStream = File.Create(infoFilePath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            DisplayInfoFileError(ex, infoFilePath);
            return false;
        }

        try
        {
            await using (fileStream)
            {
                await JsonSerializer.SerializeAsync(fileStream, CreateModsInfoFile(heroesDataVersion, DateTimeOffset.UtcNow), _jsonSerializerOptions);
            }

            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // a partly written file could not be read back when the mods directory is parsed
            TryDeleteFile(infoFilePath);

            DisplayInfoFileError(ex, infoFilePath);
            return false;
        }
    }

    private static void NormalizePath(Span<char> filePath)
    {
        if (filePath.IsEmpty)
            return;

        for (int i = 0; i < filePath.Length; i++)
        {
            if (filePath[i] is '/' or '\\')
                filePath[i] = Path.DirectorySeparatorChar;
            else
                filePath[i] = char.ToLowerInvariant(filePath[i]);
        }
    }

    private static async Task<Stream> OpenFile(CASCStorage cascStorage, string filePath, CancellationToken cancellationToken)
    {
        try
        {
            return await cascStorage.OpenFileAsync(filePath, cancellationToken);
        }
        catch (Exception ex) when (IsMissingFileDownloadFailure(ex, cascStorage.Config))
        {
            // the requests were already retried, so this type is not retried again (see IsRetryableException)
            throw new FileNotFoundException("The file is not installed and could not be downloaded", filePath, ex);
        }
    }

    private async Task<bool> ExtractFiles(CASCStorage cascStorage, string fullOutputDirectory, HeroesDataVersion? heroesDataVersion, CancellationToken cancellationToken)
    {
        _stopwatch.Restart();

        _logger.LogInformation("Getting files for extraction");

        // listing every file of the storage and adding up their sizes takes a few seconds, so a spinner shows it is working
        (Dictionary<string, string>? outputPathByOriginalFilePath, long totalSize) = _console.Status()
            .Spinner(Spinner.Known.Default)
            .SpinnerStyle(Style.Parse("yellow bold"))
            .Start("[yellow bold]Getting files for extraction...[/]", _ =>
            {
                // filtered files to extract based on include/exclude filters
                Dictionary<string, string>? filePaths = GetFilePaths(cascStorage, cancellationToken);

                return filePaths is null
                    ? (null, 0L)
                    : (filePaths, GetTotalFileSize(cascStorage, filePaths.Keys, cancellationToken));
            });

        _stopwatch.Stop();
        _logger.LogInformation("Got the files for extraction in {ElapsedSeconds} seconds", _stopwatch.Elapsed.TotalSeconds);

        if (outputPathByOriginalFilePath is null)
            return false;

        int totalFiles = outputPathByOriginalFilePath.Count;

        _console.WriteLine($"Total files to extract: {totalFiles} ({FileSizeFormatter.Format(totalSize)})");
        _logger.LogInformation("Total files to extract: {FileCount} ({TotalSize} bytes)", totalFiles, totalSize);

        if (totalFiles == 0)
        {
            _logger.LogWarning("No files matched the filters");
            _console.MarkupLine("[yellow]No files matched the filters[/]");

            return true;
        }

        // an info file from an earlier run would label the files of this one with its version if this run does not finish (cancelled, every file failed)
        // or its version is unknown, so it is deleted before the first file is written, and a new one is only created once the extraction is done
        if (!TryDeleteExistingInfoFile(fullOutputDirectory, totalFiles))
            return false;

        int maxDegreeOfParallelism = GetMaxDegreeOfParallelism(_options.Concurrency, cascStorage.Config);

        _logger.LogInformation("Extracting with a max degree of parallelism of {MaxDegreeOfParallelism}", maxDegreeOfParallelism);

        ExtractionCounts counts = new();
        bool isStopped = false;

        // also cancelled when the connection is lost
        using CancellationTokenSource stopTokenSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        _stopwatch.Restart();

        try
        {
            await _console.Progress()
                .Columns(
                [
                    new TaskDescriptionColumn(),
                    new ProgressBarColumn(),
                    new FilesProgressColumn(),
                    new ProgressSizeColumn(),
                ])
                .StartAsync(async ctx =>
                {
                    // the bar counts the bytes of the extracted files, so a skipped or failed file leaves the bar short of the end.
                    // the files are counted in the task's state. At least 1, so a total that is not known still has a bar
                    ProgressTask progressTask = ctx.AddTask("Extracting", maxValue: Math.Max(totalSize, 1));
                    progressTask.State.Update<int>(FilesProgressColumn.TotalFilesKey, _ => totalFiles);

                    ParallelOptions parallelOptions = new()
                    {
                        MaxDegreeOfParallelism = maxDegreeOfParallelism,
                        CancellationToken = stopTokenSource.Token,
                    };

                    try
                    {
                        await Parallel.ForEachAsync(outputPathByOriginalFilePath, parallelOptions, async (entry, token) =>
                        {
                            await ExtractFile(cascStorage, fullOutputDirectory, entry.Key, entry.Value, counts, progressTask, stopTokenSource, token);
                        });
                    }
                    finally
                    {
                        // the sizes are read from the storage ahead of time, so they may not add up to what was written; a complete extraction fills the bar
                        if (counts.Extracted == totalFiles)
                            progressTask.Value = progressTask.MaxValue;

                        // marks the task as finished even when it did not reach the end, so it is shown as incomplete
                        progressTask.StopTask();
                    }
                });
        }
        catch (OperationCanceledException) when (stopTokenSource.IsCancellationRequested)
        {
            isStopped = true;
        }

        _stopwatch.Stop();

        if (isStopped)
            DisplayStopped(totalFiles - counts.Extracted - counts.Skipped - counts.NotInstalled - counts.Failed, isCancelled: cancellationToken.IsCancellationRequested);

        if (counts.Skipped > 0)
        {
            _console.MarkupLineInterpolated($"[yellow]Skipped {counts.Skipped} file(s) with a path outside the output directory[/]");
            _logger.LogWarning("Skipped {SkippedCount} file(s) with a path outside the output directory", counts.Skipped);
        }

        if (counts.NotInstalled > 0)
        {
            _console.MarkupLineInterpolated($"[yellow]Skipped {counts.NotInstalled} file(s) that are not installed[/]");
            _logger.LogWarning("Skipped {NotInstalledCount} file(s) that are not installed", counts.NotInstalled);
        }

        if (counts.Failed > 0)
            DisplayFailedFiles(counts);

        // an extraction that was stopped is not complete, so it gets no info file (an earlier one was deleted when the run started)
        bool isInfoFileCreated = true;

        if (counts.Extracted > 0 && !_options.Flatten && !isStopped)
            isInfoFileCreated = await TryCreateInfoFile(fullOutputDirectory, heroesDataVersion);

        _console.MarkupLineInterpolated($"Total files extracted: {counts.Extracted} ({FileSizeFormatter.Format(counts.ExtractedSize)})");

        if (isStopped)
        {
            _console.MarkupLineInterpolated($"Extraction stopped after {_stopwatch.Elapsed.TotalSeconds:0.####} seconds");
            _logger.LogInformation("Extraction stopped after {ElapsedSeconds} seconds", _stopwatch.Elapsed.TotalSeconds);
        }
        else
        {
            _console.MarkupLineInterpolated($"Extraction completed in {_stopwatch.Elapsed.TotalSeconds:0.####} seconds");
            _logger.LogInformation("Extraction completed in {ElapsedSeconds} seconds", _stopwatch.Elapsed.TotalSeconds);
        }

        _logger.LogInformation("Total files extracted: {ExtractedCount} ({TotalSize} bytes)", counts.Extracted, counts.ExtractedSize);

        // a skipped file is not a failure: it was left out on purpose
        return !isStopped && counts.Failed == 0 && isInfoFileCreated;
    }

    private async Task ExtractFile(CASCStorage cascStorage, string fullOutputDirectory, string originalFilePath, string extractFilePath, ExtractionCounts counts, ProgressTask progressTask, CancellationTokenSource stopTokenSource, CancellationToken cancellationToken)
    {
        try
        {
            long? bytesWritten = await _pipeline.ExecuteAsync(
                async token =>
                {
                    ConnectionSnapshot connectionSnapshot = _connectionMonitor.GetSnapshot();

                    try
                    {
                        return await CreateFile(cascStorage, fullOutputDirectory, originalFilePath, extractFilePath, token);
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException && IsConnectionLost(cascStorage.Config, connectionSnapshot))
                    {
                        // every server was tried several times, and the other files can't be downloaded either
                        _logger.LogError(ex, "The connection was lost while extracting file: {FilePath}", originalFilePath);

                        await stopTokenSource.CancelAsync();
                        throw new OperationCanceledException(ex.Message, ex, stopTokenSource.Token);
                    }
                },
                cancellationToken);

            if (bytesWritten is null)
            {
                counts.AddSkipped();
                return;
            }

            counts.AddExtracted(bytesWritten.Value);
            progressTask.Increment(bytesWritten.Value);
            progressTask.State.Update<int>(FilesProgressColumn.CompletedFilesKey, completedFiles => completedFiles + 1);
        }
        catch (OperationCanceledException) when (stopTokenSource.IsCancellationRequested)
        {
            // not a failure of this file; ends the extraction
            throw;
        }
        catch (Exception ex) when (IsNotInstalled(ex, cascStorage.Config))
        {
            _logger.LogDebug("Skipping file that is not installed: {FilePath}", originalFilePath);
            counts.AddNotInstalled();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to extract file: {FilePath}", originalFilePath);
            counts.AddFailed(originalFilePath, ex.Message);
        }
    }

    private void DisplayFailedFiles(ExtractionCounts counts)
    {
        const int maxFilesShown = 10;

        _console.MarkupLineInterpolated($"[yellow]Failed to extract {counts.Failed} file(s):[/]");
        _logger.LogWarning("Failed to extract {FailedCount} file(s)", counts.Failed);

        IEnumerable<(string FilePath, string Reason)> failures = counts.Failures
            .OrderBy(failure => failure.FilePath, StringComparer.OrdinalIgnoreCase)
            .Take(maxFilesShown);

        foreach ((string filePath, string reason) in failures)
        {
            _console.MarkupLineInterpolated($"[yellow]  {filePath}: {reason}[/]");
        }

        if (counts.Failed > maxFilesShown)
            _console.MarkupLineInterpolated($"[yellow]  ...and {counts.Failed - maxFilesShown} more[/]");

        _console.MarkupLineInterpolated($"[yellow]See the log for details: {SerilogLogging.LogDirectoryPath}[/]");
    }

    private Dictionary<string, string>? GetFilePaths(CASCStorage cascStorage, CancellationToken cancellationToken)
    {
        if (!cascStorage.DirectoryExists(RootDirectory))
        {
            _logger.LogError("Root directory not found in storage: {RootDirectory}", RootDirectory);
            _console.MarkupLineInterpolated($"[red]Error: Root directory not found in storage: {RootDirectory}[/]");
            return null;
        }

        Matcher matcher = new(StringComparison.OrdinalIgnoreCase);
        matcher.AddIncludePatterns(_options.IncludeFilters);
        matcher.AddExcludePatterns(_options.ExcludeFilters);

        // the paths use '/' as the separator
        IEnumerable<string> enumeratedFiles = cascStorage.EnumerateFiles(RootDirectory)
            .Where(filePath =>
            {
                // listing every file of the storage takes a few seconds, so a cancel is checked for along the way
                cancellationToken.ThrowIfCancellationRequested();

                return matcher.Match(filePath).HasMatches;
            });

        Dictionary<string, string> outputPathByOriginalFilePath;

        if (_options.Flatten)
        {
            Dictionary<string, string>? outputPaths = GetFlattenedOutputPaths(enumeratedFiles);
            if (outputPaths is null)
                return null;

            outputPathByOriginalFilePath = outputPaths;
        }
        else
        {
            outputPathByOriginalFilePath = GetOutputPaths(enumeratedFiles);
        }

        return outputPathByOriginalFilePath;
    }

    private long GetTotalFileSize(CASCStorage cascStorage, IEnumerable<string> filePaths, CancellationToken cancellationToken)
    {
        long totalSize = 0;

        foreach (string filePath in filePaths)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (cascStorage.TryGetFileSize(filePath, out long size))
                totalSize += size;
            else
                _logger.LogDebug("Could not get the file size of {FilePath}", filePath);
        }

        return totalSize;
    }

    // originalFilePath: the path of the file in the CASC storage
    // extractFilePath: the path of the file to be created in the output directory
    // returns the number of bytes written, or null if the file was skipped
    private async Task<long?> CreateFile(CASCStorage cascStorage, string fullOutputDirectory, string originalFilePath, string extractFilePath, CancellationToken cancellationToken = default)
    {
        // full, so a ".." in the path is resolved before the check
        string outputFilePath = Path.GetFullPath(Path.Combine(fullOutputDirectory, extractFilePath));

        // guard check
        if (!IsPathInDirectory(fullOutputDirectory, outputFilePath))
        {
            _logger.LogWarning("Skipping file with path outside output directory: {FilePath}", originalFilePath);
            return null;
        }

        string? directoryPath = Path.GetDirectoryName(outputFilePath);
        if (!string.IsNullOrWhiteSpace(directoryPath))
            Directory.CreateDirectory(directoryPath);

        _logger.LogTrace("Extracting file: {OriginalFilePath} to {OutputFilePath}", originalFilePath, outputFilePath);

        // read first, so a file that can't be read leaves no empty file behind. For an online storage it is downloaded without blocking a thread
        await using Stream heroesFile = await OpenFile(cascStorage, originalFilePath, cancellationToken);

        // created outside the try, so a file that could not be created (e.g. one in use) is not deleted
        FileStream fileStream = File.Create(outputFilePath);

        try
        {
            await using (fileStream)
            {
                await heroesFile.CopyToAsync(fileStream, cancellationToken);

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

    private void DisplayInfoFileError(Exception exception, string infoFilePath)
    {
        _logger.LogError(exception, "Could not create the info file {InfoFilePath}", infoFilePath);
        _console.MarkupLineInterpolated($"[red]Error: Could not create the {HeroesLoader.ModsHdpInfoFileName} file: {exception.Message}[/]");
    }

    // updated from the extraction threads
    private sealed class ExtractionCounts
    {
        private readonly ConcurrentQueue<(string FilePath, string Reason)> _failures = new();

        private int _extracted;
        private int _skipped;
        private int _notInstalled;
        private long _extractedSize;

        public int Extracted => Volatile.Read(ref _extracted);

        public int Skipped => Volatile.Read(ref _skipped);

        public int NotInstalled => Volatile.Read(ref _notInstalled);

        public int Failed => _failures.Count;

        public long ExtractedSize => Interlocked.Read(ref _extractedSize);

        public IEnumerable<(string FilePath, string Reason)> Failures => _failures;

        public void AddExtracted(long bytesWritten)
        {
            Interlocked.Increment(ref _extracted);
            Interlocked.Add(ref _extractedSize, bytesWritten);
        }

        public void AddSkipped() => Interlocked.Increment(ref _skipped);

        public void AddNotInstalled() => Interlocked.Increment(ref _notInstalled);

        public void AddFailed(string filePath, string reason) => _failures.Enqueue((filePath, reason));
    }
}
