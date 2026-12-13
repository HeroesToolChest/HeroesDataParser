using Polly;
using Polly.Registry;
using Spectre.Console;

namespace HeroesDataParser.Infrastructure.Tests;

[TestClass]
public class ImageWriterServiceTests
{
    private readonly ILogger<ImageWriterService> _logger;
    private readonly IOptions<RootOptions> _options;
    private readonly IAnsiConsole _console;
    private readonly IResultSummaryService _resultSummaryService;
    private readonly ResiliencePipelineProvider<string> _pipelineProvider;

    public ImageWriterServiceTests()
    {
        _logger = Substitute.For<ILogger<ImageWriterService>>();
        _options = Substitute.For<IOptions<RootOptions>>();
        _console = new TestConsole();

        _resultSummaryService = Substitute.For<IResultSummaryService>();
        _pipelineProvider = Substitute.For<ResiliencePipelineProvider<string>>();
    }

    [TestMethod]
    public async Task Write_HasImagesToCreate_CreatesImages()
    {
        // arrange
        _pipelineProvider
            .GetPipeline(Constants.ImageWriterPipeline)
            .Returns(ResiliencePipeline.Empty);

        _options.Value.Returns(new RootOptions()
        {
            Extractors = new Dictionary<ExtractDataOptions, ExtractorOptions>()
            {
                {
                    ExtractDataOptions.AnnouncerPack,
                    new ExtractorOptions()
                    {
                        IsEnabled = true,
                        Images = true,
                    }
                },
            },
            OutputDirectory = "ImageWriterServiceTests",
            Threads = 1,
        });

        ImageWriterService imageWriterService = new(_logger, _options, _console, _resultSummaryService, _pipelineProvider);
        imageWriterService.Save(new HashSet<ImageWriterFile>()
        {
            {
                new ImageWriterFile
                {
                    ElementId = "hero",
                    SubDirectoryPath = "heroes",
                    FileName = "heroImage1.png",
                    ProcessImageFile = async (outputPath) =>
                    {
                        File.WriteAllText(Path.Combine(_options.Value.OutputDirectory, "images", "heroes", "heroImage1.png"), "This is a test image file for heroImage1.");
                    },
                }
            },
            {
                new ImageWriterFile
                {
                    ElementId = "map",
                    SubDirectoryPath = "maps",
                    FileName = "mapImage1.png",
                    ProcessImageFile = async (outputPath) =>
                    {
                        File.WriteAllText(Path.Combine(_options.Value.OutputDirectory, "images", "maps", "mapImage1.png"), "This is a test image file for mapImage1.");
                    },
                }
            },
            {
                new ImageWriterFile
                {
                    ElementId = "map",
                    SubDirectoryPath = "maps",
                    FileName = "mapImage2.png",
                    ProcessImageFile = async (outputPath) =>
                    {
                        File.WriteAllText(Path.Combine(_options.Value.OutputDirectory, "images", "maps", "mapImage2.png"), "This is a test image file for mapImage2.");
                    },
                }
            },
            {
                new ImageWriterFile
                {
                    ElementId = "item",
                    SubDirectoryPath = "items",
                    FileName = "myItem.png",
                    ProcessImageFile = async (outputPath) =>
                    {
                        File.WriteAllText(Path.Combine(_options.Value.OutputDirectory, "images", "items", "not_a_dds_file.jpg"), "This is a test image file for myItem.");
                    },
                }
            },
            {
                new ImageWriterFile
                {
                    ElementId = "map",
                    SubDirectoryPath = "maps",
                    FileName = "mapImage3.png",
                    ProcessImageFile = async (outputPath) =>
                    {
                        throw new Exception("Simulated image processing failure.");
                    },
                }
            },
        });

        // act
        await imageWriterService.Write();

        // assert
        File.Exists(Path.Combine(_options.Value.OutputDirectory, "images", "heroes", "heroImage1.png")).Should().BeTrue();
        File.Exists(Path.Combine(_options.Value.OutputDirectory, "images", "maps", "mapImage1.png")).Should().BeTrue();
        File.Exists(Path.Combine(_options.Value.OutputDirectory, "images", "maps", "mapImage2.png")).Should().BeTrue();
        File.Exists(Path.Combine(_options.Value.OutputDirectory, "images", "maps", "mapImage3.png")).Should().BeFalse();
        File.Exists(Path.Combine(_options.Value.OutputDirectory, "images", "items", "not_a_dds_file.jpg")).Should().BeTrue();

        _resultSummaryService.Received(1).AddSummaryImageItem("heroes", 1, 1, 0);
        _resultSummaryService.Received(1).AddSummaryImageItem("maps", 2, 3, 1);
        _resultSummaryService.Received(1).AddSummaryImageItem("items", 1, 1, 0);
        _ = _resultSummaryService.Received(3).ImageFilesWritten;
        _ = _resultSummaryService.Received(3).ImageFilesTotal;

        // a failure is not a cancel
        _resultSummaryService.DidNotReceive().IsCancelled = true;
    }

