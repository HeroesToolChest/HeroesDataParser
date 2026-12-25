namespace HeroesDataParser.Infrastructure.Commands.JsonFilePatchCommands.Tests;

[TestClass]
public class JsonApplyServiceTests
{
    private readonly ILogger<JsonApplyService> _logger;
    private readonly IOptions<JsonApplyOptions> _options;
    private readonly TestConsole _console;
    private readonly IJsonSerializerOptionService _jsonSerializerOptionService;

    public JsonApplyServiceTests()
    {
        _logger = Substitute.For<ILogger<JsonApplyService>>();
        _options = Substitute.For<IOptions<JsonApplyOptions>>();
        _console = new TestConsole();
        _jsonSerializerOptionService = Substitute.For<IJsonSerializerOptionService>();
    }

    public TestContext TestContext { get; set; }

    [TestMethod]
    public async Task ApplyJsonPatch_InvalidJsonPatchFile_ReturnsError()
    {
        // arrange
        _options.Value.Returns(new JsonApplyOptions()
        {
            JsonFilePath = Path.Combine("TestJsonFiles", "announcerdata_96477_enus.json"),
            JsonPatchFilePath = Path.Combine("TestJsonFiles", "invalid_patch.json"),
        });

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(new JsonSerializerOptions()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = true,
        });

        JsonApplyService jsonApplyService = new(_logger, _options, _console, _jsonSerializerOptionService);

        // act
        bool isSuccessful = await jsonApplyService.ApplyJsonPatch();

