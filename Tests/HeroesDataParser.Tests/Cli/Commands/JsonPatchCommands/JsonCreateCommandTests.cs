namespace HeroesDataParser.Cli.Commands.JsonPatchCommands.Tests;

[TestClass]
public class JsonCreateCommandTests
{
    private readonly ILogger<JsonCreateCommand> _logger;
    private readonly IOptions<JsonCreateOptions> _options;
    private readonly IJsonCreateService _jsonCreateService;

    public JsonCreateCommandTests()
    {
        _logger = Substitute.For<ILogger<JsonCreateCommand>>();
        _options = Substitute.For<IOptions<JsonCreateOptions>>();
        _jsonCreateService = Substitute.For<IJsonCreateService>();
        _jsonCreateService.CreateJsonPatch().Returns(true);
    }

    public TestContext TestContext { get; set; }

    [TestMethod]
    public void JsonCreateCommand_MissingRequiredArgument_ReturnsError()
    {
        // arrange
        CommandAppTester app = new();
        app.SetDefaultCommand<JsonCreateCommand>();

        // act
        CommandAppResult result = app.Run(
        [
            "oldfile.json",
        ]);

        // assert
        result.ExitCode.Should().Be(-1);
        result.Output.Should().Contain("required argument 'new-file-path'");
    }

    [TestMethod]
    public void JsonCreateCommand_OldFileDoesNotExist_ReturnsError()
    {
        // arrange
        CommandAppTester app = new();
        app.SetDefaultCommand<JsonCreateCommand>();

        // act
        CommandAppResult result = app.Run(
        [
            Path.Combine("TestJsonFiles", "some-file-that-doesnt-exist.json"),
            Path.Combine("TestJsonFiles", "announcerpackdata_96477_enus_patched_map.json"),
        ]);

        // assert
        result.ExitCode.Should().Be(-1);
        result.Output.Should().Contain("<old-file-path> does not exist");
    }

    [TestMethod]
    public void JsonCreateCommand_NewFileDoesNotExist_ReturnsError()
    {
        // arrange
        CommandAppTester app = new();
        app.SetDefaultCommand<JsonCreateCommand>();

        // act
        CommandAppResult result = app.Run(
        [
            Path.Combine("TestJsonFiles", "announcerpackdata_96477_enus.json"),
            Path.Combine("TestJsonFiles", "some-file-that-doesnt-exist.json"),
        ]);

        // assert
        result.ExitCode.Should().Be(-1);
        result.Output.Should().Contain("<new-file-path> does not exist");
    }

    [TestMethod]
    public void JsonCreateCommand_OutputDiretoryIsAnExistingFile_ReturnsError()
    {
        // arrange
        CommandAppTester app = new();
        app.SetDefaultCommand<JsonCreateCommand>();

        // act
        CommandAppResult result = app.Run(
        [
            Path.Combine("TestJsonFiles", "announcerpackdata_96477_enus.json"),
            Path.Combine("TestJsonFiles", "announcerpackdata_96477_enus_patched_map.json"),
            "-o", Path.Combine("TestJsonFiles", "announcerpackdata_96477_enus.json"),
        ]);

        // assert
        result.ExitCode.Should().Be(-1);
        result.Output.Should().Contain("is an existing file and not");
    }

    [TestMethod]
    public async Task JsonApplyCommand_SameOutputDirectoryNoOverwrite_ReturnsError()
    {
        // arrange
        JsonCreateOptions jsonCreateOptions = new();
        _options.Value.Returns(jsonCreateOptions);

        TypeRegistrar registrar = new(GetServiceCollection());

        CommandAppTester app = new(registrar);
        app.SetDefaultCommand<JsonCreateCommand>();

        // act
        CommandAppResult result = await app.RunAsync(
        [
            Path.Combine("TestJsonFiles", "announcerpackdata_96881_enus.json"),
            Path.Combine("TestJsonFiles", "announcerpackdata_96477_enus.json"),
        ],
        TestContext.CancellationToken);

        // assert
        result.ExitCode.Should().Be(1);
        result.Output.Should().Contain("already exists");
    }

    [TestMethod]
    [DataRow("old.json", "data.patch.json", false, "same as the new file")]
    [DataRow("old.json", "data.patch.json", true, "same as the new file")]
    [DataRow("data.patch.json", "data.json", false, "same as the old file")]
    [DataRow("data.patch.json", "data.json", true, "same as the old file")]
    public async Task JsonCreateCommand_OutputFileIsInputFile_ReturnsError(string oldFileName, string newFileName, bool overwrite, string expected)
    {
        // arrange
        string directory = Directory.CreateDirectory(Path.Combine(TestConstants.TestDirectory, nameof(JsonCreateCommand_OutputFileIsInputFile_ReturnsError), Guid.NewGuid().ToString())).FullName;
        string oldFilePath = Path.Combine(directory, oldFileName);
        string newFilePath = Path.Combine(directory, newFileName);
        await File.WriteAllTextAsync(oldFilePath, "{}", TestContext.CancellationToken);
        await File.WriteAllTextAsync(newFilePath, "{}", TestContext.CancellationToken);

        _options.Value.Returns(new JsonCreateOptions());

        TypeRegistrar registrar = new(GetServiceCollection());

        CommandAppTester app = new(registrar);
        app.SetDefaultCommand<JsonCreateCommand>();

        string[] options = overwrite ? ["--overwrite"] : [];

        // act
        CommandAppResult result = await app.RunAsync([oldFilePath, newFilePath, .. options], TestContext.CancellationToken);

        // assert
        result.ExitCode.Should().Be(1);
        result.Output.Should().Contain(expected);
        await _jsonCreateService.DidNotReceive().CreateJsonPatch();
    }

