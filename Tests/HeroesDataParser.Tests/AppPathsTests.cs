using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Principal;

namespace HeroesDataParser.Tests;

[TestClass]
[DoNotParallelize] // the environment variable is shared by all the tests
public sealed class AppPathsTests : IDisposable
{
    private const string DataDirectoryVariable = "HEROESDATAPARSER_DATA_DIR";

    private readonly string? _originalDataDirectory = Environment.GetEnvironmentVariable(DataDirectoryVariable);
    private readonly TestConsole _console = new();
    private readonly string _directory = Directory.CreateTempSubdirectory("hdp-app-paths-tests").FullName;

    public AppPathsTests()
    {
        _console.Profile.Width = 1000;
    }

    public void Dispose()
    {
        Environment.SetEnvironmentVariable(DataDirectoryVariable, _originalDataDirectory);
        _console.Dispose();
        Directory.Delete(_directory, true);
    }

    [TestMethod]
    public void CanWriteTo_DirectoryDoesNotExist_CreatesDirectoryAndReturnsTrue()
    {
        // arrange
        string dataDirectory = Path.Join(_directory, "new", "data");
        Environment.SetEnvironmentVariable(DataDirectoryVariable, dataDirectory);

        // act
        bool result = AppPaths.CanWriteTo("logs", _console);

        // assert
        result.Should().BeTrue();
        Directory.Exists(Path.Join(dataDirectory, "logs")).Should().BeTrue();
        Directory.EnumerateFiles(dataDirectory, "*", SearchOption.AllDirectories).Should().BeEmpty();
        _console.Output.Should().BeEmpty();
    }

    [TestMethod]
    public void CanWriteTo_PathIsFile_PrintsErrorAndReturnsFalse()
    {
        // arrange
        string filePath = Path.Join(_directory, "[file]");
        File.WriteAllText(filePath, string.Empty);
        Environment.SetEnvironmentVariable(DataDirectoryVariable, filePath);

        // act
        bool result = AppPaths.CanWriteTo("logs", _console);

        // assert
        result.Should().BeFalse();
        _console.Output.Should().Contain(filePath).And.Contain(DataDirectoryVariable);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [SupportedOSPlatform("windows")]
    public void CanWriteTo_NoWriteAccess_PrintsErrorAndReturnsFalse()
    {
        // arrange
        DirectoryInfo logDirectory = Directory.CreateDirectory(Path.Join(_directory, "logs"));
        Environment.SetEnvironmentVariable(DataDirectoryVariable, _directory);

        FileSystemAccessRule denyRule = new(WindowsIdentity.GetCurrent().User!, FileSystemRights.CreateFiles, AccessControlType.Deny);
        DirectorySecurity security = logDirectory.GetAccessControl();
        security.AddAccessRule(denyRule);
        logDirectory.SetAccessControl(security);

        // act
        bool result = AppPaths.CanWriteTo("logs", _console);

        // assert
        result.Should().BeFalse();
        _console.Output.Should().Contain(_directory).And.Contain(DataDirectoryVariable);
    }
}