    [TestMethod]
    public async Task Write_ManyImagesInManyDirectories_WritesNoMoreThanThreadsAtOnce()
    {
        // arrange
        _pipelineProvider
            .GetPipeline(Constants.ImageWriterPipeline)
            .Returns(ResiliencePipeline.Empty);

        _options.Value.Returns(CreateOptions("ImageWriterServiceTests_Threads", threads: 2));

        int current = 0;
        int max = 0;

        HashSet<ImageWriterFile> imageWriterFiles = [];
        for (int directory = 0; directory < 4; directory++)
        {
            for (int file = 0; file < 5; file++)
            {
                imageWriterFiles.Add(new ImageWriterFile
                {
                    ElementId = "element",
                    SubDirectoryPath = $"directory{directory}",
                    FileName = $"image{file}.png",
                    ProcessImageFile = async (outputPath) =>
                    {
                        int now = Interlocked.Increment(ref current);
                        InterlockedMax(ref max, now);

                        await Task.Delay(10);

                        Interlocked.Decrement(ref current);
                    },
                });
            }
        }

        ImageWriterService imageWriterService = new(_logger, _options, _console, _resultSummaryService, _pipelineProvider);
        imageWriterService.Save(imageWriterFiles);

        // act
        await imageWriterService.Write();

        // assert
        max.Should().BeLessThanOrEqualTo(2);
        _resultSummaryService.Received(1).AddSummaryImageItem("directory0", 5, 5);
        _resultSummaryService.Received(1).AddSummaryImageItem("directory3", 5, 5);
    }

    [TestMethod]
    public async Task Write_Cancelled_StopsWritingAndRecordsWrittenImages()
    {
        // arrange
        _pipelineProvider
            .GetPipeline(Constants.ImageWriterPipeline)
            .Returns(ResiliencePipeline.Empty);

        _options.Value.Returns(CreateOptions("ImageWriterServiceTests_Cancelled", threads: 1));

        using CancellationTokenSource cancellationTokenSource = new();

        HashSet<ImageWriterFile> imageWriterFiles = [];
        for (int file = 0; file < 10; file++)
        {
            imageWriterFiles.Add(new ImageWriterFile
            {
                ElementId = "element",
                SubDirectoryPath = "heroes",
                FileName = $"image{file}.png",
                ProcessImageFile = async (outputPath) =>
                {
                    // the first image written asks for the cancellation
                    await cancellationTokenSource.CancelAsync();
                },
            });
        }

        ImageWriterService imageWriterService = new(_logger, _options, _console, _resultSummaryService, _pipelineProvider);
        imageWriterService.Save(imageWriterFiles);

        // act
        Func<Task> act = () => imageWriterService.Write(cancellationTokenSource.Token);

        // assert
        await act.Should().NotThrowAsync();
        _resultSummaryService.Received(1).AddSummaryImageItem("heroes", 1, 10, 0);
        _resultSummaryService.Received(1).IsCancelled = true;
    }

    [TestMethod]
    public void IsRetryableException_TransientFailures_ReturnsTrue()
    {
        // arrange
        List<Exception> exceptions =
        [
            new IOException("The process cannot access the file because it is being used by another process."),
            new HttpRequestException("No such host is known."),

            // TACTLib throws a plain Exception once every CDN server has failed
            new Exception("Failed to download file from any CDN server."),
        ];

        // act / assert
        foreach (Exception exception in exceptions)
        {
            ImageWriterService.IsRetryableException(exception).Should().BeTrue(exception.GetType().Name);
        }
    }

    [TestMethod]
    public void IsRetryableException_PermanentFailures_ReturnsFalse()
    {
        // arrange
        List<Exception> exceptions =
        [
            new FileNotFoundException("Image file not found."),
            new DirectoryNotFoundException(),
            new PathTooLongException(),
            new UnauthorizedAccessException(),
            new ArgumentException("File is not a gif", "file"),
            new NotSupportedException("Unsupported pixel format (Rgb8)"),
            new ObjectDisposedException("stream"),
            new SixLabors.ImageSharp.UnknownImageFormatException("Image cannot be loaded."),
            new OperationCanceledException(),
            new TaskCanceledException(),
        ];

        // act / assert
        foreach (Exception exception in exceptions)
        {
            ImageWriterService.IsRetryableException(exception).Should().BeFalse(exception.GetType().Name);
        }
    }

    private static RootOptions CreateOptions(string outputDirectory, int threads) => new()
    {
        Extractors = new Dictionary<ExtractDataOptions, ExtractorOptions>()
        {
            {
                ExtractDataOptions.AnnouncerPack,
                new ExtractorOptions()
                {
                    IsEnabled = true,
                    Images = true,
                }
            },
        },
        OutputDirectory = outputDirectory,
        Threads = threads,
    };

    private static void InterlockedMax(ref int location, int value)
    {
        int initial;
        do
        {
            initial = location;
            if (value <= initial)
                return;
        }
        while (Interlocked.CompareExchange(ref location, value, initial) != initial);
    }
}
