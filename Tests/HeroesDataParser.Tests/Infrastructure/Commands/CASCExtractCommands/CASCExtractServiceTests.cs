using Polly;
using Polly.Registry;

namespace HeroesDataParser.Infrastructure.Commands.CASCExtractCommands.Tests;

[TestClass]
public class CASCExtractServiceTests
{
    private readonly ILogger<CASCExtractService> _logger;
    private readonly IOptions<CASCExtractOptions> _options;
    private readonly TestConsole _console;
    private readonly ICASCStorageService _cascStorageService;
    private readonly ResiliencePipelineProvider<string> _pipelineProvider;
    private readonly ConnectionMonitor _connectionMonitor = new();
    private readonly List<string> _tempDirectories = [];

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

    [TestCleanup]
    public void Cleanup()
    {
        foreach (string directory in _tempDirectories)
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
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
    [DataRow(ExtractDuplicateHandling.Error)]
    [DataRow(ExtractDuplicateHandling.Ignore)]
    [DataRow(ExtractDuplicateHandling.Overwrite)]
    [DataRow(ExtractDuplicateHandling.Append)]
    public void GetFlattenedOutputPaths_NoDuplicateNames_ReturnsLowercaseFileNames(ExtractDuplicateHandling duplicateHandling)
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
        CASCExtractService service = CreateService(new CASCExtractOptions() { Flatten = true, DuplicateHandling = ExtractDuplicateHandling.Error });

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
        CASCExtractService service = CreateService(new CASCExtractOptions() { Flatten = true, DuplicateHandling = ExtractDuplicateHandling.Error });

        // act
        Dictionary<string, string>? result = service.GetFlattenedOutputPaths(["mods/a/GameData.xml", "mods/b/gamedata.XML"]);

        // assert
        result.Should().BeNull();
    }

    [TestMethod]
    public void GetFlattenedOutputPaths_DuplicateNamesWithIgnore_KeepsFirstPathInOrder()
    {
        // arrange
        CASCExtractService service = CreateService(new CASCExtractOptions() { Flatten = true, DuplicateHandling = ExtractDuplicateHandling.Ignore });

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
        CASCExtractService service = CreateService(new CASCExtractOptions() { Flatten = true, DuplicateHandling = ExtractDuplicateHandling.Overwrite });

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
        CASCExtractService service = CreateService(new CASCExtractOptions() { Flatten = true, DuplicateHandling = ExtractDuplicateHandling.Append });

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
        CASCExtractService service = CreateService(new CASCExtractOptions() { Flatten = true, DuplicateHandling = ExtractDuplicateHandling.Append });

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
        CASCExtractService service = CreateService(new CASCExtractOptions() { Flatten = true, DuplicateHandling = ExtractDuplicateHandling.Append });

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
        CASCExtractService service = CreateService(new CASCExtractOptions() { Flatten = true, DuplicateHandling = (ExtractDuplicateHandling)99 });

        // act
        Action act = () => service.GetFlattenedOutputPaths(["mods/a/gamedata.xml", "mods/b/gamedata.xml"]);

        // assert
        act.Should().Throw<InvalidOperationException>().WithMessage("Unknown duplicate handling: 99");
    }

    [TestMethod]
    public void DisplayHeroesVersion_Version_DisplaysVersion()
    {
        // arrange
        CASCExtractService service = CreateService(new CASCExtractOptions());

        // act
        service.DisplayHeroesVersion(new HeroesDataVersion(2, 57, 1, 98858, true));

        // assert
        _console.Output.Should().Contain("Version: 2.57.1.98858_ptr");
    }

    [TestMethod]
    public void DisplayHeroesVersion_NoVersion_DisplaysUnknown()
    {
        // arrange
        CASCExtractService service = CreateService(new CASCExtractOptions());

        // act
        service.DisplayHeroesVersion(null);

        // assert
        _console.Output.Should().Contain("Version: UNKNOWN");
    }

