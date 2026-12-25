namespace HeroesDataParser.Infrastructure.Commands.GameStringTextCommands.Tests;

[TestClass]
public class GameStringTextFormatServiceTests
{
    private readonly ILogger<GameStringTextFormatService> _logger;
    private readonly IOptions<GameStringTextFormatOptions> _options;
    private readonly TestConsole _console;
    private readonly IJsonSerializerOptionService _jsonSerializerOptionService;

    public GameStringTextFormatServiceTests()
    {
        _logger = Substitute.For<ILogger<GameStringTextFormatService>>();
        _options = Substitute.For<IOptions<GameStringTextFormatOptions>>();
        _console = new TestConsole();
        _jsonSerializerOptionService = Substitute.For<IJsonSerializerOptionService>();
    }

    [TestMethod]
    public async Task FormatGameStringText_NoRootMeta_ReturnsError()
    {
        // arrange
        _options.Value.Returns(new GameStringTextFormatOptions()
        {
            GameStringTextType = GameStringTextType.ColoredTextWithScaling,
            GameStringTextHltConstantRemoveMode = GameStringTextHltRemoveMode.None,
            GameStringTextHltStyleRemoveMode = GameStringTextHltRemoveMode.None,
            FilePath = Path.Combine("TestJsonFiles", "invalid_patch.json"),
            OutputDirectory = TestConstants.TestDirectory,
        });

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        GameStringTextFormatService gameStringTextFormatService = new(_logger, _options, _console, _jsonSerializerOptionService);

        // act
        bool isSuccessful = await gameStringTextFormatService.FormatGameStringText();

        // assert
        isSuccessful.Should().BeFalse();
        _console.Output.Should().Contain("Not a data or gamestrings file:");
    }

    [TestMethod]
    [DataRow("not json", "Failed to parse JSON file")]
    [DataRow("", "Failed to parse JSON file")]
    [DataRow("[{\"op\":\"replace\",\"path\":\"/a\",\"value\":1}]", "json-patch apply")]
    [DataRow("1", "Not a data or gamestrings file:")]
    [DataRow("{\"meta\":1,\"items\":{}}", "Not a data or gamestrings file:")]
    [DataRow("{\"meta\":{\"itemsType\":1},\"items\":{}}", "Not a data or gamestrings file:")]
    [DataRow("{\"meta\":{\"itemsType\":\"Data\",\"dataType\":\"BannerData\"},\"items\":{}}", "Missing 'gameStringText' property")]
    [DataRow("{\"meta\":{\"itemsType\":\"GameStrings\"},\"items\":{}}", "Missing 'gameStringText' property")]
    public async Task FormatGameStringText_InvalidFile_ReturnsFalse(string fileText, string expected)
    {
        // arrange
        string testDirectory = Directory.CreateDirectory(Path.Combine(TestConstants.TestDirectory, nameof(FormatGameStringText_InvalidFile_ReturnsFalse), Guid.NewGuid().ToString())).FullName;
        string inputFilePath = Path.Combine(testDirectory, "input.json");
        string outputFileDirectory = Path.Combine(testDirectory, "output");
        File.WriteAllText(inputFilePath, fileText);

        _console.Profile.Width = 1000; // so the text is not wrapped
        _options.Value.Returns(new GameStringTextFormatOptions()
        {
            GameStringTextType = GameStringTextType.PlainText,
            FilePath = inputFilePath,
            OutputDirectory = outputFileDirectory,
        });

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        GameStringTextFormatService gameStringTextFormatService = new(_logger, _options, _console, _jsonSerializerOptionService);

        // act
        bool isSuccessful = await gameStringTextFormatService.FormatGameStringText();

        // assert
        isSuccessful.Should().BeFalse();
        _console.Output.Should().Contain(expected);
        Directory.Exists(outputFileDirectory).Should().BeFalse();
    }

