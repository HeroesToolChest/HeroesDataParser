using System.Text.Json.Nodes;

namespace HeroesDataParser.Scripts.Tests;

[TestClass]
public sealed class HeroesDataCreatePatchTests : IDisposable
{
    private const string FullVersion = "2.55.0.10000";
    private const string PatchVersion = "2.55.0.20000";
    private const string SkippedVersion = "2.55.0.25000";
    private const string NewVersion = "2.55.0.30000";

    private readonly ScriptTestFiles _files = new();

    public void Dispose() => _files.Dispose();

    [TestMethod]
    public async Task CreatePatch_LatestIsFull_CreatesVersion()
    {
        // arrange
        _files.AddFullVersion(FullVersion);
        _files.AddExtraction(NewVersion);

        // act
        ScriptResult result = await ScriptRunner.RunCreate(ScriptRunner.CreatePatch, _files, NewVersion);

        // assert
        result.ExitCode.Should().Be(0, result.Output);
        _files.VersionShouldRebuildExtraction(NewVersion);

        JsonNode expected = JsonNode.Parse($$"""
            {
              "hdp": "{{AppVersion.GetAppVersion()}}",
              "json": "patch",
              "depends-on": "2.55.0.10000",
              "root-version": "2.55.0.10000",
              "extracted": true,
              "files": {
                "[data]": {
                  "boostdata": "boostdata_30000.patch.json",
                  "typedescriptiondata": "typedescriptiondata_30000.patch.json",
                  "[maps]": { "alterac_pass": { "boostdata": "boostdata_30000.patch.json" } }
                },
                "[gamestrings]": {
                  "dede": "gamestrings_30000_dede.patch.json",
                  "enus": "gamestrings_30000_enus.patch.json",
                  "mapdata|dede": "gamestrings_mapdata_30000_dede.patch.json",
                  "mapdata|enus": "gamestrings_mapdata_30000_enus.patch.json",
                  "[maps]": { "alterac_pass": { "enus": "gamestrings_30000_enus.patch.json" } }
                }
              }
            }
            """)!;
        _files.ReadHdpJson(NewVersion).ToJsonString().Should().Be(expected.ToJsonString());
    }

    [TestMethod]
    public async Task CreatePatch_LatestIsPatch_DependsOnLatest()
    {
        // arrange
        _files.AddFullVersion(FullVersion);
        _files.AddPatchVersion(PatchVersion);
        _files.AddExtraction(NewVersion);

        // act
        ScriptResult result = await ScriptRunner.RunCreate(ScriptRunner.CreatePatch, _files, NewVersion);

        // assert
        result.ExitCode.Should().Be(0, result.Output);
        VersionShouldDependOn(PatchVersion);
        _files.VersionShouldRebuildExtraction(NewVersion);
    }

    [TestMethod]
    public async Task CreatePatch_LatestIsSkipped_DependsOnLastExtracted()
    {
        // arrange
        _files.AddFullVersion(FullVersion);
        _files.AddPatchVersion(PatchVersion);
        _files.AddSkippedVersion(SkippedVersion);
        _files.AddExtraction(NewVersion);

        // act
        ScriptResult result = await ScriptRunner.RunCreate(ScriptRunner.CreatePatch, _files, NewVersion);

        // assert
        result.ExitCode.Should().Be(0, result.Output);
        VersionShouldDependOn(PatchVersion);
        _files.VersionShouldRebuildExtraction(NewVersion);
    }

    [TestMethod]
    public async Task CreatePatch_SkippedAfterFull_DependsOnFull()
    {
        // arrange
        _files.AddFullVersion(FullVersion);
        _files.AddSkippedVersion(SkippedVersion);
        _files.AddExtraction(NewVersion);

        // act
        ScriptResult result = await ScriptRunner.RunCreate(ScriptRunner.CreatePatch, _files, NewVersion);

        // assert
        result.ExitCode.Should().Be(0, result.Output);
        VersionShouldDependOn(FullVersion);
        _files.VersionShouldRebuildExtraction(NewVersion);
    }

