namespace HeroesDataParser.Cli.Settings.Tests;

[TestClass]
[DoNotParallelize] // the environment variables are shared by all the tests
public sealed class CDNCacheSettingsHelpersTests : IDisposable
{
    private const string NoCDNCacheVariable = "HEROESDATAPARSER_NO_CDN_CACHE";
    private const string MaxSizeVariable = "HEROESDATAPARSER_CDN_CACHE_MAX_SIZE";
    private const string MaxUnusedDaysVariable = "HEROESDATAPARSER_CDN_CACHE_MAX_UNUSED_DAYS";

    // cleared for all the tests by AssemblyHooks
    public void Dispose()
    {
        Environment.SetEnvironmentVariable(NoCDNCacheVariable, null);
        Environment.SetEnvironmentVariable(MaxSizeVariable, null);
        Environment.SetEnvironmentVariable(MaxUnusedDaysVariable, null);
    }

    [TestMethod]
    public void SetOptions_LimitVariables_SetsLimits()
    {
        // arrange
        Environment.SetEnvironmentVariable(MaxSizeVariable, "2048");
        Environment.SetEnvironmentVariable(MaxUnusedDaysVariable, "0");

        // act
        CDNCacheOptions options = ValidateAndSetOptions(new RootSettings() { StorageType = StorageType.Online });

        // assert
        options.Enabled.Should().BeTrue();
        options.MaxSizeMB.Should().Be(2048);
        options.MaxUnusedDays.Should().Be(0);
    }

    [TestMethod]
    public void SetOptions_LimitOptionAndVariables_OptionOverridesOnlyItsVariable()
    {
        // arrange, the overridden variable is not read, so its value does not have to be valid
        Environment.SetEnvironmentVariable(MaxSizeVariable, "invalid");
        Environment.SetEnvironmentVariable(MaxUnusedDaysVariable, "5");

        // act
        CDNCacheOptions options = ValidateAndSetOptions(new RootSettings() { StorageType = StorageType.Online, CDNCacheMaxSizeMB = 100 });

        // assert
        options.MaxSizeMB.Should().Be(100);
        options.MaxUnusedDays.Should().Be(5);
    }

    [TestMethod]
    [DataRow("true", false)]
    [DataRow("TRUE", false)]
    [DataRow("1", false)]
    [DataRow(" 1 ", false)]
    [DataRow("false", true)]
    [DataRow("0", true)]
    [DataRow(" ", true)]
    public void SetOptions_NoCDNCacheVariable_SetsEnabled(string value, bool isEnabled)
    {
        // arrange
        Environment.SetEnvironmentVariable(NoCDNCacheVariable, value);
        Environment.SetEnvironmentVariable(MaxSizeVariable, "100");

        // act
        CDNCacheOptions options = ValidateAndSetOptions(new RootSettings() { StorageType = StorageType.Online });

        // assert
        options.Enabled.Should().Be(isEnabled);
    }

    [TestMethod]
    public void SetOptions_LimitOptionWithNoCDNCacheVariable_KeepsCacheEnabled()
    {
        // arrange
        Environment.SetEnvironmentVariable(NoCDNCacheVariable, "true");

        // act
        CDNCacheOptions options = ValidateAndSetOptions(new RootSettings() { StorageType = StorageType.Online, CDNCacheMaxUnusedDays = 5 });

        // assert
        options.Enabled.Should().BeTrue();
        options.MaxUnusedDays.Should().Be(5);
    }

    [TestMethod]
    public void SetOptions_NoCDNCacheOptionWithVariables_DisablesCache()
    {
        // arrange
        Environment.SetEnvironmentVariable(NoCDNCacheVariable, "false");
        Environment.SetEnvironmentVariable(MaxSizeVariable, "100");

        // act
        CDNCacheOptions options = ValidateAndSetOptions(new RootSettings() { StorageType = StorageType.Online, DisableCDNCache = true });

        // assert
        options.Enabled.Should().BeFalse();
    }

    // the variables are for every run, so they can't be an error for a run that has no use for them
    [TestMethod]
    [DataRow(NoCDNCacheVariable, "true")]
    [DataRow(MaxSizeVariable, "100")]
    [DataRow(MaxUnusedDaysVariable, "invalid")]
    public void SetOptions_StorageDoesNotDownload_IgnoresVariables(string variable, string value)
    {
        // arrange
        Environment.SetEnvironmentVariable(variable, value);

        // act
        CDNCacheOptions options = ValidateAndSetOptions(new RootSettings() { StorageType = StorageType.Game });

        // assert
        options.Should().BeEquivalentTo(new CDNCacheOptions());
    }

    [TestMethod]
    public void SetOptions_CASCExtractGameStorage_UsesVariables()
    {
        // arrange, the game storage downloads the missing files
        Environment.SetEnvironmentVariable(MaxSizeVariable, "100");

        // act
        CDNCacheOptions options = ValidateAndSetOptions(new CASCExtractSettings() { StorageType = StorageType.Game });

        // assert
        options.MaxSizeMB.Should().Be(100);
    }

    [TestMethod]
    [DataRow(NoCDNCacheVariable, "yes")]
    [DataRow(NoCDNCacheVariable, "2")]
    [DataRow(MaxSizeVariable, "-1")]
    [DataRow(MaxSizeVariable, "2GB")]
    [DataRow(MaxUnusedDaysVariable, "-1")]
    [DataRow(MaxUnusedDaysVariable, "1.5")]
    public void RootCommand_InvalidVariable_ReturnsError(string variable, string value)
    {
        // arrange
        Environment.SetEnvironmentVariable(variable, value);

        CommandAppTester app = new();
        app.SetDefaultCommand<HeroesDataParser.Cli.Commands.RootCommand>();

        // act
        CommandAppResult result = app.Run(["online"]);

        // assert
        result.ExitCode.Should().Be(-1);
        result.Output.Should().Contain(variable).And.Contain("must be");
    }

    private static CDNCacheOptions ValidateAndSetOptions(ICDNCacheSettings settings)
    {
        CDNCacheSettingsHelpers.Validate(settings).Successful.Should().BeTrue();

        CDNCacheOptions options = new();
        CDNCacheSettingsHelpers.SetOptions(settings, options);

        return options;
    }
}
