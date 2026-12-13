namespace HeroesDataParser.Infrastructure;

public class ImageWriterService : IImageWriterService
{
    private readonly ILogger<ImageWriterService> _logger;
    private readonly RootOptions _options;
    private readonly IAnsiConsole _console;
    private readonly IResultSummaryService _resultSummaryService;
    private readonly ResiliencePipeline _pipeline;

    private readonly HashSet<ImageWriterFile> _outputImagePaths = [];

    public ImageWriterService(
        ILogger<ImageWriterService> logger,
        IOptions<RootOptions> options,
        IAnsiConsole console,
        IResultSummaryService resultSummaryService,
        ResiliencePipelineProvider<string> pipelineProvider)
    {
        _logger = logger;
        _options = options.Value;
        _console = console;
        _resultSummaryService = resultSummaryService;
        _pipeline = pipelineProvider.GetPipeline(Constants.ImageWriterPipeline);
    }

    public void Save(HashSet<ImageWriterFile> imagePaths)
    {
        _outputImagePaths.UnionWith(imagePaths);
    }

    public async Task Write(CancellationToken cancellationToken = default)
    {
        if (_outputImagePaths.Count < 1)
        {
            _logger.LogInformation("There are no images to write");
            return;
        }

        if (!_options.Extractors.Any(x => x.Value.IsEnabled && x.Value.Images))
        {
            _logger.LogInformation("No image extractors are enabled, skipping writing images");
            return;
        }

        _console.MarkupLine("Creating image files...");

        IEnumerable<IGrouping<string, ImageWriterFile>> imagePathsBySubDirectoryGroups = _outputImagePaths.GroupBy(x => x.SubDirectoryPath);
        List<ImageDirectory> imageDirectories = [];
        bool isCancelled = false;

        try
        {
            await _console.Progress()
                .Columns(
                [
                    new TaskDescriptionPathsColumn(),
                    new ProgressBarColumn(),
                    new ItemsProgressColumn(),
                ])
                .StartAsync(async ctx =>
                {
                    foreach (IGrouping<string, ImageWriterFile> imagePathsBySubDirectoryGroup in imagePathsBySubDirectoryGroups)
                    {
                        // Create a progress task for each sub-directory
                        List<ImageWriterFile> files = [.. imagePathsBySubDirectoryGroup];
                        ProgressTask progressTask = ctx.AddTask(Path.Join(Constants.ImagesDirectory, imagePathsBySubDirectoryGroup.Key), autoStart: false, maxValue: files.Count);

                        imageDirectories.Add(new ImageDirectory(imagePathsBySubDirectoryGroup.Key, Path.Combine(_options.OutputDirectory, Constants.ImagesDirectory, imagePathsBySubDirectoryGroup.Key), progressTask, files));
                    }

                    await RunImageWriter(imageDirectories, cancellationToken);
                });
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            isCancelled = true;
        }

        // result
        foreach (ImageDirectory imageDirectory in imageDirectories)
        {
            int success = (int)imageDirectory.ProgressTask.Value;
            int total = (int)imageDirectory.ProgressTask.MaxValue;

            _resultSummaryService.AddSummaryImageItem(imageDirectory.SubDirectory, success, total, imageDirectory.FailedCount);
            _resultSummaryService.ImageFilesWritten += success;
            _resultSummaryService.ImageFilesTotal += total;
        }

        _outputImagePaths.Clear();

        if (isCancelled)
        {
            _resultSummaryService.IsCancelled = true;

            _logger.LogWarning("Image writing cancelled");
            _console.MarkupLine("[yellow]Image writing cancelled[/]");
        }
    }

    // whether an image whose writing threw this is tried again. These fail the same way every time, so retrying only holds up the other images.
    // anything else is retried: a locked output file, or a failed download from an online storage, where TACTLib throws a plain Exception once every CDN server has failed
    internal static bool IsRetryableException(Exception exception) =>
        exception is not (OperationCanceledException
            or FileNotFoundException
            or DirectoryNotFoundException
            or PathTooLongException
            or UnauthorizedAccessException
            or ArgumentException
            or NotSupportedException
            or ObjectDisposedException
            or SixLabors.ImageSharp.ImageFormatException);

