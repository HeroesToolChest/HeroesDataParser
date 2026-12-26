namespace HeroesDataParser.Infrastructure.Commands.CDNCacheCommands.Tests;

[TestClass]
[DoNotParallelize] // the environment variable is shared by all the tests
public sealed class CDNCacheInfoServiceTests : IDisposable
{
    private const string DataDirectoryVariable = "HEROESDATAPARSER_DATA_DIR";

    private readonly string? _originalDataDirectory = Environment.GetEnvironmentVariable(DataDirectoryVariable);
    private readonly TestConsole _console = new();
    private readonly string _dataDirectory = Directory.CreateTempSubdirectory("hdp-cdn-cache-info-tests").FullName;
    private readonly string _cacheDirectory;
    private readonly CDNCacheInfoService _cdnCacheInfoService;

    public CDNCacheInfoServiceTests()
    {
        _console.Profile.Width = 1000;
        _cacheDirectory = Path.Join(_dataDirectory, "cdn-cache");
        _cdnCacheInfoService = new CDNCacheInfoService(Substitute.For<ILogger<CDNCacheInfoService>>(), _console);

        Environment.SetEnvironmentVariable(DataDirectoryVariable, _dataDirectory);
    }

    public void Dispose()
    {
        Environment.SetEnvironmentVariable(DataDirectoryVariable, _originalDataDirectory);
        _console.Dispose();
        Directory.Delete(_dataDirectory, true);
    }

    [TestMethod]
    public void DisplayInfo_DirectoryHasFiles_DisplaysOnlyCacheTotals()
    {
        // arrange
        string cacheFilePath = Path.Join(_cacheDirectory, "data", "00", "b");
        CreateFile(Path.Join(_dataDirectory, "logs", "log.txt"), 10);
        CreateFile(Path.Join(_cacheDirectory, "config", "a"), 1024);
        CreateFile(cacheFilePath, 512);

        // act
        bool result = _cdnCacheInfoService.DisplayInfo();

        // assert
        result.Should().BeTrue();
        File.Exists(cacheFilePath).Should().BeTrue();
        _console.Output.Should().Contain(_cacheDirectory).And.Contain("Files: 2").And.Contain("Size: 1.5 KiB");
    }

    [TestMethod]
    public void DisplayInfo_DirectoryIsEmpty_DisplaysZero()
    {
        // arrange
        Directory.CreateDirectory(_cacheDirectory);

        // act
        bool result = _cdnCacheInfoService.DisplayInfo();

        // assert
        result.Should().BeTrue();
        _console.Output.Should().Contain("Files: 0").And.Contain("Size: 0 bytes");
    }

    [TestMethod]
    public void DisplayInfo_DirectoryDoesNotExist_ReturnsTrueAndDoesNotCreateIt()
    {
        // act
        bool result = _cdnCacheInfoService.DisplayInfo();

        // assert
        result.Should().BeTrue();
        Directory.Exists(_cacheDirectory).Should().BeFalse();
        _console.Output.Should().Contain("does not exist");
    }

    private static void CreateFile(string filePath, int size)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
        File.WriteAllBytes(filePath, new byte[size]);
    }
}
