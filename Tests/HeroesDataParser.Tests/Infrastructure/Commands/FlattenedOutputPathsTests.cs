namespace HeroesDataParser.Infrastructure.Commands.Tests;

[TestClass]
public class FlattenedOutputPathsTests
{
    [TestMethod]
    public void GetAppendedName_FirstDuplicate_ReturnsNameWithSuffixOne()
    {
        // arrange
        Dictionary<string, string> originalFilePathByFileName = new(StringComparer.OrdinalIgnoreCase) { ["gamedata.xml"] = "mods/a/gamedata.xml" };
        Dictionary<string, int> suffixCounterByFileName = new(StringComparer.OrdinalIgnoreCase);

        // act
        string result = FlattenedOutputPaths.GetAppendedName("gamedata.xml", originalFilePathByFileName, suffixCounterByFileName);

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
        string first = FlattenedOutputPaths.GetAppendedName("gamedata.xml", originalFilePathByFileName, suffixCounterByFileName);
        string second = FlattenedOutputPaths.GetAppendedName("gamedata.xml", originalFilePathByFileName, suffixCounterByFileName);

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
        string result = FlattenedOutputPaths.GetAppendedName("gamedata.xml", originalFilePathByFileName, suffixCounterByFileName);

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
        string result = FlattenedOutputPaths.GetAppendedName("readme", originalFilePathByFileName, new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase));

        // assert
        result.Should().Be("readme (1)");
    }
}