    private async Task RunImageWriter(List<ImageDirectory> imageDirectories, CancellationToken cancellationToken)
    {
        List<(ImageDirectory ImageDirectory, ImageWriterFile ImageWriterFile)> workItems = [];

        foreach (ImageDirectory imageDirectory in imageDirectories)
        {
            try
            {
                Directory.CreateDirectory(imageDirectory.DirectoryPath);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // none of this directory's images can be written, but the other directories still can
                _logger.LogError(ex, "Error creating image directory {DirectoryPath}", imageDirectory.DirectoryPath);
                continue;
            }

            imageDirectory.ProgressTask.StartTask();

            // the images are written about one directory at a time, so a directory shows as waiting until its first image is started
            imageDirectory.ProgressTask.IsIndeterminate = true;

            foreach (ImageWriterFile imageWriterFile in imageDirectory.Files)
            {
                workItems.Add((imageDirectory, imageWriterFile));
            }
        }

        ParallelOptions parallelOptions = new()
        {
            MaxDegreeOfParallelism = _options.Threads,
            CancellationToken = cancellationToken,
        };

        try
        {
            // one loop over every image, so the thread count is the total number of images written at once, whichever directories they are in
            await Parallel.ForEachAsync(workItems, parallelOptions, async (workItem, loopCancellationToken) =>
            {
                (ImageDirectory imageDirectory, ImageWriterFile imageWriterFile) = workItem;

                if (imageDirectory.BeginFile())
                    imageDirectory.ProgressTask.IsIndeterminate = false;

                try
                {
                    // there is a very small chance an exception could be thrown, so we handle it via the pipeline for a retry
                    await _pipeline.ExecuteAsync(
                        async (_) =>
                        {
                            await imageWriterFile.ProcessImageFile(imageDirectory.DirectoryPath);

                            imageDirectory.ProgressTask.Increment(1);
                        },
                        loopCancellationToken);
                }
                catch (OperationCanceledException) when (loopCancellationToken.IsCancellationRequested)
                {
                    // not a failure of this file; ends the loop
                    throw;
                }
                catch (Exception ex)
                {
                    imageDirectory.FailFile();

                    _logger.LogError(ex, "Error writing image file {FileName} to directory {SubDirectory}", imageWriterFile.FileName, imageDirectory.DirectoryPath);
                }

                if (imageDirectory.CompleteFile())
                    imageDirectory.ProgressTask.StopTask();
            });
        }
        finally
        {
            // a cancelled run leaves directories that were never started; their final display shows the count written (none) rather than a waiting bar
            foreach (ImageDirectory imageDirectory in imageDirectories)
            {
                imageDirectory.ProgressTask.IsIndeterminate = false;
            }
        }
    }

    private sealed class ImageDirectory
    {
        private int _remainingCount;
        private int _isStarted;
        private int _failedCount;

        public ImageDirectory(string subDirectory, string directoryPath, ProgressTask progressTask, List<ImageWriterFile> files)
        {
            SubDirectory = subDirectory;
            DirectoryPath = directoryPath;
            ProgressTask = progressTask;
            Files = files;

            _remainingCount = files.Count;
        }

        public string SubDirectory { get; }

        public string DirectoryPath { get; }

        public ProgressTask ProgressTask { get; }

        public List<ImageWriterFile> Files { get; }

        /// <summary>
        /// Gets the number of the directory's files that were tried and could not be written.
        /// </summary>
        public int FailedCount => Volatile.Read(ref _failedCount);

        /// <summary>
        /// Counts one of the directory's files as failed.
        /// </summary>
        public void FailFile() => Interlocked.Increment(ref _failedCount);

        /// <summary>
        /// Counts one of the directory's files as started.
        /// </summary>
        /// <returns><see langword="true"/> if it was the directory's first file.</returns>
        public bool BeginFile() => Interlocked.Exchange(ref _isStarted, 1) == 0;

        /// <summary>
        /// Counts one of the directory's files as done, whether it was written or not.
        /// </summary>
        /// <returns><see langword="true"/> if it was the directory's last file.</returns>
        public bool CompleteFile() => Interlocked.Decrement(ref _remainingCount) == 0;
    }
}
