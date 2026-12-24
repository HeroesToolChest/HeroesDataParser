namespace HeroesDataParser.Infrastructure.Commands.MpqExtractCommands.Tests;

[TestClass]
public class MpqExtractServiceTests
{
    private const uint StoredFlags = MpqBuilder.Exists | MpqBuilder.SingleUnit;

    private readonly ILogger<MpqExtractService> _logger;
    private readonly IOptions<MpqExtractOptions> _options;
    private readonly TestConsole _console;
    private readonly string _testDirectory;
    private readonly string _outputDirectory;

    public MpqExtractServiceTests()
    {
        _logger = Substitute.For<ILogger<MpqExtractService>>();
        _options = Substitute.For<IOptions<MpqExtractOptions>>();
        _console = new TestConsole();

        // wide enough that a long path is not wrapped onto the next line
        _console.Profile.Width = 1000;

        _testDirectory = Directory.CreateTempSubdirectory("hdp-mpq-extract-tests").FullName;
        _outputDirectory = Path.Combine(_testDirectory, "output");
    }

    public TestContext TestContext { get; set; } = null!;

    [TestCleanup]
    public void Cleanup() => Directory.Delete(_testDirectory, recursive: true);

    [TestMethod]
    public async Task Extract_S2MAFile_ExtractsAllFiles()
    {
        // arrange
        MpqExtractService service = CreateService("TestS2MAFiles/hanamura_temple.s2ma");

        // act
        bool result = await service.Extract(TestContext.CancellationToken);

        // assert
        result.Should().BeTrue();

        // the names keep the case they have in the MPQ
        List<string> files = GetExtractedFiles();
        files.Should().Contain(
        [
            "(listfile)",
            "(attributes)",
            "MapInfo",
            "DocumentInfo",
            "Base.StormData/GameData/TerrainData.xml",
            "enUS.StormData/LocalizedData/GameStrings.txt",
        ]);
        files.Should().NotContain(file => file.StartsWith("unknown_"));

        XDocument.Load(Path.Combine(_outputDirectory, "Base.StormData", "GameData", "TerrainData.xml")).Root!.Name.LocalName.Should().Be("Catalog");
        _console.Output.Should().Contain($"Total files extracted: {files.Count} ");
    }

    [TestMethod]
    public async Task Extract_ExistingFile_IsOverwritten()
    {
        // arrange
        string mpqFilePath = CreateMpq(("a.txt", "new", StoredFlags, true));
        Directory.CreateDirectory(_outputDirectory);
        await File.WriteAllTextAsync(Path.Combine(_outputDirectory, "a.txt"), "old and longer", TestContext.CancellationToken);

        // act
        bool result = await CreateService(mpqFilePath).Extract(TestContext.CancellationToken);

        // assert
        result.Should().BeTrue();
        ReadExtractedFile("a.txt").Should().Be("new");
    }

    [TestMethod]
    public async Task Extract_FileNotInListfile_IsExtractedWithUnknownName()
    {
        // arrange
        string mpqFilePath = CreateMpq(
            ("a.txt", "one", StoredFlags, true),
            ("hidden.txt", "two", StoredFlags, false),
            ("(attributes)", "three", StoredFlags, false));

        // act
        bool result = await CreateService(mpqFilePath).Extract(TestContext.CancellationToken);

        // assert
        result.Should().BeTrue();
        GetExtractedFiles().Should().BeEquivalentTo(["a.txt", "unknown_0001", "(attributes)", "(listfile)"]);
        ReadExtractedFile("unknown_0001").Should().Be("two");
        ReadExtractedFile("(attributes)").Should().Be("three");
    }

    [TestMethod]
    public async Task Extract_DeletedFile_IsLeftOut()
    {
        // arrange
        string mpqFilePath = CreateMpq(
            ("a.txt", "one", StoredFlags, true),
            ("deleted.txt", "two", 0, true));

        // act
        bool result = await CreateService(mpqFilePath).Extract(TestContext.CancellationToken);

        // assert
        result.Should().BeTrue();
        GetExtractedFiles().Should().BeEquivalentTo(["a.txt", "(listfile)"]);
    }

    [TestMethod]
    public async Task Extract_EncryptedFile_FailsAndExtractsTheOthers()
    {
        // arrange
        string mpqFilePath = CreateMpq(
            ("encrypted.txt", "one", StoredFlags | MpqBuilder.Encrypted, true),
            ("a.txt", "two", StoredFlags, true));

        // act
        bool result = await CreateService(mpqFilePath).Extract(TestContext.CancellationToken);

        // assert
        result.Should().BeFalse();
        GetExtractedFiles().Should().BeEquivalentTo(["a.txt", "(listfile)"]);
        _console.Output.Should().Contain("Failed to extract encrypted.txt: The file is encrypted");
        _console.Output.Should().Contain("Failed to extract 1 file(s)");
    }

