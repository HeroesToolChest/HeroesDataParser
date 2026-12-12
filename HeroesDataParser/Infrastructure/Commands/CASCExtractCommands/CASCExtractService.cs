using Microsoft.Extensions.FileSystemGlobbing;

namespace HeroesDataParser.Infrastructure.Commands.CASCExtractCommands;

public class CASCExtractService : ICASCExtractService
{
    private const string RootDirectory = "mods";

    private readonly ILogger<CASCExtractService> _logger;
    private readonly CASCExtractOptions _options;
    private readonly IAnsiConsole _console;
    private readonly ICASCStorageService _cascStorageService;
    private readonly ResiliencePipeline _pipeline;

    private readonly Stopwatch _stopwatch = new();

    private readonly JsonSerializerOptions _jsonSerializerOptions = new()
    {
        WriteIndented = true,
    };

    public CASCExtractService(
        ILogger<CASCExtractService> logger,
        IOptions<CASCExtractOptions> options,
        IAnsiConsole console,
        ICASCStorageService cascStorageService,
        ResiliencePipelineProvider<string> pipelineProvider)
    {
        _logger = logger;
        _options = options.Value;
        _console = console;
        _cascStorageService = cascStorageService;
        _pipeline = pipelineProvider.GetPipeline(Constants.CASCFileExtractorPipeline);
    }

    public async Task<bool> RootDirectoryExtract()
    {
        _logger.LogInformation("Load storage type {StorageType}", _options.StorageLoad.Type);

        CASCStorageConfig cascConfig = _cascStorageService.GetCASCConfig(_options.StorageLoad);

        DisplayHeroesVersion(await _cascStorageService.GetVersion(cascConfig));
        DisplayStorageType();
        DisplayFileFilters();
        DisplayOutputDirectory();

        _stopwatch.Start();

        using CASCStorage cascStorage = await _cascStorageService.Open(cascConfig);

        _stopwatch.Stop();

        _console.MarkupLineInterpolated($"Load time: {_stopwatch.Elapsed.TotalSeconds:0.####} seconds");

        HeroesLoader heroesLoader = HeroesLoader.LoadWithCASC(cascStorage);

        return await ExtractFiles(cascStorage, heroesLoader);
    }

    internal static string NormalizePath(ReadOnlySpan<char> filePath)
    {
        if (filePath.IsEmpty || filePath.IsWhiteSpace())
            return string.Empty;

        Span<char> buffer = stackalloc char[filePath.Length];
        filePath.CopyTo(buffer);

        NormalizePath(buffer);

        return buffer.ToString();
    }

    internal static string GetAppendedName(string fileName, Dictionary<string, string> originalFilePathByFileName, Dictionary<string, int> suffixCounterByFileName)
    {
        string nameWithoutExtension = Path.GetFileNameWithoutExtension(fileName);
        string extension = Path.GetExtension(fileName);

        for (int i = suffixCounterByFileName.GetValueOrDefault(fileName) + 1; ; i++)
        {
            string newFileName = $"{nameWithoutExtension} ({i}){extension}";

            // check if the new file name already exists as a file name
            if (originalFilePathByFileName.ContainsKey(newFileName))
                continue;

            suffixCounterByFileName[fileName] = i;

            return newFileName;
        }
    }

    // 1024-based
    internal static string FormatFileSize(long bytes)
    {
        string[] units = ["bytes", "KB", "MB", "GB", "TB"];

        double size = bytes;
        int unitIndex = 0;

        // compared after rounding to the 2 decimals shown, so a size that would show as 1024 (e.g. 1023.999 KB) moves up to the next unit (1 MB).
        // the format rounds midpoints away from zero, so this does too
        while (Math.Round(size, 2, MidpointRounding.AwayFromZero) >= 1024 && unitIndex < units.Length - 1)
        {
            size /= 1024;
            unitIndex++;
        }

        return unitIndex == 0 ? $"{bytes:N0} {units[0]}" : $"{size:0.##} {units[unitIndex]}";
    }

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
            _options.HeroesVersion.Major = heroesDataVersion.Major;
            _options.HeroesVersion.Minor = heroesDataVersion.Minor;
            _options.HeroesVersion.Revision = heroesDataVersion.Revision;
            _options.HeroesVersion.Build = heroesDataVersion.Build;
            _options.HeroesVersion.IsPtr = heroesDataVersion.IsPtr;