    // the meta values must match the text, so they only change if there are hlt-name attributes to remove
    [TestMethod]
    [DataRow(false, false, GameStringTextHltRemoveMode.None, false, false)]
    [DataRow(false, false, GameStringTextHltRemoveMode.Remove, false, false)]
    [DataRow(false, false, GameStringTextHltRemoveMode.RemoveAndUndo, false, false)]
    [DataRow(true, false, GameStringTextHltRemoveMode.None, true, false)]
    [DataRow(true, false, GameStringTextHltRemoveMode.Remove, true, false)]
    [DataRow(true, false, GameStringTextHltRemoveMode.RemoveAndUndo, true, false)]
    [DataRow(true, true, GameStringTextHltRemoveMode.None, true, true)]
    [DataRow(true, true, GameStringTextHltRemoveMode.Remove, true, false)]
    [DataRow(true, true, GameStringTextHltRemoveMode.RemoveAndUndo, false, false)]
    public async Task FormatGameStringText_HltRemoveMode_MetaMatchesText(bool replaced, bool preserved, GameStringTextHltRemoveMode mode, bool expectedReplaced, bool expectedPreserved)
    {
        // arrange
        string testDirectory = Directory.CreateDirectory(Path.Combine(TestConstants.TestDirectory, nameof(FormatGameStringText_HltRemoveMode_MetaMatchesText), Guid.NewGuid().ToString())).FullName;
        string outputFileDirectory = Path.Combine(testDirectory, "output");
        string vars = $$$"""{"replaced":{{{(replaced ? "true" : "false")}}},"preserved":{{{(preserved ? "true" : "false")}}}}""";
        string gameStringText = $$$"""{"locale":"ENUS","textType":"RawText","hasLevelExpressions":false,"constantVars":{{{vars}}},"styleVars":{{{vars}}}}""";
        (string FileName, string Text)[] files =
        [
            ("data.json", $$$"""{"meta":{"itemsType":"Data","dataType":"BannerData","localizedText":"None","gameStringText":{{{gameStringText}}}},"items":{}}"""),
            ("gamestrings.json", $$$"""{"meta":{"itemsType":"GameStrings","gameStringText":{{{gameStringText}}}},"items":{}}"""),
        ];

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        foreach ((string fileName, string text) in files)
        {
            File.WriteAllText(Path.Combine(testDirectory, fileName), text);

            _options.Value.Returns(new GameStringTextFormatOptions()
            {
                GameStringTextType = GameStringTextType.RawText,
                GameStringTextHltConstantRemoveMode = mode,
                GameStringTextHltStyleRemoveMode = mode,
                FilePath = Path.Combine(testDirectory, fileName),
                OutputDirectory = outputFileDirectory,
            });

            GameStringTextFormatService gameStringTextFormatService = new(_logger, _options, _console, _jsonSerializerOptionService);

            // act
            bool isSuccessful = await gameStringTextFormatService.FormatGameStringText();

            // assert
            isSuccessful.Should().BeTrue();

            using JsonDocument jsonDocument = JsonDocument.Parse(File.ReadAllText(Path.Combine(outputFileDirectory, fileName)));
            JsonElement resultElement = jsonDocument.RootElement.GetProperty("meta").GetProperty("gameStringText");

            foreach (string propertyName in new[] { "constantVars", "styleVars" })
            {
                resultElement.GetProperty(propertyName).GetProperty("replaced").GetBoolean().Should().Be(expectedReplaced, $"{fileName} {propertyName}");
                resultElement.GetProperty(propertyName).GetProperty("preserved").GetBoolean().Should().Be(expectedPreserved, $"{fileName} {propertyName}");
            }
        }
    }

    [TestMethod]
    public async Task FormatGameStringText_AbilLinkDataFile_NoGameStringsToUpdate()
    {
        // arrange
        string outputDirectory = Path.Combine(TestConstants.TestDirectory, nameof(FormatGameStringText_AbilLinkDataFile_NoGameStringsToUpdate));

        _options.Value.Returns(new GameStringTextFormatOptions()
        {
            GameStringTextType = GameStringTextType.ColoredTextWithScaling,
            GameStringTextHltConstantRemoveMode = GameStringTextHltRemoveMode.None,
            GameStringTextHltStyleRemoveMode = GameStringTextHltRemoveMode.None,
            FilePath = Path.Combine("TestJsonFiles", "abillinkdata_97407.json"),
            OutputDirectory = outputDirectory,
        });

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        GameStringTextFormatService gameStringTextFormatService = new(_logger, _options, _console, _jsonSerializerOptionService);

        // act
        bool isSuccessful = await gameStringTextFormatService.FormatGameStringText();

        // assert
        isSuccessful.Should().BeTrue();
        _console.Output.Should().Contain("ability link data");
        File.Exists(Path.Combine(outputDirectory, "abillinkdata_97407.json")).Should().BeFalse();
    }

    [TestMethod]
    public async Task FormatGameStringText_InvalidItemsType_ReturnsError()
    {
        // arrange
        _options.Value.Returns(new GameStringTextFormatOptions()
        {
            GameStringTextType = GameStringTextType.ColoredTextWithScaling,
            GameStringTextHltConstantRemoveMode = GameStringTextHltRemoveMode.None,
            GameStringTextHltStyleRemoveMode = GameStringTextHltRemoveMode.None,
            FilePath = Path.Combine("TestJsonFiles", "invalid_items_type.json"),
            OutputDirectory = TestConstants.TestDirectory,
        });

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        GameStringTextFormatService gameStringTextFormatService = new(_logger, _options, _console, _jsonSerializerOptionService);

        // act
        bool isSuccessful = await gameStringTextFormatService.FormatGameStringText();

        // assert
        isSuccessful.Should().BeFalse();
        _console.Output.Should().Contain("Not a data or gamestrings file:");
    }

