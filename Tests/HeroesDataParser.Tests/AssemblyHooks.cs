namespace HeroesDataParser.Tests;

[TestClass]
public class AssemblyHooks
{
    [AssemblyInitialize]
    public static void Initialize(TestContext context)
    {
        if (Directory.Exists(TestConstants.TestDirectory))
            Directory.Delete(TestConstants.TestDirectory, true);

        // may be set on the computer that runs the tests, which would change the defaults; only cleared for this process
        Environment.SetEnvironmentVariable(CDNCacheSettingsHelpers.NoCDNCacheVariable, null);
        Environment.SetEnvironmentVariable(CDNCacheSettingsHelpers.CDNCacheMaxSizeVariable, null);
        Environment.SetEnvironmentVariable(CDNCacheSettingsHelpers.CDNCacheMaxUnusedDaysVariable, null);
    }
}