    [TestMethod]
    public async Task JsonApplyCommand_HasDefaultOutputDirectoryWithOverwrite_ReturnsSuccess()
    {
        // arrange
        JsonCreateOptions jsonCreateOptions = new();
        _options.Value.Returns(jsonCreateOptions);

        TypeRegistrar registrar = new(GetServiceCollection());

        CommandAppTester app = new(registrar);
        app.SetDefaultCommand<JsonCreateCommand>();

        // act
        CommandAppResult result = await app.RunAsync(
        [
            Path.Combine("TestJsonFiles", "announcerpackdata_96881_enus.json"),
            Path.Combine("TestJsonFiles", "announcerpackdata_96477_enus.json"),
            "--overwrite",
        ],
        TestContext.CancellationToken);

        // assert
        await AssertCommandSuccessful(result);

        jsonCreateOptions.OldJsonFilePath.Should().Be(Path.GetFullPath(Path.Combine("TestJsonFiles", "announcerpackdata_96881_enus.json")));
        jsonCreateOptions.NewJsonFilePath.Should().Be(Path.GetFullPath(Path.Combine("TestJsonFiles", "announcerpackdata_96477_enus.json")));
        jsonCreateOptions.OutputFilePath.Should().Be(Path.GetFullPath(Path.Combine("TestJsonFiles", "announcerpackdata_96477_enus.patch.json")));
        jsonCreateOptions.AllowOverwrite.Should().BeTrue();
        jsonCreateOptions.JsonIndent.Should().BeTrue();
    }

    [TestMethod]
    public async Task JsonApplyCommand_HasOutputDirectory_ReturnsSuccess()
    {
        // arrange
        JsonCreateOptions jsonCreateOptions = new();
        _options.Value.Returns(jsonCreateOptions);

        TypeRegistrar registrar = new(GetServiceCollection());

        CommandAppTester app = new(registrar);
        app.SetDefaultCommand<JsonCreateCommand>();

        // act
        CommandAppResult result = await app.RunAsync(
        [
            Path.Combine("TestJsonFiles", "announcerpackdata_96477_enus.json"),
            Path.Combine("TestJsonFiles", "announcerpackdata_96477_enus.patch.json"),
            "-o", "TestXmlFiles",
        ],
        TestContext.CancellationToken);

        // assert
        await AssertCommandSuccessful(result);

        jsonCreateOptions.OldJsonFilePath.Should().Be(Path.GetFullPath(Path.Combine("TestJsonFiles", "announcerpackdata_96477_enus.json")));
        jsonCreateOptions.NewJsonFilePath.Should().Be(Path.GetFullPath(Path.Combine("TestJsonFiles", "announcerpackdata_96477_enus.patch.json")));
        jsonCreateOptions.OutputFilePath.Should().Be(Path.GetFullPath(Path.Combine("TestXmlFiles", "announcerpackdata_96477_enus.patch.json")));
        jsonCreateOptions.AllowOverwrite.Should().BeFalse();
    }

    [TestMethod]
    public async Task JsonApplyCommand_NoIndentArgument_ReturnsSuccess()
    {
        // arrange
        JsonCreateOptions jsonCreateOptions = new();
        _options.Value.Returns(jsonCreateOptions);

        TypeRegistrar registrar = new(GetServiceCollection());

        CommandAppTester app = new(registrar);
        app.SetDefaultCommand<JsonCreateCommand>();

        // act
        CommandAppResult result = await app.RunAsync(
        [
            Path.Combine("TestJsonFiles", "announcerpackdata_96477_enus.json"),
            Path.Combine("TestJsonFiles", "announcerpackdata_96477_enus.patch.json"),
            "-o", "TestXmlFiles",
            "--no-indent",
        ],
        TestContext.CancellationToken);

        // assert
        await AssertCommandSuccessful(result);

        jsonCreateOptions.JsonIndent.Should().BeFalse();
    }

    [TestMethod]
    public async Task JsonCreateCommand_ServiceReturnsFalse_ReturnsExitCode1()
    {
        // arrange
        _options.Value.Returns(new JsonCreateOptions());
        _jsonCreateService.CreateJsonPatch().Returns(false);

        TypeRegistrar registrar = new(GetServiceCollection());

        CommandAppTester app = new(registrar);
        app.SetDefaultCommand<JsonCreateCommand>();

        // act
        CommandAppResult result = await app.RunAsync(
        [
            Path.Combine("TestJsonFiles", "announcerpackdata_96477_enus.json"), Path.Combine("TestJsonFiles", "announcerpackdata_96881_enus.json"),
            "-o", "TestXmlFiles",
        ],
        TestContext.CancellationToken);

        // assert
        result.ExitCode.Should().Be(1);
        await _jsonCreateService.Received(1).CreateJsonPatch();
    }

    private ServiceCollection GetServiceCollection()
    {
        ServiceCollection services = new();
        services.AddSingleton(_logger);
        services.AddSingleton(_options);
        services.AddSingleton(_jsonCreateService);

        return services;
    }

    private async Task AssertCommandSuccessful(CommandAppResult result)
    {
        result.ExitCode.Should().Be(0);
        await _jsonCreateService.Received(1).CreateJsonPatch();
    }
}
