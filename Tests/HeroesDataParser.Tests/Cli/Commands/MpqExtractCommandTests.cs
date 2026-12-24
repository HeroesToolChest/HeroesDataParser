namespace HeroesDataParser.Cli.Commands.Tests;

[TestClass]
public class MpqExtractCommandTests
{
    private const string S2MAFilePath = "TestS2MAFiles/minimaps.s2ma";

    private readonly ILogger<MpqExtractCommand> _logger;
    private readonly IOptions<MpqExtractOptions> _options;
    private readonly IMpqExtractService _mpqExtractService;
    private readonly MpqExtractOptions _mpqExtractOptions = new();

    public MpqExtractCommandTests()
    {
        _logger = Substitute.For<ILogger<MpqExtractCommand>>();
        _options = Substitute.For<IOptions<MpqExtractOptions>>();
        _mpqExtractService = Substitute.For<IMpqExtractService>();

        _options.Value.Returns(_mpqExtractOptions);
        _mpqExtractService.Extract(Arg.Any<CancellationToken>()).Returns(Task.FromResult(true));
    }

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public async Task MpqExtractCommand_MissingRequiredArgument_ReturnsError()
    {
        // act
        CommandAppResult result = await RunCommand("-o", "output");

        // assert
        result.ExitCode.Should().Be(-1);
        result.Output.Should().Contain("Missing required argument 'file-path'");
    }

    [TestMethod]
    public async Task MpqExtractCommand_FileDoesNotExist_ReturnsError()
    {
        // act
        CommandAppResult result = await RunCommand("does-not-exist.s2ma");

        // assert
        result.ExitCode.Should().Be(-1);
        result.Output.Should().Contain("<file-path> does not exist");
    }

    [TestMethod]
    public async Task MpqExtractCommand_UnsupportedFileExtension_ReturnsError()
    {
        // arrange
        string filePath = Path.GetTempFileName();

        try
        {
            // act
            CommandAppResult result = await RunCommand(filePath);

            // assert
            result.ExitCode.Should().Be(-1);
            result.Output.Should().Contain(".s2ma or .StormReplay");
        }
        finally
        {
            File.Delete(filePath);
        }
    }

    [TestMethod]
    public async Task MpqExtractCommand_OutputPathIsFile_ReturnsError()
    {
        // act
        CommandAppResult result = await RunCommand(S2MAFilePath, "-o", S2MAFilePath);

        // assert
        result.ExitCode.Should().Be(-1);
        result.Output.Should().Contain("--output-path is an existing file");
    }

    [TestMethod]
    public async Task MpqExtractCommand_NoOutputPath_UsesDirectoryNamedAfterFile()
    {
        // act
        CommandAppResult result = await RunCommand(S2MAFilePath);

        // assert
        result.ExitCode.Should().Be(0);
        _mpqExtractOptions.FilePath.Should().Be(Path.GetFullPath(S2MAFilePath));
        _mpqExtractOptions.OutputDirectory.Should().Be(Path.GetFullPath("minimaps"));
    }

    [TestMethod]
    [DataRow(".StormReplay")]
    [DataRow(".stormreplay")]
    [DataRow(".S2MA")]
    public async Task MpqExtractCommand_SupportedFileExtension_ExecutesSuccessfully(string extension)
    {
        // arrange
        string filePath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}{extension}");
        await File.WriteAllBytesAsync(filePath, [], TestContext.CancellationToken);

        try
        {
            // act
            CommandAppResult result = await RunCommand(filePath, "-o", "output");

            // assert
            result.ExitCode.Should().Be(0);
            _mpqExtractOptions.FilePath.Should().Be(filePath);
            _mpqExtractOptions.OutputDirectory.Should().Be(Path.GetFullPath("output"));
        }
        finally
        {
            File.Delete(filePath);
        }
    }

    [TestMethod]
    public async Task MpqExtractCommand_NoFilterOptions_IncludesAllFiles()
    {
        // act
        CommandAppResult result = await RunCommand(S2MAFilePath);

        // assert
        result.ExitCode.Should().Be(0);
        _mpqExtractOptions.IncludeFilters.Should().BeEquivalentTo(["**/*"]);
        _mpqExtractOptions.ExcludeFilters.Should().BeEmpty();
        _mpqExtractOptions.Flatten.Should().BeFalse();
        _mpqExtractOptions.DuplicateHandling.Should().Be(ExtractDuplicateHandling.Error);
    }

    [TestMethod]
    public async Task MpqExtractCommand_FilterOptions_SetsFilters()
    {
        // act
        CommandAppResult result = await RunCommand(S2MAFilePath, "-i", "**/*.txt", "--include-filter", "MapInfo", "-e", "kokr.stormdata/**", "--exclude-filter", "**/a.txt");

        // assert
        result.ExitCode.Should().Be(0);
        _mpqExtractOptions.IncludeFilters.Should().BeEquivalentTo(["**/*.txt", "MapInfo"]);
        _mpqExtractOptions.ExcludeFilters.Should().BeEquivalentTo(["kokr.stormdata/**", "**/a.txt"]);
    }

    [TestMethod]
    [DataRow("error", ExtractDuplicateHandling.Error)]
    [DataRow("ignore", ExtractDuplicateHandling.Ignore)]
    [DataRow("Overwrite", ExtractDuplicateHandling.Overwrite)]
    [DataRow("APPEND", ExtractDuplicateHandling.Append)]
    public async Task MpqExtractCommand_FlattenWithDuplicates_SetsOptions(string value, ExtractDuplicateHandling expected)
    {
        // act
        CommandAppResult result = await RunCommand(S2MAFilePath, "--flatten", "--duplicates", value);

        // assert
        result.ExitCode.Should().Be(0);
        _mpqExtractOptions.Flatten.Should().BeTrue();
        _mpqExtractOptions.DuplicateHandling.Should().Be(expected);
    }

    [TestMethod]
    public async Task MpqExtractCommand_DuplicatesWithoutFlatten_ReturnsError()
    {
        // act
        CommandAppResult result = await RunCommand(S2MAFilePath, "--duplicates", "append");

        // assert
        result.ExitCode.Should().Be(-1);
        result.Output.Should().Contain("--duplicates is only valid when --flatten is specified");
    }

    [TestMethod]
    public async Task MpqExtractCommand_ServiceFails_ReturnsExitCodeOne()
    {
        // arrange
        _mpqExtractService.Extract(Arg.Any<CancellationToken>()).Returns(Task.FromResult(false));

        // act
        CommandAppResult result = await RunCommand(S2MAFilePath);

        // assert
        result.ExitCode.Should().Be(1);
    }

    private async Task<CommandAppResult> RunCommand(params string[] args)
    {
        ServiceCollection services = new();
        services.AddSingleton(_logger);
        services.AddSingleton(_options);
        services.AddSingleton(_mpqExtractService);

        CommandAppTester app = new(new TypeRegistrar(services));
        app.SetDefaultCommand<MpqExtractCommand>();

        return await app.RunAsync(args, TestContext.CancellationToken);
    }
}