            _console.MarkupLineInterpolated($"[aqua]Version: [bold]{_options.HeroesVersion.GetAsHeroesDataVersion()}[/][/]");
        }
    }

    internal void DisplayStorageType()
    {
        if (_options.StorageLoad.Type == StorageType.Game)
        {
            _logger.LogInformation("Loading heroes data by game storage");

            _console.MarkupLine("[aqua]Storage: 'Heroes of the Storm' directory[/]");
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

    internal Dictionary<string, string>? GetFlattenedOutputPaths(IEnumerable<string> filteredFiles)
    {
        // for final output paths, key is original file path (casc), value is output path (to extract)
        Dictionary<string, string> outputPathByOriginalFilePath = new(StringComparer.OrdinalIgnoreCase);

        // for finding duplicates
        Dictionary<string, string> originalFilePathByFileName = new(StringComparer.OrdinalIgnoreCase);

        // for generating appended names to avoid duplicates
        Dictionary<string, int> suffixCounterByFileName = new(StringComparer.OrdinalIgnoreCase);

        IOrderedEnumerable<string> orderedFiles = filteredFiles.OrderBy(x => x, StringComparer.OrdinalIgnoreCase);

        foreach (string filePath in orderedFiles)
        {
            string fileName = Path.GetFileName(filePath).ToLowerInvariant();

            if (originalFilePathByFileName.TryGetValue(fileName, out string? existingFilePath))
            {
                // duplicates
                switch (_options.DuplicateHandling)
                {
                    case CascExtractDuplicateHandling.Error:
                        _logger.LogError("Duplicate file name {FileName}: {FilePath} conflicts with {ExistingFilePath}", fileName, filePath, existingFilePath);
                        _console.MarkupLineInterpolated($"[red]Error: Duplicate file name '{fileName}': {filePath} conflicts with {existingFilePath}[/]");
                        return null;
                    case CascExtractDuplicateHandling.Ignore:
                        _logger.LogTrace("Ignoring duplicate file name: {FileName} (original: {ExistingFilePath}, duplicate: {FilePath})", fileName, existingFilePath, filePath);
                        continue; // keeps the first occurrence and ignores the duplicate
                    case CascExtractDuplicateHandling.Overwrite:
                        _logger.LogTrace("Overwriting duplicate file name: {FileName} (original: {ExistingFilePath}, duplicate: {FilePath})", fileName, existingFilePath, filePath);
                        outputPathByOriginalFilePath.Remove(existingFilePath);
                        break; // keeps the last occurrence
                    case CascExtractDuplicateHandling.Append:
                        fileName = GetAppendedName(fileName, originalFilePathByFileName, suffixCounterByFileName);
                        break;
                    default:
                        throw new InvalidOperationException($"Unknown duplicate handling: {_options.DuplicateHandling}");
                }
            }

            originalFilePathByFileName[fileName] = filePath;
            outputPathByOriginalFilePath[filePath] = fileName;
        }

        return outputPathByOriginalFilePath;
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

    private async Task<bool> ExtractFiles(CASCStorage cascStorage, HeroesLoader heroesLoader)
    {
        _stopwatch.Restart();

        // filtered files to extract based on include/exclude filters
        Dictionary<string, string>? outputPathByOriginalFilePath = GetFilePaths(cascStorage);

        if (outputPathByOriginalFilePath is null)
            return false;

        int totalFiles = outputPathByOriginalFilePath.Count;
        long totalExtractedSize = 0;

        ProgressTask progressTask = null!;

        await _console.Progress()
            .Columns(
            [
                new TaskDescriptionColumn(),
                new ProgressBarColumn(),
                new ItemsProgressColumn(),
            ])
            .StartAsync(async ctx =>
            {
                progressTask = ctx.AddTask("Extracting", maxValue: totalFiles);

                ParallelOptions parallelOptions = new()
                {
                    MaxDegreeOfParallelism = _options.Threads,
                };

                await Parallel.ForEachAsync(outputPathByOriginalFilePath, parallelOptions, async (entry, cancellationToken) =>
                {
                    try
                    {
                        await _pipeline.ExecuteAsync(
                            async (_) =>
                            {
                                long bytesWritten = await CreateFile(heroesLoader, entry.Key, entry.Value, cancellationToken);

                                Interlocked.Add(ref totalExtractedSize, bytesWritten);
                                progressTask.Increment(1);
                            },
                            cancellationToken);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Failed to extract file: {FilePath}", entry.Key);
                    }
                });
            });

        _stopwatch.Stop();

        int success = (int)progressTask.Value;

        if (success < totalFiles)
        {
            int failedCount = totalFiles - success;

            _console.MarkupLineInterpolated($"[yellow]Failed to extract {failedCount} file(s)[/]");
            _logger.LogWarning("Failed to extract {FailedCount} file(s)", failedCount);
        }

        if (success > 0 && !_options.Flatten)
            await CreateInfoFile();

        _console.MarkupLineInterpolated($"Total files extracted: {success} ({FormatFileSize(totalExtractedSize)})");
        _console.MarkupLineInterpolated($"Extraction completed in {_stopwatch.Elapsed.TotalSeconds:0.####} seconds");

        _logger.LogInformation("Extraction completed in {ElapsedSeconds} seconds", _stopwatch.Elapsed.TotalSeconds);
        _logger.LogInformation("Total files extracted: {success} ({TotalSize} bytes)", success, totalExtractedSize);

        return true;
    }

    private Dictionary<string, string>? GetFilePaths(CASCStorage cascStorage)
    {
        _console.WriteLine("Gettings files for extraction...");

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
            .Where(filePath => matcher.Match(filePath).HasMatches);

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

        long totalSize = GetTotalFileSize(cascStorage, outputPathByOriginalFilePath.Keys);

        _console.WriteLine($"Total files to extract: {outputPathByOriginalFilePath.Count} ({FormatFileSize(totalSize)})");
        _logger.LogInformation("Total files to extract: {FileCount} ({TotalSize} bytes)", outputPathByOriginalFilePath.Count, totalSize);

        return outputPathByOriginalFilePath;
    }

    private long GetTotalFileSize(CASCStorage cascStorage, IEnumerable<string> filePaths)
    {
        long totalSize = 0;

        foreach (string filePath in filePaths)
        {
            if (cascStorage.TryGetFileSize(filePath, out long size))
                totalSize += size;
            else
                _logger.LogDebug("Could not get the file size of {FilePath}", filePath);
        }

        return totalSize;
    }

    // originalFilePath: the path of the file in the CASC storage
    // extractFilePath: the path of the file to be created in the output directory
    // returns the number of bytes written, 0 if the file was skipped
    private async Task<long> CreateFile(HeroesLoader heroesLoader, string originalFilePath, string extractFilePath, CancellationToken cancellationToken = default)
    {
        string outputFilePath = Path.Combine(_options.OutputDirectory, extractFilePath);

        string fullOutputRoot = Path.GetFullPath(_options.OutputDirectory);
        string fullOutputFile = Path.GetFullPath(outputFilePath);

        // guard check
        if (!fullOutputFile.StartsWith(fullOutputRoot, StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogWarning("Skipping file with path outside output directory: {FilePath}", originalFilePath);
            return 0;
        }

        string? directoryPath = Path.GetDirectoryName(outputFilePath);
        if (!string.IsNullOrWhiteSpace(directoryPath))
            Directory.CreateDirectory(directoryPath);

        _logger.LogTrace("Extracting file: {OriginalFilePath} to {OutputFilePath}", originalFilePath, outputFilePath);

        using Stream heroesFile = heroesLoader.GetFile(originalFilePath);
        using FileStream fileStream = File.Create(outputFilePath);

        await heroesFile.CopyToAsync(fileStream, cancellationToken);

        return fileStream.Length;
    }

    private async Task CreateInfoFile()
    {
        HeroesVersionOptions heroesVersionOptions = _options.HeroesVersion;
        HeroesDataVersion heroesDataVersion = new(heroesVersionOptions.Major, heroesVersionOptions.Minor, heroesVersionOptions.Revision, heroesVersionOptions.Build, isPtr: false);

        ModsInfoFile modsInfoFile = new()
        {
            Version = heroesDataVersion.GetAsVersionString(),
            IsPtr = heroesVersionOptions.IsPtr,
            HdpVersion = AppVersion.GetAppVersion(),
            ExtractedDate = DateTimeOffset.UtcNow,
        };

        await using FileStream fileStream = File.Create(Path.Combine(_options.OutputDirectory, "mods", HeroesLoader.ModsHdpInfoFileName));
        await JsonSerializer.SerializeAsync(fileStream, modsInfoFile, _jsonSerializerOptions);
    }
}