    [TestMethod]
    public async Task FormatGameStringText_DataLocalizedTextIsExtract_ReturnsError()
    {
        // arrange
        _options.Value.Returns(new GameStringTextFormatOptions()
        {
            GameStringTextType = GameStringTextType.ColoredTextWithScaling,
            GameStringTextHltConstantRemoveMode = GameStringTextHltRemoveMode.None,
            GameStringTextHltStyleRemoveMode = GameStringTextHltRemoveMode.None,
            FilePath = Path.Combine("TestJsonFiles", "GameStringTextFormat", "herodata_96477_enus_data_extracted.json"),
            OutputDirectory = TestConstants.TestDirectory,
        });

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        GameStringTextFormatService gameStringTextFormatService = new(_logger, _options, _console, _jsonSerializerOptionService);

        // act
        bool isSuccessful = await gameStringTextFormatService.FormatGameStringText();

        // assert
        isSuccessful.Should().BeTrue();
        _console.Output.Should().Contain("'localizedText' value in JSON is");
    }

    [TestMethod]
    public async Task FormatGameStringText_DataRawTo_CTS_CRU_SR_ReturnNewFile()
    {
        // arrange
        string inputFileName = "original_herodata_97039_enus_rawtext_rc_rs_pc_ps.json";
        string outputFileDirectory = Path.Combine(TestConstants.TestDirectory, nameof(FormatGameStringText_DataRawTo_CTS_CRU_SR_ReturnNewFile));

        _options.Value.Returns(new GameStringTextFormatOptions()
        {
            GameStringTextType = GameStringTextType.ColoredTextWithScaling,
            GameStringTextHltConstantRemoveMode = GameStringTextHltRemoveMode.RemoveAndUndo,
            GameStringTextHltStyleRemoveMode = GameStringTextHltRemoveMode.Remove,
            FilePath = Path.Combine("TestJsonFiles", "GameStringTextFormat", inputFileName),
            OutputDirectory = outputFileDirectory,
            IsNewFile = true,
            JsonIndent = true,
        });

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        GameStringTextFormatService gameStringTextFormatService = new(_logger, _options, _console, _jsonSerializerOptionService);

        // act
        bool isSuccessful = await gameStringTextFormatService.FormatGameStringText();

        // assert
        isSuccessful.Should().BeTrue();
        _console.Output.Should().Contain("New formatted data file created at");

        string newOutputFile = Path.Combine(outputFileDirectory, inputFileName);
        File.Exists(newOutputFile).Should().BeTrue();

        string newFileContent = File.ReadAllText(newOutputFile);
        string comparedToText = File.ReadAllText(Path.Combine("TestJsonFiles", "GameStringTextFormat", "herodata_97039_enus_rawtext_to_colortextscaling_rs.json")).ReplaceLineEndings("\n");

        newFileContent.Should().BeEquivalentTo(comparedToText);
    }

    [TestMethod]
    public async Task FormatGameStringText_DataRawTo_CT_ReturnNewFile()
    {
        // arrange
        string inputFileName = "original_herodata_97039_enus_rawtext_rc_rs_pc_ps.json";
        string outputFileDirectory = Path.Combine(TestConstants.TestDirectory, nameof(FormatGameStringText_DataRawTo_CT_ReturnNewFile));

        _options.Value.Returns(new GameStringTextFormatOptions()
        {
            GameStringTextType = GameStringTextType.ColoredText,
            GameStringTextHltConstantRemoveMode = GameStringTextHltRemoveMode.None,
            GameStringTextHltStyleRemoveMode = GameStringTextHltRemoveMode.None,
            FilePath = Path.Combine("TestJsonFiles", "GameStringTextFormat", inputFileName),
            OutputDirectory = outputFileDirectory,
            IsNewFile = true,
            JsonIndent = true,
        });

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        GameStringTextFormatService gameStringTextFormatService = new(_logger, _options, _console, _jsonSerializerOptionService);

        // act
        bool isSuccessful = await gameStringTextFormatService.FormatGameStringText();

        // assert
        isSuccessful.Should().BeTrue();
        _console.Output.Should().Contain("New formatted data file created at");

        string newOutputFile = Path.Combine(outputFileDirectory, inputFileName);
        File.Exists(newOutputFile).Should().BeTrue();

        string newFileContent = File.ReadAllText(newOutputFile);
        string comparedToText = File.ReadAllText(Path.Combine("TestJsonFiles", "GameStringTextFormat", "herodata_97039_enus_rawtext_to_coloredtext_rc_rs_pc_ps.json")).ReplaceLineEndings("\n");

        newFileContent.Should().BeEquivalentTo(comparedToText);
    }