    [TestMethod]
    public async Task CreatePatch_LocaleNotInLatest_IgnoresLocale()
    {
        // arrange
        _files.AddFullVersion(FullVersion);
        _files.AddPatchVersion(PatchVersion, ["enus"]);
        _files.AddExtraction(NewVersion, locales: ["enus"]);

        // act
        ScriptResult result = await ScriptRunner.RunCreate(ScriptRunner.CreatePatch, _files, NewVersion);

        // assert
        result.ExitCode.Should().Be(0, result.Output);
        _files.VersionShouldRebuildExtraction(NewVersion);
    }

    [TestMethod]
    public async Task CreatePatch_NoMaps_CreatesVersion()
    {
        // arrange
        _files.AddFullVersion(FullVersion);
        _files.AddExtraction(NewVersion, hasMaps: false);

        // act
        ScriptResult result = await ScriptRunner.RunCreate(ScriptRunner.CreatePatch, _files, NewVersion);

        // assert
        result.ExitCode.Should().Be(0, result.Output);
        _files.VersionShouldRebuildExtraction(NewVersion);
    }

    [TestMethod]
    public async Task CreatePatch_NoGameStrings_ReturnsErrorWithoutCreatingVersion()
    {
        // arrange
        _files.AddFullVersion(FullVersion);
        _files.AddExtraction(NewVersion, hasGameStrings: false);

        // act
        ScriptResult result = await ScriptRunner.RunCreate(ScriptRunner.CreatePatch, _files, NewVersion);

        // assert
        result.ExitCode.Should().Be(1, result.Output);
        result.Output.Should().Contain("--localized-text extract");
        Directory.Exists(_files.GetVersionDirectory(NewVersion)).Should().BeFalse();
    }

    [TestMethod]
    public async Task CreatePatch_NewDataType_ReturnsErrorWithoutCreatingVersion()
    {
        // arrange
        _files.AddFullVersion(FullVersion);
        _files.AddExtraction(NewVersion, dataTypes: ["abillinkdata", "boostdata", "typedescriptiondata"]);

        // act
        ScriptResult result = await ScriptRunner.RunCreate(ScriptRunner.CreatePatch, _files, NewVersion);

        // assert
        result.ExitCode.Should().Be(1, result.Output);
        result.Output.Should().Contain("abillinkdata").And.Contain("'full'");
        Directory.Exists(_files.GetVersionDirectory(NewVersion)).Should().BeFalse();
    }

    [TestMethod]
    public async Task CreatePatch_NewLocale_ReturnsErrorWithoutCreatingVersion()
    {
        // arrange
        _files.AddFullVersion(FullVersion);
        _files.AddExtraction(NewVersion, locales: ["dede", "enus", "kokr"]);

        // act
        ScriptResult result = await ScriptRunner.RunCreate(ScriptRunner.CreatePatch, _files, NewVersion);

        // assert
        result.ExitCode.Should().Be(1, result.Output);
        result.Output.Should().Contain("kokr").And.Contain("'full'");
        Directory.Exists(_files.GetVersionDirectory(NewVersion)).Should().BeFalse();
    }

    [TestMethod]
    public async Task CreatePatch_LatestHasOtherHdpMajorVersion_ReturnsErrorWithoutCreatingVersion()
    {
        // arrange
        _files.AddFullVersion(FullVersion, "1.2.3");
        _files.AddExtraction(NewVersion);

        // act
        ScriptResult result = await ScriptRunner.RunCreate(ScriptRunner.CreatePatch, _files, NewVersion);

        // assert
        result.ExitCode.Should().Be(1, result.Output);
        result.Output.Should().Contain("1.2.3").And.Contain("'full'");
        Directory.Exists(_files.GetVersionDirectory(NewVersion)).Should().BeFalse();
    }

    private void VersionShouldDependOn(string version)
    {
        JsonNode hdpJson = _files.ReadHdpJson(NewVersion);

        hdpJson["depends-on"]!.GetValue<string>().Should().Be(version);
        hdpJson["root-version"]!.GetValue<string>().Should().Be(FullVersion);
    }
}