    [TestMethod]
    [DataRow(StorageType.Game, false, "Storage: 'Heroes of the Storm' directory\n")]
    [DataRow(StorageType.Game, true, "Storage: 'Heroes of the Storm' directory (missing files are downloaded)\n")]
    [DataRow(StorageType.Online, false, "Storage: Online\n")]
    public void DisplayStorageType_StorageType_DisplaysStorage(StorageType storageType, bool downloadMissing, string expected)
    {
        // arrange
        CASCExtractService service = CreateService(new CASCExtractOptions() { StorageLoad = new StorageLoadOptions() { Type = storageType, DownloadMissing = downloadMissing } });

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
    [DataRow(true, CASCExtractSettings.AllIncludePattern, true)]
    [DataRow(true, "**/*.dds", false)]
    [DataRow(false, CASCExtractSettings.AllIncludePattern, false)]
    public void DisplayDownloadMissingWarning_Filter_DisplaysWarningOnlyWhenAllMissingFilesAreDownloaded(bool downloadMissing, string includeFilter, bool isDisplayed)
    {
        // arrange
        CASCExtractService service = CreateService(new CASCExtractOptions()
        {
            StorageLoad = new StorageLoadOptions() { Type = StorageType.Game, DownloadMissing = downloadMissing },
            IncludeFilters = [includeFilter],
        });

        // act
        service.DisplayDownloadMissingWarning();

        // assert
        if (isDisplayed)
            _console.Output.Should().Contain("Warning: Without an --include-filter").And.Contain("--no-download-missing");
        else
            _console.Output.Should().BeEmpty();
    }

    [TestMethod]
    public async Task RootDirectoryExtract_GameWithoutIncludeFilter_DisplaysDownloadMissingWarningBeforeOpeningStorage()
    {
        // arrange
        using CancellationTokenSource cancellationTokenSource = new();
        string outputBeforeOpening = string.Empty;

        CASCStorageConfig cascConfig = HeroesLoader.GetCASCConfig(TestConstants.TestDirectory);
        _cascStorageService.GetCASCConfig(Arg.Any<StorageLoadOptions>()).Returns(cascConfig);
        _cascStorageService.GetVersion(cascConfig, cancellationTokenSource.Token).Returns(new HeroesDataVersion(2, 57, 1, 98858, false));
        _cascStorageService.Open(cascConfig, cancellationTokenSource.Token).Returns(_ =>
        {
            outputBeforeOpening = _console.Output;

            // the run ends here, before anything is extracted
            cancellationTokenSource.Cancel();
            return Task.FromException<CASCStorage>(new OperationCanceledException(cancellationTokenSource.Token));
        });

        CASCExtractService service = CreateService(new CASCExtractOptions()
        {
            StorageLoad = new StorageLoadOptions() { Type = StorageType.Game, DownloadMissing = true },
            IncludeFilters = [CASCExtractSettings.AllIncludePattern],
        });

        // act
        await service.RootDirectoryExtract(cancellationTokenSource.Token);

        // assert
        outputBeforeOpening.Should().Contain("Warning: Without an --include-filter");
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
    public void GetMaxDegreeOfParallelism_ConcurrencyGiven_ReturnsConcurrencyForEitherStorage(int concurrency)
    {
        // arrange
        CASCStorageConfig onlineConfig = HeroesLoader.GetOnlineCASCConfig(false);
        CASCStorageConfig localConfig = HeroesLoader.GetCASCConfig("heroes");

        // act
        int onlineResult = CASCExtractService.GetMaxDegreeOfParallelism(concurrency, onlineConfig);
        int localResult = CASCExtractService.GetMaxDegreeOfParallelism(concurrency, localConfig);

        // assert
        onlineResult.Should().Be(concurrency);
        localResult.Should().Be(concurrency);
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
    [DataRow("file.xml")]
    [DataRow("mods/core.stormmod/gamedata.xml")]
    [DataRow("..file.xml")] // a name that starts with two dots is not the parent directory
    [DataRow("mods/../file.xml")] // still inside once resolved
    public void IsPathInDirectory_PathInsideDirectory_ReturnsTrue(string relativeFilePath)
    {
        // arrange
        string directory = GetTestOutputDirectory();

        // act
        bool result = CASCExtractService.IsPathInDirectory(directory, Path.GetFullPath(Path.Combine(directory, relativeFilePath)));

        // assert
        result.Should().BeTrue();
    }

    [TestMethod]
    [DataRow(".")] // the directory itself
    [DataRow("..")]
    [DataRow("../file.xml")]
    [DataRow("../out2/file.xml")] // a sibling whose name starts with the directory's name
    [DataRow("mods/../../file.xml")]
    public void IsPathInDirectory_PathOutsideDirectory_ReturnsFalse(string relativeFilePath)
    {
        // arrange
        string directory = GetTestOutputDirectory();

        // act
        bool result = CASCExtractService.IsPathInDirectory(directory, Path.GetFullPath(Path.Combine(directory, relativeFilePath)));

        // assert
        result.Should().BeFalse();
    }

    [TestMethod]
    public void IsPathInDirectory_DirectoryWithTrailingSeparator_ReturnsTrueForFileInside()
    {
        // arrange
        string directory = GetTestOutputDirectory();

        // act
        bool result = CASCExtractService.IsPathInDirectory(directory + Path.DirectorySeparatorChar, Path.Combine(directory, "file.xml"));

        // assert
        result.Should().BeTrue();
    }

    [TestMethod]
    public void IsPathInDirectory_FileOnAnotherDrive_ReturnsFalse()
    {
        if (!OperatingSystem.IsWindows())
            Assert.Inconclusive("Drives are Windows only.");

        // arrange
        string directory = @"C:\out";

        // act
        bool result = CASCExtractService.IsPathInDirectory(directory, @"D:\outile.xml");

        // assert
        result.Should().BeFalse();
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void CreateModsInfoFile_Version_ReturnsVersionWithoutPtrSuffixAndPtrSeparately(bool isPtr)
    {
        // arrange
        DateTimeOffset extractedDate = new(2026, 12, 12, 10, 30, 0, TimeSpan.Zero);

        // act
        ModsInfoFile result = CASCExtractService.CreateModsInfoFile(new HeroesDataVersion(2, 57, 1, 98858, isPtr), extractedDate);

        // assert
        result.Version.Should().Be("2.57.1.98858");
        result.IsPtr.Should().Be(isPtr);
        result.HdpVersion.Should().Be(AppVersion.GetAppVersion());
        result.ExtractedDate.Should().Be(extractedDate);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task TryCreateInfoFile_Version_WritesInfoFileThatReadsBack(bool isPtr)
    {
        // arrange
        string outputDirectory = CreateTempOutputDirectory();
        CASCExtractService service = CreateService(new CASCExtractOptions());

        // act
        bool result = await service.TryCreateInfoFile(outputDirectory, new HeroesDataVersion(2, 57, 1, 98858, isPtr));

        // assert
        result.Should().BeTrue();

        ModsInfoFile? modsInfoFile = HeroesLoader.GetModsInfoFile(Path.Combine(outputDirectory, "mods"));
        modsInfoFile.Should().NotBeNull();
        modsInfoFile.Version.Should().Be("2.57.1.98858");
        modsInfoFile.IsPtr.Should().Be(isPtr);
    }

    [TestMethod]
    public async Task TryCreateInfoFile_Version_WritesInfoFileWithLineFeedsOnly()
    {
        // arrange
        string outputDirectory = CreateTempOutputDirectory();
        CASCExtractService service = CreateService(new CASCExtractOptions());

        // act
        bool result = await service.TryCreateInfoFile(outputDirectory, new HeroesDataVersion(2, 57, 1, 98858, false));

        // assert
        result.Should().BeTrue();

        string infoFileContent = File.ReadAllText(CASCExtractService.GetInfoFilePath(outputDirectory));
        infoFileContent.Should().Contain("\n");
        infoFileContent.Should().NotContain("\r");
    }

    [TestMethod]
    public async Task TryCreateInfoFile_VersionWithExistingFile_ReplacesIt()
    {
        // arrange
        string outputDirectory = CreateTempOutputDirectory();
        CASCExtractService service = CreateService(new CASCExtractOptions());

        await service.TryCreateInfoFile(outputDirectory, new HeroesDataVersion(2, 55, 0, 91000, false));

        // act
        bool result = await service.TryCreateInfoFile(outputDirectory, new HeroesDataVersion(2, 57, 1, 98858, false));

        // assert
        result.Should().BeTrue();
        HeroesLoader.GetModsInfoFile(Path.Combine(outputDirectory, "mods"))!.Version.Should().Be("2.57.1.98858");
    }

    [TestMethod]
    public async Task TryCreateInfoFile_UnknownVersion_CreatesNoFileAndReturnsTrue()
    {
        // arrange
        string outputDirectory = CreateTempOutputDirectory();
        CASCExtractService service = CreateService(new CASCExtractOptions());

        // act
        bool result = await service.TryCreateInfoFile(outputDirectory, null);

        // assert
        result.Should().BeTrue();
        File.Exists(CASCExtractService.GetInfoFilePath(outputDirectory)).Should().BeFalse();
        _console.Output.Should().Contain("The version is unknown, so no hdp.info file was created");
    }

    [TestMethod]
    public void TryDeleteExistingInfoFile_NoFile_ReturnsTrue()
    {
        // arrange
        string outputDirectory = CreateTempOutputDirectory();
        CASCExtractService service = CreateService(new CASCExtractOptions());

        // act
        bool result = service.TryDeleteExistingInfoFile(outputDirectory, 1);

        // assert
        result.Should().BeTrue();
        _console.Output.Should().BeEmpty();
    }

    [TestMethod]
    public async Task TryDeleteExistingInfoFile_FileFromEarlierExtraction_DeletesItAndReturnsTrue()
    {
        // arrange
        string outputDirectory = CreateTempOutputDirectory();
        CASCExtractService service = CreateService(new CASCExtractOptions());

        await service.TryCreateInfoFile(outputDirectory, new HeroesDataVersion(2, 55, 0, 91000, false));

        // act
        bool result = service.TryDeleteExistingInfoFile(outputDirectory, 1);

        // assert
        result.Should().BeTrue();
        File.Exists(CASCExtractService.GetInfoFilePath(outputDirectory)).Should().BeFalse();
    }

    [TestMethod]
    [DataRow(true, 5)] // the files are written directly to the output directory
    [DataRow(false, 0)] // no files matched the filters
    [DataRow(true, 0)]
    public async Task TryDeleteExistingInfoFile_NoFilesWrittenToModsDirectory_KeepsItAndReturnsTrue(bool flatten, int totalFiles)
    {
        // arrange
        string outputDirectory = CreateTempOutputDirectory();
        CASCExtractService service = CreateService(new CASCExtractOptions() { Flatten = flatten });

        await service.TryCreateInfoFile(outputDirectory, new HeroesDataVersion(2, 55, 0, 91000, false));

        // act
        bool result = service.TryDeleteExistingInfoFile(outputDirectory, totalFiles);

        // assert
        result.Should().BeTrue();
        HeroesLoader.GetModsInfoFile(Path.Combine(outputDirectory, "mods"))!.Version.Should().Be("2.55.0.91000");
    }

    [TestMethod]
    public async Task TryDeleteExistingInfoFile_FileThatCannotBeDeleted_KeepsItAndReturnsFalse()
    {
        if (!OperatingSystem.IsWindows())
            Assert.Inconclusive("Only Windows refuses to delete a file that is open.");

        // arrange
        string outputDirectory = CreateTempOutputDirectory();
        string infoFilePath = CASCExtractService.GetInfoFilePath(outputDirectory);
        CASCExtractService service = CreateService(new CASCExtractOptions());

        await service.TryCreateInfoFile(outputDirectory, new HeroesDataVersion(2, 55, 0, 91000, false));

        bool result;

        // act
        using (File.Open(infoFilePath, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            result = service.TryDeleteExistingInfoFile(outputDirectory, 1);
        }

        // assert
        result.Should().BeFalse();
        File.Exists(infoFilePath).Should().BeTrue();
        _console.Output.Should().Contain("Error: Could not delete the existing hdp.info file, so the extraction did not start");
    }

    [TestMethod]
    public void TryDeleteExistingInfoFile_DirectoryWithTheInfoFileName_LeavesItAndReturnsTrue()
    {
        // arrange
        string outputDirectory = CreateTempOutputDirectory();
        string infoFilePath = CASCExtractService.GetInfoFilePath(outputDirectory);
        Directory.CreateDirectory(infoFilePath);
        CASCExtractService service = CreateService(new CASCExtractOptions());

        // act
        bool result = service.TryDeleteExistingInfoFile(outputDirectory, 1);

        // assert
        result.Should().BeTrue();
        Directory.Exists(infoFilePath).Should().BeTrue();
    }

    [TestMethod]
    public async Task TryCreateInfoFile_InfoFilePathIsADirectory_ReturnsFalseAndDisplaysError()
    {
        // arrange
        string outputDirectory = CreateTempOutputDirectory();
        Directory.CreateDirectory(CASCExtractService.GetInfoFilePath(outputDirectory));
        CASCExtractService service = CreateService(new CASCExtractOptions());

        // act
        bool result = await service.TryCreateInfoFile(outputDirectory, new HeroesDataVersion(2, 57, 1, 98858, false));

        // assert
        result.Should().BeFalse();
        _console.Output.Should().Contain("Error: Could not create the hdp.info file:");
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
    [DataRow(true, typeof(Exception), true)] // what TACTLib throws once every CDN server failed to download a file
    [DataRow(true, typeof(IOException), false)]
    [DataRow(true, typeof(FileNotFoundException), false)]
    [DataRow(true, typeof(OperationCanceledException), false)]
    [DataRow(false, typeof(Exception), false)] // nothing was downloaded
    public void IsMissingFileDownloadFailure_LocalStorage_ReturnsWhetherDownloadFailed(bool downloadMissing, Type exceptionType, bool expected)
    {
        // arrange
        CASCStorageConfig cascConfig = HeroesLoader.GetCASCConfig(TestConstants.TestDirectory);
        cascConfig.DownloadMissingLocalFiles = downloadMissing;

        // act
        bool result = CASCExtractService.IsMissingFileDownloadFailure((Exception)Activator.CreateInstance(exceptionType)!, cascConfig);

        // assert
        result.Should().Be(expected);
    }

    [TestMethod]
    [DataRow(false, typeof(FileNotFoundException), true)]
    [DataRow(false, typeof(Exception), false)] // what TACTLib throws for an installed file that can't be read
    [DataRow(false, typeof(IOException), false)]
    [DataRow(false, typeof(DirectoryNotFoundException), false)]
    [DataRow(true, typeof(FileNotFoundException), false)] // could not be downloaded, which is a failure
    public void IsNotInstalled_LocalStorage_ReturnsWhetherFileIsSkipped(bool downloadMissing, Type exceptionType, bool expected)
    {
        // arrange
        CASCStorageConfig cascConfig = HeroesLoader.GetCASCConfig(TestConstants.TestDirectory);
        cascConfig.DownloadMissingLocalFiles = downloadMissing;

        // act
        bool result = CASCExtractService.IsNotInstalled((Exception)Activator.CreateInstance(exceptionType)!, cascConfig);

        // assert
        result.Should().Be(expected);
    }

    [TestMethod]
    public void IsNotInstalled_OnlineStorage_ReturnsFalse()
    {
        // arrange
        CASCStorageConfig cascConfig = HeroesLoader.GetOnlineCASCConfig(false);

        // act
        bool result = CASCExtractService.IsNotInstalled(new FileNotFoundException(), cascConfig);

        // assert
        result.Should().BeFalse();
    }

    [TestMethod]
    public void IsMissingFileDownloadFailure_OnlineStorage_ReturnsFalse()
    {
        // arrange
        CASCStorageConfig cascConfig = HeroesLoader.GetOnlineCASCConfig(false);

        // act
        bool result = CASCExtractService.IsMissingFileDownloadFailure(new Exception(), cascConfig);

        // assert
        result.Should().BeFalse();
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void IsConnectionLost_FailedRequests_IsLostOnlyForOnlineStorage(bool isOnline)
    {
        // arrange
        CASCStorageConfig cascConfig = isOnline ? HeroesLoader.GetOnlineCASCConfig(false) : HeroesLoader.GetCASCConfig(TestConstants.TestDirectory);
        CASCExtractService service = CreateService(new CASCExtractOptions());

        ConnectionSnapshot connectionSnapshot = _connectionMonitor.GetSnapshot();
        _connectionMonitor.AddFailedRequest();

        // act
        bool result = service.IsConnectionLost(cascConfig, connectionSnapshot);

        // assert
        result.Should().Be(isOnline);
    }

    [TestMethod]
    public void DisplayStopped_ConnectionLost_DisplaysError()
    {
        // arrange
        CASCExtractService service = CreateService(new CASCExtractOptions());

        // act
        service.DisplayStopped(12, isCancelled: false);

        // assert
        _console.Output.Should().Contain("Error: The connection to Blizzard's servers was lost, 12 file(s) were not extracted").And.NotContain("cancelled");
    }

    [TestMethod]
    public void DisplayStopped_Cancelled_DisplaysCancelled()
    {
        // arrange
        CASCExtractService service = CreateService(new CASCExtractOptions());

        // act
        service.DisplayStopped(12, isCancelled: true);

        // assert
        _console.Output.Should().Contain("Extraction cancelled, 12 file(s) were not extracted").And.NotContain("connection");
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
    [DataRow(false)]
    [DataRow(true)]
    public async Task RootDirectoryExtract_CancelledWhileOpeningStorage_KeepsInfoFileFromEarlierRun(bool flatten)
    {
        // arrange
        string outputDirectory = CreateTempOutputDirectory();
        CASCExtractService service = CreateService(new CASCExtractOptions() { OutputDirectory = outputDirectory, Flatten = flatten });

        await service.TryCreateInfoFile(outputDirectory, new HeroesDataVersion(2, 55, 0, 91000, false));

        using CancellationTokenSource cancellationTokenSource = new();

        CASCStorageConfig cascConfig = HeroesLoader.GetOnlineCASCConfig(false);
        _cascStorageService.GetCASCConfig(Arg.Any<StorageLoadOptions>()).Returns(cascConfig);
        _cascStorageService.GetVersion(cascConfig, cancellationTokenSource.Token).Returns(new HeroesDataVersion(2, 57, 1, 98858, false));
        _cascStorageService.Open(cascConfig, cancellationTokenSource.Token).Returns(_ =>
        {
            // the run ends here, before anything is extracted
            cancellationTokenSource.Cancel();
            return Task.FromException<CASCStorage>(new OperationCanceledException(cancellationTokenSource.Token));
        });

        // act
        bool result = await service.RootDirectoryExtract(cancellationTokenSource.Token);

        // assert
        result.Should().BeFalse();
        HeroesLoader.GetModsInfoFile(Path.Combine(outputDirectory, "mods"))!.Version.Should().Be("2.55.0.91000");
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

    // a full path that does not need to exist; the checks only compare paths
    private static string GetTestOutputDirectory() => Path.GetFullPath(Path.Combine(Path.GetTempPath(), "hdp-tests", "out"));

    // a new output directory with its mods directory, deleted after the test. Directly in the temp directory, so no shared parent is left behind
    private string CreateTempOutputDirectory()
    {
        string directory = Path.Combine(Path.GetTempPath(), $"hdp-tests-{Guid.NewGuid():N}");
        Directory.CreateDirectory(Path.Combine(directory, "mods"));

        _tempDirectories.Add(directory);

        return directory;
    }

    private CASCExtractService CreateService(CASCExtractOptions options)
    {
        _options.Value.Returns(options);

        return new CASCExtractService(_logger, _options, _console, _cascStorageService, _connectionMonitor, _pipelineProvider);
    }
}
