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
    private readonly CDNCacheDeleteService _cdnCacheDeleteService;

    public CDNCacheDeleteServiceTests()
    {
        _console.Profile.Width = 1000;
        _cacheDirectory = Path.Join(_dataDirectory, "cdn-cache");
        _cdnCacheDeleteService = new CDNCacheDeleteService(Substitute.For<ILogger<CDNCacheDeleteService>>(), _console);

        Environment.SetEnvironmentVariable(DataDirectoryVariable, _dataDirectory);
    }

    public void Dispose()
    {
        Environment.SetEnvironmentVariable(DataDirectoryVariable, _originalDataDirectory);
        _console.Dispose();
        Directory.Delete(_dataDirectory, true);
    }

    [TestMethod]
    public void Delete_DirectoryHasFiles_DeletesOnlyCacheDirectory()
    {
        // arrange
        string logFilePath = Path.Join(_dataDirectory, "logs", "log.txt");
        CreateFile(logFilePath, 10);
        CreateFile(Path.Join(_cacheDirectory, "config", "a"), 1024);
        CreateFile(Path.Join(_cacheDirectory, "data", "00", "b"), 512);

        // act
        bool result = _cdnCacheDeleteService.Delete();

        // assert
        result.Should().BeTrue();
        Directory.Exists(_cacheDirectory).Should().BeFalse();
        File.Exists(logFilePath).Should().BeTrue();
        _console.Output.Should().Contain(_cacheDirectory).And.Contain("Deleted 2 file(s) (1.5 KiB)");
    }

    [TestMethod]
    public void Delete_DirectoryDoesNotExist_ReturnsTrueAndDoesNotCreateIt()
    {
        // act
        bool result = _cdnCacheDeleteService.Delete();

        // assert
        result.Should().BeTrue();
        Directory.Exists(_cacheDirectory).Should().BeFalse();
        _console.Output.Should().Contain("does not exist");
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)] // a file in use can be deleted on the other operating systems
    public void Delete_FileIsInUse_PrintsErrorAndReturnsFalse()
    {
        // arrange
        string filePath = Path.Join(_cacheDirectory, "data", "[a]");
        CreateFile(filePath, 10);

        using FileStream fileStream = new(filePath, FileMode.Open, FileAccess.Read, FileShare.Read);

        // act
        bool result = _cdnCacheDeleteService.Delete();

        // assert
        result.Should().BeFalse();
        File.Exists(filePath).Should().BeTrue();
        _console.Output.Should().Contain("Could not delete all of the directory").And.NotContain("Deleted");
    }

    private static void CreateFile(string filePath, int size)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
        File.WriteAllBytes(filePath, new byte[size]);
    }
}
