using Microsoft.Extensions.Configuration;

namespace HeroesDataParser.Tests;

[TestClass]
public sealed class AppSettingsTests : IDisposable
{
    private readonly TestConsole _console = new();
    private readonly string _directory = Directory.CreateTempSubdirectory("hdp-app-settings-tests").FullName;

    public AppSettingsTests()
    {
        _console.Profile.Width = 1000;

        File.WriteAllText(
            Path.Join(_directory, AppSettings.FileName),
            """
            {
              "Serilog": { "MinimumLevel": { "Default": "Warning" } },
              "Portable": false,
              "RootOptions": {
                "Hidden": {
                  "AnimatedImageType": "apng", // a comment
                  "AllowHeroHiddenAbilities": true
                }
              }
            }
            """);
    }

    public void Dispose()
    {
        _console.Dispose();
        Directory.Delete(_directory, true);
    }

    [TestMethod]
    public void Load_NoOverrideFile_ReturnsSettings()
    {
        // act
        IConfigurationRoot? configuration = AppSettings.Load(_directory, _console);

        // assert
        configuration.Should().NotBeNull();
        configuration["RootOptions:Hidden:AnimatedImageType"].Should().Be("apng");
        _console.Output.Should().BeEmpty();
    }

    [TestMethod]
    public void Load_OverrideFile_OverridesOnlyItsSettings()
    {
        // arrange
        WriteOverrideFile("""{ "RootOptions": { "Hidden": { "AnimatedImageType": "gif" } } }""");

        // act
        IConfigurationRoot? configuration = AppSettings.Load(_directory, _console);

        // assert
        configuration.Should().NotBeNull();
        configuration["RootOptions:Hidden:AnimatedImageType"].Should().Be("gif");
        configuration["RootOptions:Hidden:AllowHeroHiddenAbilities"].Should().Be("True");
        _console.Output.Should().BeEmpty();
    }

    [TestMethod]
    [DataRow("""{ "RootOptions": { "Hidden": { "AnimatedImageType": "webp" } } }""", "RootOptions:Hidden:AnimatedImageType", "webp")]
    [DataRow("""{ "RootOptions": { "Hidden": { "HeroImages": { "HeroData": "[yes]" } } } }""", "RootOptions:Hidden:HeroImages:HeroData", "[yes]")]
    [DataRow("""{ "Portable": "yes" }""", "Portable", "yes")]
    [DataRow("""{ "Serilog": { "MinimumLevel": { "Default": "Loud" } } }""", "Serilog", "Loud")]
    [DataRow("""{ "Serilog": { "MinimumLevel": { "Override": { "TACTLib": "Loud" } } } }""", "LoggingLevelSwitch", "Loud")]
    public void Load_InvalidValue_PrintsSettingAndReturnsNull(string json, string setting, string value)
    {
        // arrange
        WriteOverrideFile(json);

        // act
        IConfigurationRoot? configuration = AppSettings.Load(_directory, _console);

        // assert
        configuration.Should().BeNull();
        _console.Output.Should().Contain(setting).And.Contain(value).And.Contain(Path.Join(_directory, AppSettings.OverrideFileName));
    }

    [TestMethod]
    public void Load_InvalidValueWithoutOverrideFile_PrintsSettingsFile()
    {
        // arrange
        File.WriteAllText(Path.Join(_directory, AppSettings.FileName), """{ "Portable": "yes" }""");

        // act
        IConfigurationRoot? configuration = AppSettings.Load(_directory, _console);

        // assert
        configuration.Should().BeNull();
        _console.Output.Should().Contain("Portable").And.Contain(Path.Join(_directory, AppSettings.FileName));
    }

    [TestMethod]
    [DataRow("""{ "RootOptions": """)]
    [DataRow("")]
    public void Load_InvalidJson_PrintsFileAndReturnsNull(string json)
    {
        // arrange
        WriteOverrideFile(json);

        // act
        IConfigurationRoot? configuration = AppSettings.Load(_directory, _console);

        // assert
        configuration.Should().BeNull();
        _console.Output.Should().Contain(Path.Join(_directory, AppSettings.OverrideFileName)).And.Contain("LineNumber");
    }

    private void WriteOverrideFile(string json)
    {
        File.WriteAllText(Path.Join(_directory, AppSettings.OverrideFileName), json);
    }
}
