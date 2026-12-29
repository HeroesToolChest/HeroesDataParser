using System.Text.Json.Nodes;

namespace HeroesDataParser.Scripts.Tests;

[TestClass]
public sealed class HeroesDataCreateFullTests : IDisposable
{
    private const string NewVersion = "2.55.0.30000";

    private readonly ScriptTestFiles _files = new();

    public void Dispose() => _files.Dispose();

    [TestMethod]
    public async Task CreateFull_AllFiles_CreatesVersion()
    {
        // arrange
        _files.AddExtraction(NewVersion);

        // act
        ScriptResult result = await ScriptRunner.RunCreate(ScriptRunner.CreateFull, _files, NewVersion);

        // assert
        result.ExitCode.Should().Be(0, result.Output);
        _files.VersionShouldRebuildExtraction(NewVersion);
        File.Exists(Path.Join(_files.GetVersionDirectory(NewVersion), "data", "maps", "alterac_pass", "boostdata_30000.patch.json")).Should().BeTrue();
        File.Exists(Path.Join(_files.GetVersionDirectory(NewVersion), "gamestrings", "maps", "alterac_pass", "gamestrings_30000_enus.patch.json")).Should().BeTrue();

        JsonNode expected = JsonNode.Parse($$"""
            {
              "hdp": "{{AppVersion.GetAppVersion()}}",
              "json": "full",
              "depends-on": "",
              "root-version": "",
              "extracted": true,
              "files": {
                "[data]": {
                  "boostdata": "boostdata_30000.json",
                  "typedescriptiondata": "typedescriptiondata_30000.json",
                  "[maps]": { "alterac_pass": { "boostdata": "boostdata_30000.patch.json" } }
                },
                "[gamestrings]": {
                  "dede": "gamestrings_30000_dede.json",
                  "enus": "gamestrings_30000_enus.json",
                  "mapdata|dede": "gamestrings_mapdata_30000_dede.json",
                  "mapdata|enus": "gamestrings_mapdata_30000_enus.json",
                  "[maps]": { "alterac_pass": { "enus": "gamestrings_30000_enus.patch.json" } }
                }
              }
            }
            """)!;
        _files.ReadHdpJson(NewVersion).ToJsonString().Should().Be(expected.ToJsonString());
    }

    [TestMethod]
    public async Task CreateFull_NoMaps_CreatesVersion()
    {
        // arrange
        _files.AddExtraction(NewVersion, hasMaps: false);

        // act
        ScriptResult result = await ScriptRunner.RunCreate(ScriptRunner.CreateFull, _files, NewVersion);

        // assert
        result.ExitCode.Should().Be(0, result.Output);
        _files.VersionShouldRebuildExtraction(NewVersion);
    }

    [TestMethod]
    public async Task CreateFull_NoGameStrings_ReturnsErrorWithoutCreatingVersion()
    {
        // arrange
        _files.AddExtraction(NewVersion, hasGameStrings: false);

        // act
        ScriptResult result = await ScriptRunner.RunCreate(ScriptRunner.CreateFull, _files, NewVersion);

        // assert
        result.ExitCode.Should().Be(1, result.Output);
        result.Output.Should().Contain("--localized-text extract");
        Directory.Exists(_files.GetVersionDirectory(NewVersion)).Should().BeFalse();
    }
}