    [TestMethod]
    public async Task FormatGameStringText_DataRawTo_PT_CRU_SRU_ReturnNewFile()
    {
        // arrange
        string inputFileName = "original_herodata_97039_enus_rawtext_rc_rs_pc_ps.json";
        string outputFileDirectory = Path.Combine(TestConstants.TestDirectory, nameof(FormatGameStringText_DataRawTo_PT_CRU_SRU_ReturnNewFile));

        _options.Value.Returns(new GameStringTextFormatOptions()
        {
            GameStringTextType = GameStringTextType.PlainText,
            GameStringTextHltConstantRemoveMode = GameStringTextHltRemoveMode.RemoveAndUndo,
            GameStringTextHltStyleRemoveMode = GameStringTextHltRemoveMode.RemoveAndUndo,
            FilePath = Path.Combine("TestJsonFiles", "GameStringTextFormat", inputFileName),
            OutputDirectory = outputFileDirectory,
            IsNewFile = true,
            JsonIndent = true,
        });

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        GameStringTextFormatService gameStringTextFormatService = new(_logger, _options, _console, _jsonSerializerOptionService);

        // act
        bool isSuccessful = await gameStringTextFormatService.FormatGameStringText();

        // assert
        isSuccessful.Should().BeTrue();
        _console.Output.Should().Contain("New formatted data file created at");

        string newOutputFile = Path.Combine(outputFileDirectory, inputFileName);
        File.Exists(newOutputFile).Should().BeTrue();

        string newFileContent = File.ReadAllText(newOutputFile);
        string comparedToText = File.ReadAllText(Path.Combine("TestJsonFiles", "GameStringTextFormat", "herodata_97039_enus_rawtext_to_plaintext.json")).ReplaceLineEndings("\n");

        newFileContent.Should().BeEquivalentTo(comparedToText);
    }

    [TestMethod]
    public async Task FormatGameStringText_DataRawTo_PT_CR_SR_ReturnNewFile()
    {
        // arrange
        string inputFileName = "original_herodata_97039_enus_rawtext_rc_rs_pc_ps.json";
        string outputFileDirectory = Path.Combine(TestConstants.TestDirectory, nameof(FormatGameStringText_DataRawTo_PT_CR_SR_ReturnNewFile));

        _options.Value.Returns(new GameStringTextFormatOptions()
        {
            GameStringTextType = GameStringTextType.PlainText,
            GameStringTextHltConstantRemoveMode = GameStringTextHltRemoveMode.Remove,
            GameStringTextHltStyleRemoveMode = GameStringTextHltRemoveMode.Remove,
            FilePath = Path.Combine("TestJsonFiles", "GameStringTextFormat", inputFileName),
            OutputDirectory = outputFileDirectory,
            IsNewFile = true,
            JsonIndent = true,
        });

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        GameStringTextFormatService gameStringTextFormatService = new(_logger, _options, _console, _jsonSerializerOptionService);

        // act
        bool isSuccessful = await gameStringTextFormatService.FormatGameStringText();

        // assert
        isSuccessful.Should().BeTrue();
        _console.Output.Should().Contain("New formatted data file created at");

        string newOutputFile = Path.Combine(outputFileDirectory, inputFileName);
        File.Exists(newOutputFile).Should().BeTrue();

        string newFileContent = File.ReadAllText(newOutputFile);
        string comparedToText = File.ReadAllText(Path.Combine("TestJsonFiles", "GameStringTextFormat", "herodata_97039_enus_rawtext_to_plaintext_rc_rs.json")).ReplaceLineEndings("\n");

        newFileContent.Should().BeEquivalentTo(comparedToText);
    }

    [TestMethod]
    public async Task FormatGameStringText_DataPlaintTextTo_CT_CR_SR_ReturnNewFile()
    {
        // arrange
        string inputFileName = "original_herodata_97039_enus_plaintext.json";
        string outputFileDirectory = Path.Combine(TestConstants.TestDirectory, nameof(FormatGameStringText_DataPlaintTextTo_CT_CR_SR_ReturnNewFile));

        _options.Value.Returns(new GameStringTextFormatOptions()
        {
            GameStringTextType = GameStringTextType.ColoredText,
            GameStringTextHltConstantRemoveMode = GameStringTextHltRemoveMode.Remove,
            GameStringTextHltStyleRemoveMode = GameStringTextHltRemoveMode.Remove,
            FilePath = Path.Combine("TestJsonFiles", "GameStringTextFormat", inputFileName),
            OutputDirectory = outputFileDirectory,
            IsNewFile = true,
            JsonIndent = true,
        });

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        GameStringTextFormatService gameStringTextFormatService = new(_logger, _options, _console, _jsonSerializerOptionService);

        // act
        bool isSuccessful = await gameStringTextFormatService.FormatGameStringText();

        // assert
        isSuccessful.Should().BeTrue();
        _console.Output.Should().Contain("New formatted data file created at");

        string newOutputFile = Path.Combine(outputFileDirectory, inputFileName);
        File.Exists(newOutputFile).Should().BeTrue();

        string newFileContent = File.ReadAllText(newOutputFile);
        string comparedToText = File.ReadAllText(Path.Combine("TestJsonFiles", "GameStringTextFormat", "herodata_97039_enus_plaintext_to_coloredtext.json")).ReplaceLineEndings("\n");

        newFileContent.Should().BeEquivalentTo(comparedToText);
    }

