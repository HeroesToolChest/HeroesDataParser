using Heroes.StormData.CASC;
using HeroesDataParser.Cli.Settings;
using Polly;
using Polly.Registry;
using System.Globalization;

namespace HeroesDataParser.Infrastructure.Commands.CASCExtractCommands.Tests;

[TestClass]
public class CASCExtractServiceTests
{
    private readonly ILogger<CASCExtractService> _logger;
    private readonly IOptions<CASCExtractOptions> _options;
    private readonly TestConsole _console;
    private readonly ICASCStorageService _cascStorageService;
    private readonly ResiliencePipelineProvider<string> _pipelineProvider;

    public CASCExtractServiceTests()
    {
        _logger = Substitute.For<ILogger<CASCExtractService>>();
        _options = Substitute.For<IOptions<CASCExtractOptions>>();
        _console = new TestConsole();
        _cascStorageService = Substitute.For<ICASCStorageService>();
        _pipelineProvider = Substitute.For<ResiliencePipelineProvider<string>>();

        // wide enough that a long path is not wrapped onto the next line
        _console.Profile.Width = 1000;

        _pipelineProvider
            .GetPipeline(Constants.CASCFileExtractorPipeline)
            .Returns(ResiliencePipeline.Empty);
    }

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow(0L, "0 bytes")]
    [DataRow(1L, "1 bytes")]
    [DataRow(1023L, "1,023 bytes")]
    [DataRow(1024L, "1 KB")]
    [DataRow(1536L, "1.5 KB")]
    [DataRow(459625L, "448.85 KB")]
    [DataRow(1048064L, "1023.5 KB")]
    [DataRow(1048570L, "1023.99 KB")] // 1023.994 KB
    [DataRow(1048571L, "1 MB")] // 1023.995 KB, which rounds to 1024
    [DataRow(1048575L, "1 MB")] // 1023.999 KB
    [DataRow(1048576L, "1 MB")]
    [DataRow(1073741823L, "1 GB")] // 1023.999 MB
    [DataRow(1073741824L, "1 GB")]
    [DataRow(1099511627776L, "1 TB")]
    [DataRow(1125899906842623L, "1024 TB")] // TB is the largest unit
    [DataRow(1125899906842624L, "1024 TB")]
    public void FormatFileSize_Bytes_ReturnsSizeInLargestUnit(long bytes, string expected)
    {
        // arrange
        CultureInfo culture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

        try
        {
            // act
            string result = CASCExtractService.FormatFileSize(bytes);

            // assert
            result.Should().Be(expected);
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    }

    [TestMethod]
    [DataRow("mods/Core.StormMod/Base.StormData/GameData.xml")]
    [DataRow("mods\\core.stormmod\\base.stormdata\\gamedata.xml")]
    [DataRow("MODS/core.stormmod\\BASE.STORMDATA/gamedata.XML")]
    public void NormalizePath_Path_ReturnsLowercasePathWithDirectorySeparators(string path)
    {
        // act
        string result = CASCExtractService.NormalizePath(path);

        // assert
        result.Should().Be(Path.Combine("mods", "core.stormmod", "base.stormdata", "gamedata.xml"));
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    public void NormalizePath_EmptyOrWhiteSpace_ReturnsEmpty(string path)
    {
        // act
        string result = CASCExtractService.NormalizePath(path);

        // assert
        result.Should().BeEmpty();
    }

    [TestMethod]
    public void GetOutputPaths_Files_ReturnsEachFileWithNormalizedPath()
    {
        // act
        Dictionary<string, string> result = CASCExtractService.GetOutputPaths(["mods/Core.StormMod/GameData.xml", "mods/heroes.stormmod/base.stormdata/Abathur.xml"]);

        // assert
        result.Should().BeEquivalentTo(new Dictionary<string, string>()
        {
            ["mods/Core.StormMod/GameData.xml"] = Path.Combine("mods", "core.stormmod", "gamedata.xml"),
            ["mods/heroes.stormmod/base.stormdata/Abathur.xml"] = Path.Combine("mods", "heroes.stormmod", "base.stormdata", "abathur.xml"),
        });
    }

    [TestMethod]
    public void GetOutputPaths_PathsThatDifferOnlyByCase_ReturnsOneEntry()
    {
        // act
        Dictionary<string, string> result = CASCExtractService.GetOutputPaths(["mods/a/one.xml", "MODS/A/ONE.XML"]);

        // assert
        result.Should().ContainSingle();
        result["mods/a/one.xml"].Should().Be(Path.Combine("mods", "a", "one.xml"));
    }

    [TestMethod]
    public void GetOutputPaths_NoFiles_ReturnsEmpty()
    {
        // act
        Dictionary<string, string> result = CASCExtractService.GetOutputPaths([]);

        // assert
        result.Should().BeEmpty();
    }

    [TestMethod]
    public void GetAppendedName_FirstDuplicate_ReturnsNameWithSuffixOne()
    {
        // arrange
        Dictionary<string, string> originalFilePathByFileName = new(StringComparer.OrdinalIgnoreCase) { ["gamedata.xml"] = "mods/a/gamedata.xml" };
        Dictionary<string, int> suffixCounterByFileName = new(StringComparer.OrdinalIgnoreCase);

        // act
        string result = CASCExtractService.GetAppendedName("gamedata.xml", originalFilePathByFileName, suffixCounterByFileName);

        // assert
        result.Should().Be("gamedata (1).xml");
        suffixCounterByFileName["gamedata.xml"].Should().Be(1);
    }

    [TestMethod]
    public void GetAppendedName_CalledAgainForSameName_ReturnsNextSuffix()
    {
        // arrange
        Dictionary<string, string> originalFilePathByFileName = new(StringComparer.OrdinalIgnoreCase) { ["gamedata.xml"] = "mods/a/gamedata.xml" };
        Dictionary<string, int> suffixCounterByFileName = new(StringComparer.OrdinalIgnoreCase);

        // act
        string first = CASCExtractService.GetAppendedName("gamedata.xml", originalFilePathByFileName, suffixCounterByFileName);
        string second = CASCExtractService.GetAppendedName("gamedata.xml", originalFilePathByFileName, suffixCounterByFileName);

        // assert
        first.Should().Be("gamedata (1).xml");
        second.Should().Be("gamedata (2).xml");
    }

    [TestMethod]
    public void GetAppendedName_SuffixedNameAlreadyAFileName_SkipsToNextFreeSuffix()
    {
        // arrange
        Dictionary<string, string> originalFilePathByFileName = new(StringComparer.OrdinalIgnoreCase)
        {
            ["gamedata.xml"] = "mods/a/gamedata.xml",
            ["gamedata (1).xml"] = "mods/b/gamedata (1).xml",
            ["GAMEDATA (2).XML"] = "mods/c/GAMEDATA (2).XML",
        };
        Dictionary<string, int> suffixCounterByFileName = new(StringComparer.OrdinalIgnoreCase);

        // act
        string result = CASCExtractService.GetAppendedName("gamedata.xml", originalFilePathByFileName, suffixCounterByFileName);

        // assert
        result.Should().Be("gamedata (3).xml");
        suffixCounterByFileName["gamedata.xml"].Should().Be(3);
    }

    [TestMethod]
    public void GetAppendedName_NoExtension_AppendsSuffixToName()
    {
        // arrange
        Dictionary<string, string> originalFilePathByFileName = new(StringComparer.OrdinalIgnoreCase) { ["readme"] = "mods/a/readme" };

        // act
        string result = CASCExtractService.GetAppendedName("readme", originalFilePathByFileName, new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase));

        // assert
        result.Should().Be("readme (1)");
    }

    [TestMethod]
    [DataRow(CascExtractDuplicateHandling.Error)]
    [DataRow(CascExtractDuplicateHandling.Ignore)]
    [DataRow(CascExtractDuplicateHandling.Overwrite)]
    [DataRow(CascExtractDuplicateHandling.Append)]
    public void GetFlattenedOutputPaths_NoDuplicateNames_ReturnsLowercaseFileNames(CascExtractDuplicateHandling duplicateHandling)
    {
        // arrange
        CASCExtractService service = CreateService(new CASCExtractOptions() { Flatten = true, DuplicateHandling = duplicateHandling });

        // act
        Dictionary<string, string>? result = service.GetFlattenedOutputPaths(["mods/a/GameData.xml", "mods/b/c/Abathur.xml"]);

        // assert
        result.Should().BeEquivalentTo(new Dictionary<string, string>()
        {
            ["mods/a/GameData.xml"] = "gamedata.xml",
            ["mods/b/c/Abathur.xml"] = "abathur.xml",
        });
    }

    [TestMethod]
    public void GetFlattenedOutputPaths_NoFiles_ReturnsEmpty()
    {
        // arrange
        CASCExtractService service = CreateService(new CASCExtractOptions() { Flatten = true });

        // act
        Dictionary<string, string>? result = service.GetFlattenedOutputPaths([]);

        // assert
        result.Should().NotBeNull().And.BeEmpty();
    }

    [TestMethod]
    public void GetFlattenedOutputPaths_DuplicateNameWithError_ReturnsNullAndDisplaysError()
    {
        // arrange
        CASCExtractService service = CreateService(new CASCExtractOptions() { Flatten = true, DuplicateHandling = CascExtractDuplicateHandling.Error });

        // act
        Dictionary<string, string>? result = service.GetFlattenedOutputPaths(["mods/b/gamedata.xml", "mods/a/gamedata.xml"]);

        // assert
        result.Should().BeNull();
        _console.Output.Should().Contain("Error: Duplicate file name 'gamedata.xml': mods/b/gamedata.xml conflicts with mods/a/gamedata.xml");
    }

    [TestMethod]
    public void GetFlattenedOutputPaths_NamesThatDifferOnlyByCaseWithError_ReturnsNull()
    {
        // arrange
        CASCExtractService service = CreateService(new CASCExtractOptions() { Flatten = true, DuplicateHandling = CascExtractDuplicateHandling.Error });

        // act
        Dictionary<string, string>? result = service.GetFlattenedOutputPaths(["mods/a/GameData.xml", "mods/b/gamedata.XML"]);

        // assert
        result.Should().BeNull();
    }

    [TestMethod]
    public void GetFlattenedOutputPaths_DuplicateNamesWithIgnore_KeepsFirstPathInOrder()
    {
        // arrange
        CASCExtractService service = CreateService(new CASCExtractOptions() { Flatten = true, DuplicateHandling = CascExtractDuplicateHandling.Ignore });

        // act
        Dictionary<string, string>? result = service.GetFlattenedOutputPaths(["mods/c/gamedata.xml", "mods/a/gamedata.xml", "mods/b/GameData.xml", "mods/a/other.xml"]);

        // assert
        result.Should().BeEquivalentTo(new Dictionary<string, string>()
        {
            ["mods/a/gamedata.xml"] = "gamedata.xml",
            ["mods/a/other.xml"] = "other.xml",
        });
    }

    [TestMethod]
    public void GetFlattenedOutputPaths_DuplicateNamesWithOverwrite_KeepsLastPathInOrder()
    {
        // arrange
        CASCExtractService service = CreateService(new CASCExtractOptions() { Flatten = true, DuplicateHandling = CascExtractDuplicateHandling.Overwrite });

        // act
        Dictionary<string, string>? result = service.GetFlattenedOutputPaths(["mods/c/gamedata.xml", "mods/a/gamedata.xml", "mods/b/GameData.xml", "mods/a/other.xml"]);

        // assert
        result.Should().BeEquivalentTo(new Dictionary<string, string>()
        {
            ["mods/c/gamedata.xml"] = "gamedata.xml",
            ["mods/a/other.xml"] = "other.xml",
        });
    }

    [TestMethod]
    public void GetFlattenedOutputPaths_DuplicateNamesWithAppend_SuffixesEachDuplicateInPathOrder()
    {
        // arrange
        CASCExtractService service = CreateService(new CASCExtractOptions() { Flatten = true, DuplicateHandling = CascExtractDuplicateHandling.Append });

        // act
        Dictionary<string, string>? result = service.GetFlattenedOutputPaths(["mods/c/gamedata.xml", "mods/a/gamedata.xml", "mods/b/GameData.xml", "mods/a/other.xml"]);

        // assert
        result.Should().BeEquivalentTo(new Dictionary<string, string>()
        {
            ["mods/a/gamedata.xml"] = "gamedata.xml",
            ["mods/a/other.xml"] = "other.xml",
            ["mods/b/GameData.xml"] = "gamedata (1).xml",
            ["mods/c/gamedata.xml"] = "gamedata (2).xml",
        });
    }

    [TestMethod]
    public void GetFlattenedOutputPaths_AppendWhenSuffixedNameIsARealFile_SkipsThatSuffix()
    {
        // arrange
        CASCExtractService service = CreateService(new CASCExtractOptions() { Flatten = true, DuplicateHandling = CascExtractDuplicateHandling.Append });

        // act
        Dictionary<string, string>? result = service.GetFlattenedOutputPaths(["mods/a/gamedata (1).xml", "mods/b/gamedata.xml", "mods/c/gamedata.xml"]);

        // assert
        result.Should().BeEquivalentTo(new Dictionary<string, string>()
        {
            ["mods/a/gamedata (1).xml"] = "gamedata (1).xml",
            ["mods/b/gamedata.xml"] = "gamedata.xml",
            ["mods/c/gamedata.xml"] = "gamedata (2).xml",
        });
    }

    [TestMethod]
    public void GetFlattenedOutputPaths_AppendWhenRealFileHasAnAppendedName_OutputNamesAreUnique()
    {
        // arrange
        CASCExtractService service = CreateService(new CASCExtractOptions() { Flatten = true, DuplicateHandling = CascExtractDuplicateHandling.Append });

        // act
        Dictionary<string, string>? result = service.GetFlattenedOutputPaths(["mods/a/gamedata.xml", "mods/b/gamedata.xml", "mods/c/gamedata (1).xml"]);

        // assert
        result.Should().NotBeNull().And.HaveCount(3);
        result!.Values.Should().OnlyHaveUniqueItems(name => name.ToLowerInvariant());
        result["mods/c/gamedata (1).xml"].Should().Be("gamedata (1) (1).xml");
    }

    [TestMethod]
    public void GetFlattenedOutputPaths_UnknownDuplicateHandling_ThrowsInvalidOperationException()
    {
        // arrange
        CASCExtractService service = CreateService(new CASCExtractOptions() { Flatten = true, DuplicateHandling = (CascExtractDuplicateHandling)99 });

        // act
        Action act = () => service.GetFlattenedOutputPaths(["mods/a/gamedata.xml", "mods/b/gamedata.xml"]);

        // assert
        act.Should().Throw<InvalidOperationException>().WithMessage("Unknown duplicate handling: 99");
    }

    [TestMethod]
    public void DisplayHeroesVersion_Version_DisplaysVersionAndSetsHeroesVersionOptions()
    {
        // arrange
        CASCExtractOptions options = new();
        CASCExtractService service = CreateService(options);

        // act
        service.DisplayHeroesVersion(new HeroesDataVersion(2, 57, 1, 98858, true));

        // assert
        _console.Output.Should().Contain("Version: 2.57.1.98858_ptr");
        options.HeroesVersion.Should().BeEquivalentTo(new { Major = 2, Minor = 57, Revision = 1, Build = 98858, IsPtr = true });
    }

    [TestMethod]
    public void DisplayHeroesVersion_NoVersion_DisplaysUnknownAndLeavesHeroesVersionOptions()
    {
        // arrange
        CASCExtractOptions options = new();
        CASCExtractService service = CreateService(options);

        // act
        service.DisplayHeroesVersion(null);

        // assert
        _console.Output.Should().Contain("Version: UNKNOWN");
        options.HeroesVersion.Should().BeEquivalentTo(new { Major = 0, Minor = 0, Revision = 0, Build = 0, IsPtr = false });
    }

    [TestMethod]
    [DataRow(StorageType.Game, "Storage: 'Heroes of the Storm' directory")]
    [DataRow(StorageType.Online, "Storage: Online")]
    public void DisplayStorageType_StorageType_DisplaysStorage(StorageType storageType, string expected)
    {
        // arrange
        CASCExtractService service = CreateService(new CASCExtractOptions() { StorageLoad = new StorageLoadOptions() { Type = storageType } });

        // act
        service.DisplayStorageType();

        // assert
        _console.Output.Should().Contain(expected);
    }

    [TestMethod]
    public void DisplayFileFilters_AllIncludePattern_DisplaysExtractingAllFiles()
    {
        // arrange
        CASCExtractOptions options = new();
        options.IncludeFilters.Add(CASCExtractSettings.AllIncludePattern);

        CASCExtractService service = CreateService(options);

        // act
        service.DisplayFileFilters();

        // assert
        _console.Output.Should().Contain("Filters: **/* (extracting all files)");
    }

    [TestMethod]
    public void DisplayFileFilters_OtherFilters_DisplaysEachFilter()
    {
        // arrange
        CASCExtractOptions options = new();
        options.IncludeFilters.Add("**/*.xml");
        options.IncludeFilters.Add("**/*.dds");

        CASCExtractService service = CreateService(options);

        // act
        service.DisplayFileFilters();

        // assert
        _console.Output.Should().Contain("Filters: ").And.Contain("**/*.xml").And.Contain("**/*.dds");
        _console.Output.Should().NotContain("extracting all files");
    }

    [TestMethod]
    public void DisplayFileFilters_AllIncludePatternWithAnotherFilter_DoesNotDisplayExtractingAllFiles()
    {
        // arrange
        CASCExtractOptions options = new();
        options.IncludeFilters.Add(CASCExtractSettings.AllIncludePattern);
        options.IncludeFilters.Add("**/*.xml");

        CASCExtractService service = CreateService(options);

        // act
        service.DisplayFileFilters();

        // assert
        _console.Output.Should().NotContain("extracting all files");
    }

    [TestMethod]
    public void DisplayOutputDirectory_RelativeOutputDirectory_DisplaysFullPath()
    {
        // arrange
        CASCExtractService service = CreateService(new CASCExtractOptions() { OutputDirectory = "extract-output" });

        // act
        service.DisplayOutputDirectory();

        // assert
        _console.Output.Should().Contain($"Output Directory: {Path.GetFullPath("extract-output")}");
    }

    [TestMethod]
    [DataRow(1)]
    [DataRow(8)]
    [DataRow(64)]
    public void GetMaxDegreeOfParallelism_ThreadsGiven_ReturnsThreadsForEitherStorage(int threads)
    {
        // arrange
        CASCStorageConfig onlineConfig = HeroesLoader.GetOnlineCASCConfig(false);
        CASCStorageConfig localConfig = HeroesLoader.GetCASCConfig("heroes");

        // act
        int onlineResult = CASCExtractService.GetMaxDegreeOfParallelism(threads, onlineConfig);
        int localResult = CASCExtractService.GetMaxDegreeOfParallelism(threads, localConfig);

        // assert
        onlineResult.Should().Be(threads);
        localResult.Should().Be(threads);
    }

    [TestMethod]
    public void GetMaxDegreeOfParallelism_DefaultForOnline_ReturnsDownloadParallelism()
    {
        // arrange
        CASCStorageConfig defaultConfig = HeroesLoader.GetOnlineCASCConfig(false);
        CASCStorageConfig changedConfig = HeroesLoader.GetOnlineCASCConfig(false);
        changedConfig.PrefetchParallelism = 32;

        // act
        int defaultResult = CASCExtractService.GetMaxDegreeOfParallelism(-1, defaultConfig);
        int changedResult = CASCExtractService.GetMaxDegreeOfParallelism(-1, changedConfig);

        // assert
        defaultResult.Should().Be(CASCStorageConfig.DefaultPrefetchParallelism);
        changedResult.Should().Be(32);
    }

    [TestMethod]
    public void GetMaxDegreeOfParallelism_DefaultForLocal_ReturnsMinusOneForOnePerProcessor()
    {
        // act
        int result = CASCExtractService.GetMaxDegreeOfParallelism(-1, HeroesLoader.GetCASCConfig("heroes"));

        // assert
        result.Should().Be(-1);
    }

    [TestMethod]
    [DataRow(typeof(Exception))] // what TACTLib throws once every CDN server failed to download a file
    [DataRow(typeof(IOException))]
    [DataRow(typeof(EndOfStreamException))]
    [DataRow(typeof(HttpRequestException))]
    [DataRow(typeof(TimeoutException))]
    [DataRow(typeof(InvalidDataException))]
    public void IsRetryableException_TransientOrUnknownException_ReturnsTrue(Type exceptionType)
    {
        // arrange
        Exception exception = (Exception)Activator.CreateInstance(exceptionType)!;

        // act
        bool result = CASCExtractService.IsRetryableException(exception);

        // assert
        result.Should().BeTrue();
    }

    [TestMethod]
    [DataRow(typeof(OperationCanceledException))]
    [DataRow(typeof(TaskCanceledException))]
    [DataRow(typeof(FileNotFoundException))]
    [DataRow(typeof(DirectoryNotFoundException))]
    [DataRow(typeof(PathTooLongException))]
    [DataRow(typeof(UnauthorizedAccessException))]
    [DataRow(typeof(ArgumentException))]
    [DataRow(typeof(ArgumentNullException))]
    [DataRow(typeof(NotSupportedException))]
    public void IsRetryableException_ExceptionThatFailsTheSameWayAgain_ReturnsFalse(Type exceptionType)
    {
        // arrange
        Exception exception = (Exception)Activator.CreateInstance(exceptionType)!;

        // act
        bool result = CASCExtractService.IsRetryableException(exception);

        // assert
        result.Should().BeFalse();
    }

    [TestMethod]
    public void IsRetryableException_ObjectDisposedException_ReturnsFalse()
    {
        // act
        bool result = CASCExtractService.IsRetryableException(new ObjectDisposedException("storage"));

        // assert
        result.Should().BeFalse();
    }

    [TestMethod]
    public async Task RootDirectoryExtract_CancelledWhileGettingVersion_ReturnsFalseAndDisplaysCancelled()
    {
        // arrange
        using CancellationTokenSource cancellationTokenSource = new();
        await cancellationTokenSource.CancelAsync();

        CASCStorageConfig cascConfig = HeroesLoader.GetOnlineCASCConfig(false);
        _cascStorageService.GetCASCConfig(Arg.Any<StorageLoadOptions>()).Returns(cascConfig);
        _cascStorageService.GetVersion(cascConfig, cancellationTokenSource.Token)
            .Returns(Task.FromException<HeroesDataVersion?>(new OperationCanceledException(cancellationTokenSource.Token)));

        CASCExtractService service = CreateService(new CASCExtractOptions());

        // act
        bool result = await service.RootDirectoryExtract(cancellationTokenSource.Token);

        // assert
        result.Should().BeFalse();
        _console.Output.Should().Contain("Extraction cancelled");
        await _cascStorageService.DidNotReceive().Open(Arg.Any<CASCStorageConfig>(), Arg.Any<CancellationToken>());
    }

    [TestMethod]
    public async Task RootDirectoryExtract_CancelledWhileOpeningStorage_PassesTokenAndReturnsFalse()
    {
        // arrange
        using CancellationTokenSource cancellationTokenSource = new();

        CASCStorageConfig cascConfig = HeroesLoader.GetOnlineCASCConfig(false);
        _cascStorageService.GetCASCConfig(Arg.Any<StorageLoadOptions>()).Returns(cascConfig);
        _cascStorageService.GetVersion(cascConfig, cancellationTokenSource.Token).Returns(new HeroesDataVersion(2, 57, 1, 98858, false));
        _cascStorageService.Open(cascConfig, cancellationTokenSource.Token).Returns(_ =>
        {
            cancellationTokenSource.Cancel();
            return Task.FromException<CASCStorage>(new OperationCanceledException(cancellationTokenSource.Token));
        });

        CASCExtractService service = CreateService(new CASCExtractOptions());

        // act
        bool result = await service.RootDirectoryExtract(cancellationTokenSource.Token);

        // assert
        result.Should().BeFalse();
        _console.Output.Should().Contain("Version: 2.57.1.98858").And.Contain("Extraction cancelled");
        await _cascStorageService.Received(1).GetVersion(cascConfig, cancellationTokenSource.Token);
        await _cascStorageService.Received(1).Open(cascConfig, cancellationTokenSource.Token);
    }

    [TestMethod]
    public async Task RootDirectoryExtract_OperationCanceledExceptionWithoutCancellation_IsNotTreatedAsCancelled()
    {
        // arrange
        CASCStorageConfig cascConfig = HeroesLoader.GetOnlineCASCConfig(false);
        _cascStorageService.GetCASCConfig(Arg.Any<StorageLoadOptions>()).Returns(cascConfig);
        _cascStorageService.GetVersion(cascConfig, Arg.Any<CancellationToken>()).Returns(Task.FromException<HeroesDataVersion?>(new TaskCanceledException("timed out")));

        CASCExtractService service = CreateService(new CASCExtractOptions());

        // act
        Func<Task> act = () => service.RootDirectoryExtract(TestContext.CancellationToken);

        // assert
        await act.Should().ThrowAsync<TaskCanceledException>().WithMessage("timed out");
        _console.Output.Should().NotContain("Extraction cancelled");
    }

    private CASCExtractService CreateService(CASCExtractOptions options)
    {
        _options.Value.Returns(options);

        return new CASCExtractService(_logger, _options, _console, _cascStorageService, _pipelineProvider);
    }
}
