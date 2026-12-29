using System.Text.Json.Nodes;

namespace HeroesDataParser.Scripts.Tests;

[TestClass]
public sealed class HdpAutoTests : IDisposable
{
    private const string FullVersion = "2.55.0.10000";
    private const string NewVersion = "2.55.0.30000";

    private readonly ScriptTestFiles _files = new();

    public void Dispose() => _files.Dispose();

    [TestMethod]
    [DataRow("full", NewVersion)]
    [DataRow("patch", FullVersion)]
    public async Task HdpAuto_Extracted_UpdatesHeroesDataAndImages(string jsonCreate, string expectedLatestFull)
    {
        // arrange
        _files.AddFullVersion(FullVersion);
        _files.AddExtraction(NewVersion);

        // act
        ScriptResult result = await ScriptRunner.RunHdpAuto(_files, jsonCreate, NewVersion);

        // assert
        result.ExitCode.Should().Be(0, result.Output);
        _files.ReadHdpJson(NewVersion)["json"]!.GetValue<string>().Should().Be(jsonCreate);
        _files.VersionShouldRebuildExtraction(NewVersion);
        File.Exists(Path.Join(_files.HeroesImagesDirectory, "heroportraits", "abathur.png")).Should().BeTrue();

        JsonNode versionJson = _files.ReadVersionJson();
        versionJson["latest"]!.GetValue<string>().Should().Be(NewVersion);
        versionJson["latest-full"]!.GetValue<string>().Should().Be(expectedLatestFull);
        versionJson["versions"]!.AsArray().Select(x => x!.GetValue<string>()).Should().Equal(FullVersion, NewVersion);
    }

    [TestMethod]
    public async Task HdpAuto_ExtractedWithWarnings_UpdatesHeroesData()
    {
        // arrange
        _files.AddFullVersion(FullVersion);
        _files.AddExtraction(NewVersion);

        // act
        ScriptResult result = await ScriptRunner.RunHdpAuto(_files, "full", NewVersion, extractionExitCode: 2);

        // assert
        result.ExitCode.Should().Be(0, result.Output);
        result.Output.Should().Contain("Hdp auto done, with warnings");
        _files.ReadVersionJson()["latest"]!.GetValue<string>().Should().Be(NewVersion);
    }

    [TestMethod]
    public async Task HdpAuto_ExtractionFailed_ReturnsErrorWithoutUpdatingVersionFile()
    {
        // arrange
        _files.AddFullVersion(FullVersion);
        _files.AddExtraction(NewVersion);

        // act
        ScriptResult result = await ScriptRunner.RunHdpAuto(_files, "full", NewVersion, extractionExitCode: 1);

        // assert
        result.ExitCode.Should().Be(1, result.Output);
        _files.ReadVersionJson()["latest"]!.GetValue<string>().Should().Be(FullVersion);
        Directory.EnumerateFileSystemEntries(_files.HeroesImagesDirectory).Should().BeEmpty();
    }

    [TestMethod]
    public async Task HdpAuto_CreateFailed_ReturnsErrorWithoutUpdatingVersionFile()
    {
        // arrange
        _files.AddFullVersion(FullVersion);
        _files.AddExtraction(NewVersion, hasGameStrings: false);

        // act
        ScriptResult result = await ScriptRunner.RunHdpAuto(_files, "full", NewVersion);

        // assert
        result.ExitCode.Should().Be(1, result.Output);
        _files.ReadVersionJson()["latest"]!.GetValue<string>().Should().Be(FullVersion);
        Directory.EnumerateFileSystemEntries(_files.HeroesImagesDirectory).Should().BeEmpty();
    }

    [TestMethod]
    public async Task HdpAuto_NoImages_UpdatesHeroesData()
    {
        // arrange
        _files.AddFullVersion(FullVersion);
        _files.AddExtraction(NewVersion, hasImages: false);

        // act
        ScriptResult result = await ScriptRunner.RunHdpAuto(_files, "full", NewVersion);

        // assert
        result.ExitCode.Should().Be(0, result.Output);
        _files.ReadVersionJson()["latest"]!.GetValue<string>().Should().Be(NewVersion);
    }

    [TestMethod]
    [DataRow("full")]
    [DataRow("patch")]
    public async Task HdpAuto_DirectoriesWithSpaces_UpdatesHeroesData(string jsonCreate)
    {
        // arrange
        using ScriptTestFiles files = new("hdp scripts tests");
        files.AddFullVersion(FullVersion);
        files.AddExtraction(NewVersion);

        // act
        ScriptResult result = await ScriptRunner.RunHdpAuto(files, jsonCreate, NewVersion);

        // assert
        result.ExitCode.Should().Be(0, result.Output);
        files.VersionShouldRebuildExtraction(NewVersion);
    }

    [TestMethod]
    public async Task HdpAuto_PatchWithOtherHdpMajorVersion_ReturnsErrorBeforeExtracting()
    {
        // arrange
        _files.AddFullVersion(FullVersion, "1.2.3");
        _files.AddExtraction(NewVersion);

        // act
        ScriptResult result = await ScriptRunner.RunHdpAuto(_files, "patch", NewVersion);

        // assert
        result.ExitCode.Should().Be(1, result.Output);
        result.Output.Should().Contain("1.2.3").And.Contain("'full'");
        Directory.Exists(_files.OutputDirectory).Should().BeFalse();
        Directory.Exists(_files.GetVersionDirectory(NewVersion)).Should().BeFalse();
    }

    [TestMethod]
    public async Task HdpAuto_FullWithOtherHdpMajorVersion_UpdatesHeroesData()
    {
        // arrange
        _files.AddFullVersion(FullVersion, "1.2.3");
        _files.AddExtraction(NewVersion, dataTypes: ["abillinkdata", "boostdata", "typedescriptiondata"]);

        // act
        ScriptResult result = await ScriptRunner.RunHdpAuto(_files, "full", NewVersion);

        // assert
        result.ExitCode.Should().Be(0, result.Output);
        _files.ReadVersionJson()["latest-full"]!.GetValue<string>().Should().Be(NewVersion);
        _files.VersionShouldRebuildExtraction(NewVersion);
    }
}