    // original is raw but has no constant or style replace or preserve
    [TestMethod]
    public async Task FormatGameStringText_DataPlaintTextTo_SR_ReturnNewFile()
    {
        // arrange
        string inputFileName = "original_herodata_97039_enus_rawtext.json";
        string outputFileDirectory = Path.Combine(TestConstants.TestDirectory, nameof(FormatGameStringText_DataPlaintTextTo_SR_ReturnNewFile));

        _options.Value.Returns(new GameStringTextFormatOptions()
        {
            GameStringTextType = GameStringTextType.ColoredText,
            GameStringTextHltConstantRemoveMode = GameStringTextHltRemoveMode.RemoveAndUndo,
            GameStringTextHltStyleRemoveMode = GameStringTextHltRemoveMode.Remove,
            FilePath = Path.Combine("TestJsonFiles", "GameStringTextFormat", inputFileName),
            OutputDirectory = outputFileDirectory,
            IsNewFile = true,
            JsonIndent = true,
        });

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        GameStringTextFormatService gameStringTextFormatService = new(_logger, _options, _console, _jsonSerializerOptionService);

        // act
        bool isSuccessful = await gameStringTextFormatService.FormatGameStringText();

        // assert
        isSuccessful.Should().BeTrue();
        _console.Output.Should().Contain("New formatted data file created at");

        string newOutputFile = Path.Combine(outputFileDirectory, inputFileName);
        File.Exists(newOutputFile).Should().BeTrue();

        string newFileContent = File.ReadAllText(newOutputFile);
        string comparedToText = File.ReadAllText(Path.Combine("TestJsonFiles", "GameStringTextFormat", "herodata_97039_enus_rawtext_to_coloredtext.json")).ReplaceLineEndings("\n");

        newFileContent.Should().BeEquivalentTo(comparedToText);
    }

    // self update to self, nothing should change
    [TestMethod]
    public async Task FormatGameStringText_DataPlaintTextTo_PT_CR_SR_RemoveAndUndo_UpdatedFile()
    {
        // arrange
        string inputFileName = "original_herodata_97039_enus_plaintext_self.json";
        string outputFileDirectory = Path.Combine(TestConstants.TestDirectory, nameof(FormatGameStringText_DataPlaintTextTo_PT_CR_SR_RemoveAndUndo_UpdatedFile));

        _options.Value.Returns(new GameStringTextFormatOptions()
        {
            GameStringTextType = GameStringTextType.PlainText,
            GameStringTextHltConstantRemoveMode = GameStringTextHltRemoveMode.RemoveAndUndo,
            GameStringTextHltStyleRemoveMode = GameStringTextHltRemoveMode.RemoveAndUndo,
            FilePath = Path.Combine("TestJsonFiles", "GameStringTextFormat", inputFileName),
            OutputDirectory = outputFileDirectory,
            IsNewFile = false,
            JsonIndent = true,
        });

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        GameStringTextFormatService gameStringTextFormatService = new(_logger, _options, _console, _jsonSerializerOptionService);

        // act
        bool isSuccessful = await gameStringTextFormatService.FormatGameStringText();

        // assert
        isSuccessful.Should().BeTrue();
        _console.Output.Should().Contain("Updated formatted data file at");

        string newOutputFile = Path.Combine(outputFileDirectory, inputFileName);
        File.Exists(newOutputFile).Should().BeTrue();

        string newFileContent = File.ReadAllText(newOutputFile);
        string comparedToText = File.ReadAllText(Path.Combine("TestJsonFiles", "GameStringTextFormat", "original_herodata_97039_enus_plaintext_self.json")).ReplaceLineEndings("\n");

        newFileContent.Should().BeEquivalentTo(comparedToText);
    }

    // self update to self, nothing should change
    [TestMethod]
    public async Task FormatGameStringText_DataPlaintTextTo_PT_CR_SR_None_UpdatedFile()
    {
        // arrange
        string inputFileName = "original_herodata_97039_enus_plaintext_self.json";
        string outputFileDirectory = Path.Combine(TestConstants.TestDirectory, nameof(FormatGameStringText_DataPlaintTextTo_PT_CR_SR_None_UpdatedFile));

        _options.Value.Returns(new GameStringTextFormatOptions()
        {
            GameStringTextType = GameStringTextType.PlainText,
            GameStringTextHltConstantRemoveMode = GameStringTextHltRemoveMode.None,
            GameStringTextHltStyleRemoveMode = GameStringTextHltRemoveMode.None,
            FilePath = Path.Combine("TestJsonFiles", "GameStringTextFormat", inputFileName),
            OutputDirectory = outputFileDirectory,
            IsNewFile = false,
            JsonIndent = true,
        });

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        GameStringTextFormatService gameStringTextFormatService = new(_logger, _options, _console, _jsonSerializerOptionService);

        // act
        bool isSuccessful = await gameStringTextFormatService.FormatGameStringText();

        // assert
        isSuccessful.Should().BeTrue();
        _console.Output.Should().Contain("Updated formatted data file at");

        string newOutputFile = Path.Combine(outputFileDirectory, inputFileName);
        File.Exists(newOutputFile).Should().BeTrue();

        string newFileContent = File.ReadAllText(newOutputFile);
        string comparedToText = File.ReadAllText(Path.Combine("TestJsonFiles", "GameStringTextFormat", "original_herodata_97039_enus_plaintext_self.json")).ReplaceLineEndings("\n");

        newFileContent.Should().BeEquivalentTo(comparedToText);
    }