    [TestMethod]
    [DataRow(@"..\outside.txt")]
    [DataRow("../outside.txt")]
    [DataRow(@"folder\..\..\outside.txt")]
    public async Task Extract_PathOutsideOutputDirectory_FailsAndIsNotCreated(string fileName)
    {
        // arrange
        string mpqFilePath = CreateMpq(
            (fileName, "one", StoredFlags, true),
            ("a.txt", "two", StoredFlags, true));

        // act
        bool result = await CreateService(mpqFilePath).Extract(TestContext.CancellationToken);

        // assert
        result.Should().BeFalse();
        GetExtractedFiles().Should().BeEquivalentTo(["a.txt", "(listfile)"]);
        File.Exists(Path.Combine(_testDirectory, "outside.txt")).Should().BeFalse();
        _console.Output.Should().Contain("outside the output directory");
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("this is not an mpq file, but it is long enough to have the header of one")]
    public async Task Extract_NotAnMpqFile_ReturnsFalse(string content)
    {
        // arrange
        string filePath = Path.Combine(_testDirectory, "test.s2ma");
        await File.WriteAllTextAsync(filePath, content, TestContext.CancellationToken);

        // act
        bool result = await CreateService(filePath).Extract(TestContext.CancellationToken);

        // assert
        result.Should().BeFalse();
        Directory.Exists(_outputDirectory).Should().BeFalse();
        _console.Output.Should().Contain("Could not open the MPQ file");
    }

    [TestMethod]
    public async Task Extract_Cancelled_ReturnsFalse()
    {
        // arrange
        string mpqFilePath = CreateMpq(("a.txt", "one", StoredFlags, true));

        // act
        bool result = await CreateService(mpqFilePath).Extract(new CancellationToken(canceled: true));

        // assert
        result.Should().BeFalse();
        Directory.Exists(_outputDirectory).Should().BeFalse();
        _console.Output.Should().Contain("Extraction cancelled, 2 file(s) were not extracted");
    }

    [TestMethod]
    public async Task Extract_NamesThatDifferOnlyBySeparator_ExtractsBoth()
    {
        // arrange
        string mpqFilePath = CreateMpq(
            (@"folder\a.txt", "one", StoredFlags, true),
            ("folder/a.txt", "two", StoredFlags, true));

        // act
        bool result = await CreateService(mpqFilePath).Extract(TestContext.CancellationToken);

        // assert
        result.Should().BeTrue();
        ReadExtractedFile("folder/a.txt").Should().Be("one");
        ReadExtractedFile("unknown_0001").Should().Be("two");
    }

    [TestMethod]
    public async Task Extract_IncludeAndExcludeFilters_ExtractsMatchingFiles()
    {
        // arrange
        MpqExtractService service = CreateService(CreateLocaleMpq(), includeFilters: ["**/*.TXT", "mapinfo"], excludeFilters: ["kokr.stormdata/**"]);

        // act
        bool result = await service.Extract(TestContext.CancellationToken);

        // assert
        result.Should().BeTrue();
        GetExtractedFiles().Should().BeEquivalentTo(["deDE.StormData/GameStrings.txt", "enUS.StormData/GameStrings.txt", "MapInfo"]);
        _console.Output.Should().Contain("Filters: **/*.TXT, mapinfo");
        _console.Output.Should().Contain("Exclude Filters: kokr.stormdata/**");
    }

    [TestMethod]
    public async Task Extract_ExcludeFilterOnly_ExtractsTheOthers()
    {
        // arrange
        MpqExtractService service = CreateService(CreateLocaleMpq(), excludeFilters: ["**/*.txt"]);

        // act
        bool result = await service.Extract(TestContext.CancellationToken);

        // assert
        result.Should().BeTrue();
        GetExtractedFiles().Should().BeEquivalentTo(["MapInfo", "(listfile)"]);
    }

    [TestMethod]
    public async Task Extract_NoFilesMatchFilters_ReturnsTrue()
    {
        // arrange
        MpqExtractService service = CreateService(CreateLocaleMpq(), includeFilters: ["**/*.xml"]);

        // act
        bool result = await service.Extract(TestContext.CancellationToken);

        // assert
        result.Should().BeTrue();
        Directory.Exists(_outputDirectory).Should().BeFalse();
        _console.Output.Should().Contain("No files matched the filters");
    }

