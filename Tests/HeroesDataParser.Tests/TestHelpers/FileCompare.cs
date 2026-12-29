namespace HeroesDataParser.Tests.TestHelpers;

public static class FileCompare
{
    public static void ShouldBeEqual(string createdFilePath, string testAgainstFilePath)
    {
        File.Exists(createdFilePath).Should().BeTrue();

        // the line endings are left as they are, the created files must always use \n
        string newFileContent = File.ReadAllText(createdFilePath);
        string comparedToText = File.ReadAllText(testAgainstFilePath).ReplaceLineEndings("\n");

        newFileContent.Should().Be(comparedToText);
    }
}