    [TestMethod]
    public async Task FormatGameStringText_GameStringPlaintTextTo_PT_SR_ReturnNewFile()
    {
        // arrange
        string inputFileName = "original_gamestrings_96477_enus_rawtext.json";
        string outputFileDirectory = Path.Combine(TestConstants.TestDirectory, nameof(FormatGameStringText_GameStringPlaintTextTo_PT_SR_ReturnNewFile));
        _options.Value.Returns(new GameStringTextFormatOptions()
        {
            GameStringTextType = GameStringTextType.PlainText,
            GameStringTextHltConstantRemoveMode = GameStringTextHltRemoveMode.None,
            GameStringTextHltStyleRemoveMode = GameStringTextHltRemoveMode.None,
            FilePath = Path.Combine("TestJsonFiles", "GameStringTextFormat", inputFileName),
            OutputDirectory = outputFileDirectory,
            IsNewFile = true,
            JsonIndent = true,
        });

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        GameStringTextFormatService gameStringTextFormatService = new(_logger, _options, _console, _jsonSerializerOptionService);

        // act
        bool isSuccessful = await gameStringTextFormatService.FormatGameStringText();

        // assert
        isSuccessful.Should().BeTrue();
        _console.Output.Should().Contain("New formatted gamestring file created at");

        string newOutputFile = Path.Combine(outputFileDirectory, inputFileName);
        File.Exists(newOutputFile).Should().BeTrue();

        string newFileContent = File.ReadAllText(newOutputFile);
        string comparedToText = File.ReadAllText(Path.Combine("TestJsonFiles", "GameStringTextFormat", "gamestrings_96477_enus_rawtext_to_plaintext_rc_rs_pc_ps.json")).ReplaceLineEndings("\n");

        newFileContent.Should().BeEquivalentTo(comparedToText);
    }

    // no change in constant/styles
    [TestMethod]
    public async Task FormatGameStringText_GameStringPlaintTextAllFalse_ReturnNewFile()
    {
        // arrange
        string inputFileName = "original_gamestrings_96477_enus_rawtext_all_false.json";
        string outputFileDirectory = Path.Combine(TestConstants.TestDirectory, nameof(FormatGameStringText_GameStringPlaintTextAllFalse_ReturnNewFile));
        _options.Value.Returns(new GameStringTextFormatOptions()
        {
            GameStringTextType = GameStringTextType.PlainText,
            GameStringTextHltConstantRemoveMode = GameStringTextHltRemoveMode.None,
            GameStringTextHltStyleRemoveMode = GameStringTextHltRemoveMode.None,
            FilePath = Path.Combine("TestJsonFiles", "GameStringTextFormat", inputFileName),
            OutputDirectory = outputFileDirectory,
            IsNewFile = true,
            JsonIndent = true,
        });

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        GameStringTextFormatService gameStringTextFormatService = new(_logger, _options, _console, _jsonSerializerOptionService);

        // act
        bool isSuccessful = await gameStringTextFormatService.FormatGameStringText();

        // assert
        isSuccessful.Should().BeTrue();
        _console.Output.Should().Contain("New formatted gamestring file created at");

        string newOutputFile = Path.Combine(outputFileDirectory, inputFileName);
        File.Exists(newOutputFile).Should().BeTrue();

        string newFileContent = File.ReadAllText(newOutputFile);
        string comparedToText = File.ReadAllText(Path.Combine("TestJsonFiles", "GameStringTextFormat", "gamestrings_96477_enus_rawtext_to_plaint_all_false.json")).ReplaceLineEndings("\n");

        newFileContent.Should().BeEquivalentTo(comparedToText);
    }

    [TestMethod]
    public async Task FormatGameStringText_GameStringColoredTextScalingToPlainTextSame_ReturnNewFile()
    {
        // arrange
        string inputFileName = "original_gamestrings_96477_enus_coloredtextscaling_rc.json";
        string outputFileDirectory = Path.Combine(TestConstants.TestDirectory, nameof(FormatGameStringText_GameStringColoredTextScalingToPlainTextSame_ReturnNewFile));
        _options.Value.Returns(new GameStringTextFormatOptions()
        {
            GameStringTextType = GameStringTextType.PlainText,
            GameStringTextHltConstantRemoveMode = GameStringTextHltRemoveMode.None,
            GameStringTextHltStyleRemoveMode = GameStringTextHltRemoveMode.None,
            FilePath = Path.Combine("TestJsonFiles", "GameStringTextFormat", inputFileName),
            OutputDirectory = outputFileDirectory,
            IsNewFile = true,
            JsonIndent = true,
        });

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        GameStringTextFormatService gameStringTextFormatService = new(_logger, _options, _console, _jsonSerializerOptionService);

        // act
        bool isSuccessful = await gameStringTextFormatService.FormatGameStringText();

        // assert
        isSuccessful.Should().BeTrue();
        _console.Output.Should().Contain("New formatted gamestring file created at");

        string newOutputFile = Path.Combine(outputFileDirectory, inputFileName);
        File.Exists(newOutputFile).Should().BeTrue();

        string newFileContent = File.ReadAllText(newOutputFile);
        string comparedToText = File.ReadAllText(Path.Combine("TestJsonFiles", "GameStringTextFormat", "gamestrings_96477_enus_colortextscaling_to_plaintext_same.json")).ReplaceLineEndings("\n");

        newFileContent.Should().BeEquivalentTo(comparedToText);
    }