    [TestMethod]
    public async Task Extract_FlattenWithError_ReturnsFalseAndExtractsNothing()
    {
        // arrange
        MpqExtractService service = CreateService(CreateLocaleMpq(), flatten: true);

        // act
        bool result = await service.Extract(TestContext.CancellationToken);

        // assert
        result.Should().BeFalse();
        Directory.Exists(_outputDirectory).Should().BeFalse();
        _console.Output.Should().Contain("Error: Duplicate file name 'GameStrings.txt': enUS.StormData/GameStrings.txt conflicts with deDE.StormData/GameStrings.txt");
    }

    [TestMethod]
    public async Task Extract_FlattenWithErrorAndDuplicatesFilteredOut_ExtractsFiles()
    {
        // arrange
        MpqExtractService service = CreateService(CreateLocaleMpq(), includeFilters: ["enus.stormdata/**", "mapinfo"], flatten: true);

        // act
        bool result = await service.Extract(TestContext.CancellationToken);

        // assert
        result.Should().BeTrue();
        GetExtractedFiles().Should().BeEquivalentTo(["GameStrings.txt", "MapInfo"]);
        ReadExtractedFile("GameStrings.txt").Should().Be("english");
    }

    [TestMethod]
    [DataRow(ExtractDuplicateHandling.Ignore, "german")]
    [DataRow(ExtractDuplicateHandling.Overwrite, "korean")]
    public async Task Extract_FlattenWithIgnoreOrOverwrite_KeepsOneDuplicate(ExtractDuplicateHandling duplicateHandling, string expected)
    {
        // arrange
        MpqExtractService service = CreateService(CreateLocaleMpq(), flatten: true, duplicateHandling: duplicateHandling);

        // act
        bool result = await service.Extract(TestContext.CancellationToken);

        // assert
        result.Should().BeTrue();
        GetExtractedFiles().Should().BeEquivalentTo(["GameStrings.txt", "MapInfo", "(listfile)"]);
        ReadExtractedFile("GameStrings.txt").Should().Be(expected);
    }

    [TestMethod]
    public async Task Extract_FlattenWithAppend_ExtractsEveryDuplicate()
    {
        // arrange
        MpqExtractService service = CreateService(CreateLocaleMpq(), flatten: true, duplicateHandling: ExtractDuplicateHandling.Append);

        // act
        bool result = await service.Extract(TestContext.CancellationToken);

        // assert
        result.Should().BeTrue();
        GetExtractedFiles().Should().BeEquivalentTo(["GameStrings.txt", "GameStrings (1).txt", "GameStrings (2).txt", "MapInfo", "(listfile)"]);
        ReadExtractedFile("GameStrings.txt").Should().Be("german");
        ReadExtractedFile("GameStrings (1).txt").Should().Be("english");
        ReadExtractedFile("GameStrings (2).txt").Should().Be("korean");
    }

    private MpqExtractService CreateService(string filePath, string[]? includeFilters = null, string[]? excludeFilters = null, bool flatten = false, ExtractDuplicateHandling duplicateHandling = ExtractDuplicateHandling.Error)
    {
        _options.Value.Returns(new MpqExtractOptions()
        {
            FilePath = filePath,
            IncludeFilters = [.. includeFilters ?? ["**/*"]],
            ExcludeFilters = [.. excludeFilters ?? []],
            Flatten = flatten,
            DuplicateHandling = duplicateHandling,
            OutputDirectory = _outputDirectory,
        });

        return new MpqExtractService(_logger, _options, _console);
    }

    private string CreateMpq(params (string Name, string Content, uint Flags, bool IsListed)[] files)
    {
        string filePath = Path.Combine(_testDirectory, "test.s2ma");
        MpqBuilder.Create(filePath, files);

        return filePath;
    }

    private string CreateLocaleMpq() => CreateMpq(
        (@"koKR.StormData\GameStrings.txt", "korean", StoredFlags, true),
        (@"enUS.StormData\GameStrings.txt", "english", StoredFlags, true),
        (@"deDE.StormData\GameStrings.txt", "german", StoredFlags, true),
        ("MapInfo", "map", StoredFlags, true));

    private string ReadExtractedFile(string fileName) => File.ReadAllText(Path.Combine(_outputDirectory, fileName));

    private List<string> GetExtractedFiles() =>
        [.. Directory.EnumerateFiles(_outputDirectory, "*", SearchOption.AllDirectories).Select(file => Path.GetRelativePath(_outputDirectory, file).Replace('\\', '/'))];
}
