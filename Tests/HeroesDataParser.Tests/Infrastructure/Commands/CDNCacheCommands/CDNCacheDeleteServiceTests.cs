namespace HeroesDataParser.Infrastructure.Commands.CDNCacheCommands.Tests;

[TestClass]
[DoNotParallelize] // the environment variable is shared by all the tests
public sealed class CDNCacheDeleteServiceTests : IDisposable
{
    private const string DataDirectoryVariable = "HEROESDATAPARSER_DATA_DIR";

    private readonly string? _originalDataDirectory = Environment.GetEnvironmentVariable(DataDirectoryVariable);
    private readonly TestConsole _console = new();
    private readonly string _dataDirectory = Directory.CreateTempSubdirectory("hdp-cdn-cache-delete-tests").FullName;
    private readonly string _cacheDirectory;
    private readonly CDNCacheDeleteOptions _options = new() { SkipConfirmation = true };
    private readonly CDNCacheDeleteService _cdnCacheDeleteService;

    public CDNCacheDeleteServiceTests()
    {
        _console.Profile.Width = 1000;
        _cacheDirectory = Path.Join(_dataDirectory, "cdn-cache");
        _cdnCacheDeleteService = new CDNCacheDeleteService(Substitute.For<ILogger<CDNCacheDeleteService>>(), Microsoft.Extensions.Options.Options.Create(_options), _console);

        Environment.SetEnvironmentVariable(DataDirectoryVariable, _dataDirectory);
    }

    public TestContext TestContext { get; set; } = null!;

    public void Dispose()
    {
        Environment.SetEnvironmentVariable(DataDirectoryVariable, _originalDataDirectory);
        _console.Dispose();
        Directory.Delete(_dataDirectory, true);
    }

    [TestMethod]
    public async Task Delete_DirectoryHasFiles_DeletesOnlyCacheDirectory()
    {
        // arrange
        string logFilePath = Path.Join(_dataDirectory, "logs", "log.txt");
        CreateFile(logFilePath, 10);
        CreateFile(Path.Join(_cacheDirectory, "config", "a"), 1024);
        CreateFile(Path.Join(_cacheDirectory, "data", "00", "b"), 512);

        // act
        bool result = await _cdnCacheDeleteService.Delete(TestContext.CancellationToken);

        // assert
        result.Should().BeTrue();
        Directory.Exists(_cacheDirectory).Should().BeFalse();
        File.Exists(logFilePath).Should().BeTrue();
        _console.Output.Should().Contain(_cacheDirectory).And.Contain("Deleted 2 file(s) (1.5 KiB)");
    }

    [TestMethod]
    public async Task Delete_DirectoryDoesNotExist_ReturnsTrueAndDoesNotCreateIt()
    {
        // act
        bool result = await _cdnCacheDeleteService.Delete(TestContext.CancellationToken);

        // assert
        result.Should().BeTrue();
        Directory.Exists(_cacheDirectory).Should().BeFalse();
        _console.Output.Should().Contain("does not exist");
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)] // a file in use can be deleted on the other operating systems
    public async Task Delete_FileIsInUse_PrintsErrorAndReturnsFalse()
    {
        // arrange
        string filePath = Path.Join(_cacheDirectory, "data", "[a]");
        CreateFile(filePath, 10);

        using FileStream fileStream = new(filePath, FileMode.Open, FileAccess.Read, FileShare.Read);

        // act
        bool result = await _cdnCacheDeleteService.Delete(TestContext.CancellationToken);

        // assert
        result.Should().BeFalse();
        File.Exists(filePath).Should().BeTrue();
        _console.Output.Should().Contain("Could not delete all of the directory").And.NotContain("Deleted");
    }

    [TestMethod]
    [DataRow("y", true)]
    [DataRow("n", false)]
    [DataRow("", false)] // the default answer
    public async Task Delete_AsksForConfirmation_DeletesOnlyIfConfirmed(string answer, bool isDeleted)
    {
        // arrange
        CreateFile(Path.Join(_cacheDirectory, "a"), 1536);
        _options.SkipConfirmation = false;
        _console.Profile.Capabilities.Interactive = true;
        _console.Input.PushTextWithEnter(answer);

        // act
        bool result = await _cdnCacheDeleteService.Delete(TestContext.CancellationToken);

        // assert
        result.Should().Be(isDeleted);
        Directory.Exists(_cacheDirectory).Should().Be(!isDeleted);
        _console.Output.Should().Contain("Delete the directory with 1 file(s) (1.5 KiB)?").And.Contain(isDeleted ? "Deleted 1 file(s)" : "nothing was deleted");
    }

    [TestMethod]
    public async Task Delete_ConfirmationIsCancelled_DeletesNothing()
    {
        // arrange
        CreateFile(Path.Join(_cacheDirectory, "a"), 10);
        _options.SkipConfirmation = false;
        _console.Profile.Capabilities.Interactive = true;

        // act
        bool result = await _cdnCacheDeleteService.Delete(new CancellationToken(true));

        // assert
        result.Should().BeFalse();
        Directory.Exists(_cacheDirectory).Should().BeTrue();
        _console.Output.Should().Contain("nothing was deleted");
    }

    // e.g. when it is run from a script
    [TestMethod]
    public async Task Delete_NotInteractiveWithoutSkipConfirmation_DeletesNothing()
    {
        // arrange
        CreateFile(Path.Join(_cacheDirectory, "a"), 10);
        _options.SkipConfirmation = false;
        _console.Profile.Capabilities.Interactive = false;

        // act
        bool result = await _cdnCacheDeleteService.Delete(TestContext.CancellationToken);

        // assert
        result.Should().BeFalse();
        Directory.Exists(_cacheDirectory).Should().BeTrue();
        _console.Output.Should().Contain("The --yes option is required");
    }

    [TestMethod]
    public async Task Delete_DirectoryDoesNotExistWithoutSkipConfirmation_DoesNotAsk()
    {
        // arrange
        _options.SkipConfirmation = false;
        _console.Profile.Capabilities.Interactive = false;

        // act
        bool result = await _cdnCacheDeleteService.Delete(TestContext.CancellationToken);

        // assert
        result.Should().BeTrue();
        _console.Output.Should().Contain("does not exist").And.NotContain("--yes");
    }

    private static void CreateFile(string filePath, int size)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
        File.WriteAllBytes(filePath, new byte[size]);
    }
}