    [TestMethod]
    public async Task FormatGameStringText_GameStringPlaintTextTo_CTS_ReturnNewFile()
    {
        // arrange
        string inputFileName = "original_gamestrings_96477_enus_rawtext.json";
        string outputFileDirectory = Path.Combine(TestConstants.TestDirectory, nameof(FormatGameStringText_GameStringPlaintTextTo_CTS_ReturnNewFile));

        _options.Value.Returns(new GameStringTextFormatOptions()
        {
            GameStringTextType = GameStringTextType.ColoredTextWithScaling,
            GameStringTextHltConstantRemoveMode = GameStringTextHltRemoveMode.RemoveAndUndo,
            GameStringTextHltStyleRemoveMode = GameStringTextHltRemoveMode.RemoveAndUndo,
            FilePath = Path.Combine("TestJsonFiles", "GameStringTextFormat", inputFileName),
            OutputDirectory = outputFileDirectory,
            IsNewFile = true,
            JsonIndent = true,
        });

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        GameStringTextFormatService gameStringTextFormatService = new(_logger, _options, _console, _jsonSerializerOptionService);

        // act
        bool isSuccessful = await gameStringTextFormatService.FormatGameStringText();

        // assert
        isSuccessful.Should().BeTrue();
        _console.Output.Should().Contain("New formatted gamestring file created at");

        string newOutputFile = Path.Combine(outputFileDirectory, inputFileName);
        File.Exists(newOutputFile).Should().BeTrue();

        string newFileContent = File.ReadAllText(newOutputFile);
        string comparedToText = File.ReadAllText(Path.Combine("TestJsonFiles", "GameStringTextFormat", "gamestrings_96477_enus_rawtext_to_colortextscaling.json")).ReplaceLineEndings("\n");

        newFileContent.Should().BeEquivalentTo(comparedToText);
    }

    // self update to self, nothing should change
    [TestMethod]
    public async Task FormatGameStringText_GameStringPlainTextScalingNewlineTo_PTSN_CR_SR_UpdatedFile()
    {
        // arrange
        string inputFileName = "original_gamestrings_96477_enus_plaintextscalingnewlines_rc_rs_self.json";
        string outputFileDirectory = Path.Combine(TestConstants.TestDirectory, nameof(FormatGameStringText_GameStringPlainTextScalingNewlineTo_PTSN_CR_SR_UpdatedFile));
        _options.Value.Returns(new GameStringTextFormatOptions()
        {
            GameStringTextType = GameStringTextType.PlainTextWithScalingWithNewlines,
            GameStringTextHltConstantRemoveMode = GameStringTextHltRemoveMode.Remove,
            GameStringTextHltStyleRemoveMode = GameStringTextHltRemoveMode.Remove,
            FilePath = Path.Combine("TestJsonFiles", "GameStringTextFormat", inputFileName),
            OutputDirectory = outputFileDirectory,
            IsNewFile = false,
            JsonIndent = true,
        });

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        GameStringTextFormatService gameStringTextFormatService = new(_logger, _options, _console, _jsonSerializerOptionService);

        // act
        bool isSuccessful = await gameStringTextFormatService.FormatGameStringText();

        // assert
        isSuccessful.Should().BeTrue();
        _console.Output.Should().Contain("Updated formatted gamestring file at");

        string newOutputFile = Path.Combine(outputFileDirectory, inputFileName);
        File.Exists(newOutputFile).Should().BeTrue();

        string newFileContent = File.ReadAllText(newOutputFile);
        string comparedToText = File.ReadAllText(Path.Combine("TestJsonFiles", "GameStringTextFormat", "original_gamestrings_96477_enus_plaintextscalingnewlines_rc_rs_self.json")).ReplaceLineEndings("\n");

        newFileContent.Should().BeEquivalentTo(comparedToText);
    }