        // assert
        isSuccessful.Should().BeFalse();
        _console.Output.Should().Contain("Not a valid JSON patch");
    }

    [TestMethod]
    [DataRow("not json", "Failed to parse JSON file from")]
    [DataRow("[]", "Not a data or gamestrings file:")]
    [DataRow("1", "Not a data or gamestrings file:")]
    [DataRow("{\"items\":{}}", "Not a data or gamestrings file:")]
    [DataRow("{\"meta\":1,\"items\":{}}", "Not a data or gamestrings file:")]
    [DataRow("{\"meta\":{\"itemsType\":\"Other\"},\"items\":{}}", "Not a data or gamestrings file:")]
    public async Task ApplyJsonPatch_InvalidDataFile_ReturnsFalse(string dataFileText, string expected)
    {
        // arrange
        string directory = Directory.CreateDirectory(Path.Combine(TestConstants.TestDirectory, nameof(ApplyJsonPatch_InvalidDataFile_ReturnsFalse))).FullName;
        string jsonFilePath = Path.Combine(directory, $"{Guid.NewGuid()}.json");
        string outputFilePath = Path.Combine(directory, $"{Guid.NewGuid()}.json");
        await File.WriteAllTextAsync(jsonFilePath, dataFileText, TestContext.CancellationToken);
        _console.Profile.Width = 1000; // so the text is not wrapped

        _options.Value.Returns(new JsonApplyOptions()
        {
            JsonFilePath = jsonFilePath,
            JsonPatchFilePath = Path.Combine("TestJsonFiles", "announcerpackdata_96477_enus.patch.json"),
            OutputFilePath = outputFilePath,
        });

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        JsonApplyService jsonApplyService = new(_logger, _options, _console, _jsonSerializerOptionService);

        // act
        bool isSuccessful = await jsonApplyService.ApplyJsonPatch();

        // assert
        isSuccessful.Should().BeFalse();
        _console.Output.Should().Contain(expected).And.Contain(jsonFilePath);
        File.Exists(outputFilePath).Should().BeFalse();
    }

    [TestMethod]
    [DataRow("[{\"op\":\"replace\",\"path\":\"/items/NotInFile/name\",\"value\":\"x\"}]")]
    [DataRow("[{\"op\":\"test\",\"path\":\"/meta/dataType\",\"value\":\"Other\"}]")]
    public async Task ApplyJsonPatch_PatchIsForAnotherFile_ReturnsFalse(string patchFileText)
    {
        // arrange
        string directory = Directory.CreateDirectory(Path.Combine(TestConstants.TestDirectory, nameof(ApplyJsonPatch_PatchIsForAnotherFile_ReturnsFalse))).FullName;
        string patchFilePath = Path.Combine(directory, $"{Guid.NewGuid()}.patch.json");
        string outputFilePath = Path.Combine(directory, $"{Guid.NewGuid()}.json");
        await File.WriteAllTextAsync(patchFilePath, patchFileText, TestContext.CancellationToken);

        _options.Value.Returns(new JsonApplyOptions()
        {
            JsonFilePath = Path.Combine("TestJsonFiles", "announcerpackdata_96477_enus.json"),
            JsonPatchFilePath = patchFilePath,
            OutputFilePath = outputFilePath,
            DeletePatchFile = true,
        });

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        JsonApplyService jsonApplyService = new(_logger, _options, _console, _jsonSerializerOptionService);

        // act
        bool isSuccessful = await jsonApplyService.ApplyJsonPatch();

        // assert
        isSuccessful.Should().BeFalse();
        _console.Output.Should().Contain("The patch does not fit the JSON file");
        File.Exists(outputFilePath).Should().BeFalse();
        File.Exists(patchFilePath).Should().BeTrue();
    }

    [TestMethod]
    public async Task ApplyJsonPatch_OutputPathHasBrackets_ReturnsTrue()
    {
        // arrange
        string outputFilePath = Path.Combine(TestConstants.TestDirectory, "ApplyJsonPatch[1]", "announcerdata_96477_enus.json");

        _options.Value.Returns(new JsonApplyOptions()
        {
            JsonFilePath = Path.Combine("TestJsonFiles", "announcerpackdata_96477_enus.json"),
            JsonPatchFilePath = Path.Combine("TestJsonFiles", "announcerpackdata_96477_enus.patch.json"),
            OutputFilePath = outputFilePath,
        });

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        JsonApplyService jsonApplyService = new(_logger, _options, _console, _jsonSerializerOptionService);

        // act
        bool isSuccessful = await jsonApplyService.ApplyJsonPatch();

        // assert
        isSuccessful.Should().BeTrue();
        _console.Output.Should().Contain("ApplyJsonPatch[1]");
        File.Exists(outputFilePath).Should().BeTrue();
    }

    [TestMethod]
    public async Task ApplyJsonPatch_ValidJsonDataPatchFile_NewPatchedFileCreated()
    {
        // arrange
        string outputFilePath = Path.Combine(TestConstants.TestDirectory, nameof(ApplyJsonPatch_ValidJsonDataPatchFile_NewPatchedFileCreated), "announcerdata_96477_enus.json");

        _options.Value.Returns(new JsonApplyOptions()
        {
            JsonFilePath = Path.Combine("TestJsonFiles", "announcerpackdata_96477_enus.json"),
            JsonPatchFilePath = Path.Combine("TestJsonFiles", "announcerpackdata_96477_enus.patch.json"),
            OutputFilePath = outputFilePath,
            JsonIndent = true,
        });

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        JsonApplyService jsonApplyService = new(_logger, _options, _console, _jsonSerializerOptionService);

        // act
        bool isSuccessful = await jsonApplyService.ApplyJsonPatch();

        // assert
        isSuccessful.Should().BeTrue();
        _console.Output.Should().Contain("JSON patch applied successfully");

        string patchedText = File.ReadAllText(outputFilePath).ReplaceLineEndings("\n");
        string comparedToText = File.ReadAllText(Path.Combine("TestJsonFiles", "announcerpackdata_96477_enus_patched_map.json")).ReplaceLineEndings("\n");

        patchedText.Should().BeEquivalentTo(comparedToText);
    }

    [TestMethod]
    public async Task ApplyJsonPatch_AbilLinkDataPatchFile_PatchedInIndexOrder()
    {
        // arrange
        string outputFilePath = Path.Combine(TestConstants.TestDirectory, nameof(ApplyJsonPatch_AbilLinkDataPatchFile_PatchedInIndexOrder), "abillinkdata_97407.json");

        _options.Value.Returns(new JsonApplyOptions()
        {
            JsonFilePath = Path.Combine("TestJsonFiles", "abillinkdata_97407.json"),
            JsonPatchFilePath = Path.Combine("TestJsonFiles", "abillinkdata_97407.patch.json"),
            OutputFilePath = outputFilePath,
            JsonIndent = true,
        });

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        JsonApplyService jsonApplyService = new(_logger, _options, _console, _jsonSerializerOptionService);

        // act
        bool isSuccessful = await jsonApplyService.ApplyJsonPatch();

        // assert
        isSuccessful.Should().BeTrue();
        _console.Output.Should().Contain("JSON patch applied successfully");

        string patchedText = File.ReadAllText(outputFilePath).ReplaceLineEndings("\n");
        string comparedToText = File.ReadAllText(Path.Combine("TestJsonFiles", "abillinkdata_97407_patched_map.json")).ReplaceLineEndings("\n");

        patchedText.Should().Be(comparedToText.TrimEnd('\n'));
    }

    [TestMethod]
    public async Task ApplyJsonPatch_ValidJsonGameStringPatchFile_NewPatchedFileCreated()
    {
        // arrange
        string outputFilePath = Path.Combine(TestConstants.TestDirectory, nameof(ApplyJsonPatch_ValidJsonGameStringPatchFile_NewPatchedFileCreated), "gamestrings_96477_enus.json");
        string patchFilePath = Path.Combine("TestJsonFiles", "gamestrings_96477_enus.patch.json");
        _options.Value.Returns(new JsonApplyOptions()
        {
            JsonFilePath = Path.Combine("TestJsonFiles", "gamestrings_96477_enus.json"),
            JsonPatchFilePath = patchFilePath,
            OutputFilePath = outputFilePath,
            DeletePatchFile = false,
            JsonIndent = true,
        });

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        JsonApplyService jsonApplyService = new(_logger, _options, _console, _jsonSerializerOptionService);

        // act
        bool isSuccessful = await jsonApplyService.ApplyJsonPatch();

        // assert
        isSuccessful.Should().BeTrue();
        _console.Output.Should().Contain("JSON patch applied successfully");

        string patchedText = File.ReadAllText(outputFilePath).ReplaceLineEndings("\n");
        string comparedToText = File.ReadAllText(Path.Combine("TestJsonFiles", "gamestrings_96477_enus_patched_map.json")).ReplaceLineEndings("\n");

        patchedText.Should().BeEquivalentTo(comparedToText);

        File.Exists(patchFilePath).Should().BeTrue();
    }

    [TestMethod]
    public async Task ApplyJsonPatch_DeletePatchFile_PatchFileDeleted()
    {
        // arrange
        string testOuputDirectory = Path.Combine(TestConstants.TestDirectory, nameof(ApplyJsonPatch_DeletePatchFile_PatchFileDeleted));
        string clonedPatchFilePath = Path.Combine(testOuputDirectory, "gamestrings_96477_enus.patch.json");
        string outputFilePath = Path.Combine(testOuputDirectory, "gamestrings_96477_enus.json");

        string patchFileContent = File.ReadAllText(Path.Combine("TestJsonFiles", "gamestrings_96477_enus.patch.json"));
        Directory.CreateDirectory(testOuputDirectory);
        using (StreamWriter streamWriter = File.CreateText(clonedPatchFilePath))
        {
            streamWriter.Write(patchFileContent);
        }

        _options.Value.Returns(new JsonApplyOptions()
        {
            JsonFilePath = Path.Combine("TestJsonFiles", "gamestrings_96477_enus.json"),
            JsonPatchFilePath = clonedPatchFilePath,
            OutputFilePath = outputFilePath,
            DeletePatchFile = true,
        });

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        JsonApplyService jsonApplyService = new(_logger, _options, _console, _jsonSerializerOptionService);

        // act
        bool isSuccessful = await jsonApplyService.ApplyJsonPatch();

        // assert
        isSuccessful.Should().BeTrue();
        _console.Output.Should().Contain("JSON patch applied successfully")
            .And.Contain("Deleted JSON patch file");

        File.Exists(clonedPatchFilePath).Should().BeFalse();
    }

    [TestMethod]
    public async Task ApplyJsonPatch_HasEmptyCollections_PatchedCorrectly()
    {
        // arrange
        string outputFilePath = Path.Combine(TestConstants.TestDirectory, nameof(ApplyJsonPatch_HasEmptyCollections_PatchedCorrectly), "bundledata_97407.json");

        _options.Value.Returns(new JsonApplyOptions()
        {
            JsonFilePath = Path.Combine("TestJsonFiles", "bundledata_97039.json"),
            JsonPatchFilePath = Path.Combine("TestJsonFiles", "bundledata_97407.patch.json"),
            OutputFilePath = outputFilePath,
            JsonIndent = true,
        });

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        JsonApplyService jsonApplyService = new(_logger, _options, _console, _jsonSerializerOptionService);

        // act
        bool isSuccessful = await jsonApplyService.ApplyJsonPatch();

        // assert
        isSuccessful.Should().BeTrue();
        _console.Output.Should().Contain("JSON patch applied successfully");

        string patchedText = File.ReadAllText(outputFilePath).ReplaceLineEndings("\n");
        string comparedToText = File.ReadAllText(Path.Combine("TestJsonFiles", "bundledata_97407_patched.json")).ReplaceLineEndings("\n");

        patchedText.Should().BeEquivalentTo(comparedToText);
    }

    [TestMethod]
    public async Task ApplyJsonPatch__PatchedCorrectly()
    {
        // arrange
        string outputFilePath = Path.Combine(TestConstants.TestDirectory, nameof(ApplyJsonPatch__PatchedCorrectly), "herodata_97407.json");

        _options.Value.Returns(new JsonApplyOptions()
        {
            JsonFilePath = Path.Combine("TestJsonFiles", "herodata_97039_extracted.json"),
            JsonPatchFilePath = Path.Combine("TestJsonFiles", "herodata_97407.patch.json"),
            OutputFilePath = outputFilePath,
            JsonIndent = true,
        });

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        JsonApplyService jsonApplyService = new(_logger, _options, _console, _jsonSerializerOptionService);

        // act
        bool isSuccessful = await jsonApplyService.ApplyJsonPatch();

        // assert
        isSuccessful.Should().BeTrue();
        _console.Output.Should().Contain("JSON patch applied successfully");

        string patchedText = File.ReadAllText(outputFilePath).ReplaceLineEndings("\n");
        string comparedToText = File.ReadAllText(Path.Combine("TestJsonFiles", "herodata_97407_patched.json")).ReplaceLineEndings("\n");

        patchedText.Should().BeEquivalentTo(comparedToText);
    }
}
