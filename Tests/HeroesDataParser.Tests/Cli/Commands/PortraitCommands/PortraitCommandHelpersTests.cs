namespace HeroesDataParser.Cli.Commands.PortraitCommands.Tests;

[TestClass]
public class PortraitCommandHelpersTests
{
    private readonly TestConsole _console;

    public PortraitCommandHelpersTests()
    {
        _console = new TestConsole();
        _console.Profile.Width = 1000; // so the text is not wrapped
    }

    [TestMethod]
    public void SetBattleNetCacheDirectory_CacheDirectoryExists_ReturnsTrue()
    {
        // arrange
        string programDataPath = GetProgramDataPath(nameof(SetBattleNetCacheDirectory_CacheDirectoryExists_ReturnsTrue));
        string cacheDirectory = Directory.CreateDirectory(Path.Combine(programDataPath, "Blizzard Entertainment", "Battle.net", "Cache")).FullName;
        PortraitBattleNetCacheOptions options = new();

        // act
        bool isFound = PortraitCommandHelpers.SetBattleNetCacheDirectory(_console, options, programDataPath);

        // assert
        isFound.Should().BeTrue();
        options.BattleNetCacheDirectory.Should().Be(cacheDirectory);
        _console.Output.Should().BeEmpty();
    }

    [TestMethod]
    public void SetBattleNetCacheDirectory_CacheDirectoryDoesNotExist_DisplaysPathAndOption()
    {
        // arrange
        string programDataPath = GetProgramDataPath(nameof(SetBattleNetCacheDirectory_CacheDirectoryDoesNotExist_DisplaysPathAndOption));
        PortraitBattleNetCacheOptions options = new();

        // act
        bool isFound = PortraitCommandHelpers.SetBattleNetCacheDirectory(_console, options, programDataPath);

        // assert
        isFound.Should().BeFalse();
        options.BattleNetCacheDirectory.Should().BeEmpty();
        _console.Output.Should().Contain($"Could not find the Battle.net cache directory at {Path.Combine(programDataPath, "Blizzard Entertainment", "Battle.net", "Cache")}");
        _console.Output.Should().Contain("--battlenet-cache");
    }

    [TestMethod]
    public void SetBattleNetCacheDirectory_NoProgramDataPath_DisplaysOption()
    {
        // arrange
        PortraitBattleNetCacheOptions options = new();

        // act
        bool isFound = PortraitCommandHelpers.SetBattleNetCacheDirectory(_console, options, string.Empty);

        // assert
        isFound.Should().BeFalse();
        _console.Output.Should().Contain("Could not find the common application data folder");
        _console.Output.Should().Contain("--battlenet-cache");
    }

    private static string GetProgramDataPath(string testName)
    {
        return Path.GetFullPath(Path.Combine(TestConstants.TestDirectory, testName, Guid.NewGuid().ToString()));
    }
}