    [TestMethod]
    [DataRow(GameStringTextType.RawText, false, "Deals <c val=\"#TooltipNumbers\">{{153:scaled(153,0.0400390625):0}}</c><c val=\"#ColorGray\">~~0.04~~</c> damage.<n/>Slows.")]
    [DataRow(GameStringTextType.PlainText, false, "Deals {{153:scaled(153,0.0400390625):0}} damage. Slows.")]
    [DataRow(GameStringTextType.PlainTextWithNewlines, false, "Deals {{153:scaled(153,0.0400390625):0}} damage.<n/>Slows.")]
    [DataRow(GameStringTextType.PlainTextWithScaling, false, "Deals {{153:scaled(153,0.0400390625):0}} (+4% per level) damage. Slows.")]
    [DataRow(GameStringTextType.PlainTextWithScalingWithNewlines, false, "Deals {{153:scaled(153,0.0400390625):0}} (+4% per level) damage.<n/>Slows.")]
    [DataRow(GameStringTextType.ColoredText, false, "Deals <c val=\"#TooltipNumbers\">{{153:scaled(153,0.0400390625):0}}</c> damage.<n/>Slows.")]
    [DataRow(GameStringTextType.ColoredTextWithScaling, false, "Deals <c val=\"#TooltipNumbers\">{{153:scaled(153,0.0400390625):0}}</c><c val=\"#ColorGray\"> (+4% per level)</c> damage.<n/>Slows.")]
    [DataRow(GameStringTextType.RawText, true, "Deals <c val=\"#TooltipNumbers\">153</c><c val=\"#ColorGray\">~~0.04~~</c> damage.<n/>Slows.")]
    [DataRow(GameStringTextType.PlainText, true, "Deals 153 damage. Slows.")]
    [DataRow(GameStringTextType.PlainTextWithNewlines, true, "Deals 153 damage.<n/>Slows.")]
    [DataRow(GameStringTextType.PlainTextWithScaling, true, "Deals 153 (+4% per level) damage. Slows.")]
    [DataRow(GameStringTextType.PlainTextWithScalingWithNewlines, true, "Deals 153 (+4% per level) damage.<n/>Slows.")]
    [DataRow(GameStringTextType.ColoredText, true, "Deals <c val=\"#TooltipNumbers\">153</c> damage.<n/>Slows.")]
    [DataRow(GameStringTextType.ColoredTextWithScaling, true, "Deals <c val=\"#TooltipNumbers\">153</c><c val=\"#ColorGray\"> (+4% per level)</c> damage.<n/>Slows.")]
    public async Task FormatGameStringText_RawTextWithLevelExpression_IsOnlyRemovedWithOption(GameStringTextType gameStringTextType, bool removeLevelExpressions, string expected)
    {
        // arrange
        string testDirectory = Path.Combine(TestConstants.TestDirectory, nameof(FormatGameStringText_RawTextWithLevelExpression_IsOnlyRemovedWithOption), $"{gameStringTextType}_{removeLevelExpressions}");
        string inputFilePath = Path.Combine(testDirectory, "input", "gamestrings.json");
        string outputFileDirectory = Path.Combine(testDirectory, "output");

        Directory.CreateDirectory(Path.GetDirectoryName(inputFilePath)!);
        File.WriteAllText(
            inputFilePath,
            """
            {
              "meta": {
                "heroesVersion": "2.55.15.96477",
                "hdpVersion": "6.0.0",
                "itemsType": "GameStrings",
                "dataTypes": [
                  "HeroData"
                ],
                "gameStringText": {
                  "locale": "ENUS",
                  "textType": "RawText",
                  "hasLevelExpressions": true,
                  "constantVars": {
                    "replaced": false,
                    "preserved": false
                  },
                  "styleVars": {
                    "replaced": false,
                    "preserved": false
                  }
                }
              },
              "items": {
                "ability": {
                  "fullText": {
                    "Id|Button|Q": "Deals <c val=\"#TooltipNumbers\">{{153:scaled(153,0.0400390625):0}}</c><c val=\"#ColorGray\">~~0.04~~</c> damage.<n/>Slows."
                  }
                }
              }
            }
            """);

        _options.Value.Returns(new GameStringTextFormatOptions()
        {
            GameStringTextType = gameStringTextType,
            RemoveLevelExpressions = removeLevelExpressions,
            GameStringTextHltConstantRemoveMode = GameStringTextHltRemoveMode.None,
            GameStringTextHltStyleRemoveMode = GameStringTextHltRemoveMode.None,
            FilePath = inputFilePath,
            OutputDirectory = outputFileDirectory,
            IsNewFile = true,
            JsonIndent = true,
        });

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        GameStringTextFormatService gameStringTextFormatService = new(_logger, _options, _console, _jsonSerializerOptionService);

        // act
        bool isSuccessful = await gameStringTextFormatService.FormatGameStringText();

        // assert
        isSuccessful.Should().BeTrue();
        using JsonDocument jsonDocument = JsonDocument.Parse(File.ReadAllText(Path.Combine(outputFileDirectory, "gamestrings.json")));

        jsonDocument.RootElement.GetProperty("items").GetProperty("ability").GetProperty("fullText").GetProperty("Id|Button|Q").GetString().Should().Be(expected);
        jsonDocument.RootElement.GetProperty("meta").GetProperty("gameStringText").GetProperty("hasLevelExpressions").GetBoolean().Should().Be(!removeLevelExpressions);
    }
}
