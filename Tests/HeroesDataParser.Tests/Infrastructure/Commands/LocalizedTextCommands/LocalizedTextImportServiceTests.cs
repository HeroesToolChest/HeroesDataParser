namespace HeroesDataParser.Infrastructure.Commands.LocalizedTextCommands.Tests;

[TestClass]
public class LocalizedTextImportServiceTests
{
    private const string ValidDataText = """{"meta":{"heroesVersion":"2.57.1.98858","hdpVersion":"6.0.0","itemsType":"Data","dataType":"VeterancyData","localizedText":"Extracted"},"items":{"Id1":{"combineXP":true}}}""";
    private const string ValidGameStringsText = """{"meta":{"heroesVersion":"2.57.1.98858","hdpVersion":"6.0.0","itemsType":"GameStrings","dataTypes":["VeterancyData"],"gameStringText":{"locale":"DEDE","textType":"RawText"}},"items":{}}""";

    private readonly ILogger<LocalizedTextImportService> _logger;
    private readonly IOptions<LocalizedTextImportOptions> _options;
    private readonly TestConsole _console;
    private readonly IJsonSerializerOptionService _jsonSerializerOptionService;

    public LocalizedTextImportServiceTests()
    {
        _logger = Substitute.For<ILogger<LocalizedTextImportService>>();
        _options = Substitute.For<IOptions<LocalizedTextImportOptions>>();
        _console = new TestConsole();
        _jsonSerializerOptionService = Substitute.For<IJsonSerializerOptionService>();
    }

    [TestMethod]
    public async Task ImportGameStrings_AbilLinkDataFile_DoesNotComplete()
    {
        // arrange
        string outputDirectory = Path.Combine(TestConstants.TestDirectory, nameof(ImportGameStrings_AbilLinkDataFile_DoesNotComplete));

        _options.Value.Returns(new LocalizedTextImportOptions()
        {
            DataFilePath = Path.Combine("TestJsonFiles", "abillinkdata_97407.json"),
            GameStringsFilePath = Path.Combine("TestJsonFiles", "gamestrings_96477_enus.json"),
            OutputDirectory = outputDirectory,
        });

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        LocalizedTextImportService localizedTextImportService = new(_logger, _options, _console, _jsonSerializerOptionService);

        // act
        bool isSuccessful = await localizedTextImportService.ImportGameStrings();

        // assert
        isSuccessful.Should().BeTrue();
        _console.Output.Should().Contain("ability link data");
        File.Exists(Path.Combine(outputDirectory, "abillinkdata_97407.json")).Should().BeFalse();
    }

    [TestMethod]
    [DataRow("not json", ValidGameStringsText, "Failed to parse JSON file from", "data.json")]
    [DataRow("", ValidGameStringsText, "Failed to parse JSON file from", "data.json")]
    [DataRow(ValidDataText, "not json", "Failed to parse JSON file from", "gamestrings.json")]
    [DataRow("[]", ValidGameStringsText, "Not a data file:", "data.json")]
    [DataRow("[]", ValidGameStringsText, "json-patch apply", "data.json")]
    [DataRow("{\"a\":1}", ValidGameStringsText, "Not a data file:", "data.json")]
    [DataRow("{\"meta\":1}", ValidGameStringsText, "Not a data file:", "data.json")]
    [DataRow(ValidGameStringsText, ValidDataText, "Not a data file:", "data.json")] // in the wrong order
    [DataRow(ValidDataText, ValidDataText, "Not a gamestrings file:", "gamestrings.json")]
    [DataRow(ValidDataText, "[]", "json-patch apply", "gamestrings.json")]
    public async Task ImportGameStrings_InvalidFile_ReturnsFalse(string dataText, string gameStringsText, string expected, string expectedFileName)
    {
        // arrange
        string directory = CreateFiles(nameof(ImportGameStrings_InvalidFile_ReturnsFalse), dataText, gameStringsText);

        LocalizedTextImportService localizedTextImportService = new(_logger, _options, _console, _jsonSerializerOptionService);

        // act
        bool isSuccessful = await localizedTextImportService.ImportGameStrings();

        // assert
        isSuccessful.Should().BeFalse();
        _console.Output.Should().Contain(expected);
        _console.Output.Should().Contain(Path.Combine(directory, expectedFileName));
        Directory.Exists(Path.Combine(directory, "output")).Should().BeFalse();
    }

    // the veterancy data has no gamestrings, but is imported the same as the other types
    [TestMethod]
    public async Task ImportGameStrings_VeterancyData_ReturnsNewFile()
    {
        // arrange
        string directory = CreateFiles(nameof(ImportGameStrings_VeterancyData_ReturnsNewFile), ValidDataText, ValidGameStringsText);

        LocalizedTextImportService localizedTextImportService = new(_logger, _options, _console, _jsonSerializerOptionService);

        // act
        bool isSuccessful = await localizedTextImportService.ImportGameStrings();

        // assert
        isSuccessful.Should().BeTrue();

        using JsonDocument jsonDocument = JsonDocument.Parse(File.ReadAllText(Path.Combine(directory, "output", "data.json")));
        JsonElement metaElement = jsonDocument.RootElement.GetProperty("meta");

        metaElement.GetProperty("localizedText").GetString().Should().Be("None");
        metaElement.GetProperty("gameStringText").GetProperty("locale").GetString().Should().Be("DEDE");
        jsonDocument.RootElement.GetProperty("items").GetProperty("Id1").GetProperty("combineXP").GetBoolean().Should().BeTrue();
    }

    [TestMethod]
    [DataRow("\"6.0.0\"", "\"5.0.0\"", "The HDP version of the data file does not match")]
    [DataRow("2.57.1.98858", "2.57.1.98000", "The Heroes of the Storm version of the data file does not match")]
    [DataRow("VeterancyData", "HeroData", "does not contain the data type")]
    [DataRow("\"itemsType\"", "\"mapName\":\"Alterac Pass\",\"itemsType\"", "The map name of the data file does not match")]
    public async Task ImportGameStrings_VeterancyDataMismatched_ReturnsFalse(string oldText, string newText, string expected)
    {
        // arrange
        string directory = CreateFiles(nameof(ImportGameStrings_VeterancyDataMismatched_ReturnsFalse), ValidDataText, ValidGameStringsText.Replace(oldText, newText, StringComparison.Ordinal));

        LocalizedTextImportService localizedTextImportService = new(_logger, _options, _console, _jsonSerializerOptionService);

        // act
        bool isSuccessful = await localizedTextImportService.ImportGameStrings();

        // assert
        isSuccessful.Should().BeFalse();
        _console.Output.Should().Contain(expected);
        Directory.Exists(Path.Combine(directory, "output")).Should().BeFalse();
    }

    [TestMethod]
    public async Task ImportGameStrings_MismatchedHeroesVersion_DoesNotComplete()
    {
        // arrange
        _options.Value.Returns(new LocalizedTextImportOptions()
        {
            DataFilePath = Path.Combine("TestJsonFiles", "bannerdata_95774_empty.json"),
            GameStringsFilePath = Path.Combine("TestJsonFiles", "gamestrings_96477_enus.json"),
            OutputDirectory = TestConstants.TestDirectory,
        });

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        LocalizedTextImportService localizedTextImportService = new(_logger, _options, _console, _jsonSerializerOptionService);

        // act
        bool isSuccessful = await localizedTextImportService.ImportGameStrings();

        // assert
        isSuccessful.Should().BeFalse();
        _console.Output.Should().Contain("The Heroes of the Storm version of the data file does not match the");
    }

    [TestMethod]
    public async Task ImportGameStrings_MismatchedHDPVersion_DoesNotComplete()
    {
        // arrange
        _options.Value.Returns(new LocalizedTextImportOptions()
        {
            DataFilePath = Path.Combine("TestJsonFiles", "bannerdata_95774_emtpy_diff_hdp_version.json"),
            GameStringsFilePath = Path.Combine("TestJsonFiles", "gamestrings_96477_enus.json"),
            OutputDirectory = TestConstants.TestDirectory,
        });

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        LocalizedTextImportService localizedTextImportService = new(_logger, _options, _console, _jsonSerializerOptionService);

        // act
        bool isSuccessful = await localizedTextImportService.ImportGameStrings();

        // assert
        isSuccessful.Should().BeFalse();
        _console.Output.Should().Contain("The HDP version of the data file does not match the version");
    }

    [TestMethod]
    public async Task ImportGameStrings_DataTypeNotInGameStringsFile_DoesNotComplete()
    {
        // arrange
        _options.Value.Returns(new LocalizedTextImportOptions()
        {
            DataFilePath = Path.Combine("TestJsonFiles", "announcerpackdata_96477_enus.json"),
            GameStringsFilePath = Path.Combine("TestJsonFiles", "gamestrings_96477_no_data_types_.json"),
            OutputDirectory = TestConstants.TestDirectory,
        });

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        LocalizedTextImportService localizedTextImportService = new(_logger, _options, _console, _jsonSerializerOptionService);

        // act
        bool isSuccessful = await localizedTextImportService.ImportGameStrings();

        // assert
        isSuccessful.Should().BeFalse();
        _console.Output.Should().Contain("data types in the gamestrings file does not contain the data type");
    }

    [TestMethod]
    public async Task ImportGameStrings_MismatchedMapName_DoesNotComplete()
    {
        // arrange
        _options.Value.Returns(new LocalizedTextImportOptions()
        {
            DataFilePath = Path.Combine("TestJsonFiles", "matchawarddata_96881_enus_boe.json"),
            GameStringsFilePath = Path.Combine("TestJsonFiles", "gamestrings_96881_enus_alterac_pass.json"),
            OutputDirectory = TestConstants.TestDirectory,
        });

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        LocalizedTextImportService localizedTextImportService = new(_logger, _options, _console, _jsonSerializerOptionService);

        // act
        bool isSuccessful = await localizedTextImportService.ImportGameStrings();

        // assert
        isSuccessful.Should().BeFalse();
        _console.Output.Should().Contain("The map name of the data file does not match the map name");
    }

    [TestMethod]
    public async Task ImportGameStrings_HeroesData_ReturnsNewFile()
    {
        // arrange
        _options.Value.Returns(new LocalizedTextImportOptions()
        {
            DataFilePath = Path.Combine("TestJsonFiles", "LocalizedTextImport", "herodata_97039.json"),
            GameStringsFilePath = Path.Combine("TestJsonFiles", "LocalizedTextImport", "gamestrings_97039_enus.json"),
            OutputDirectory = Path.Combine(TestConstants.TestDirectory, nameof(ImportGameStrings_HeroesData_ReturnsNewFile)),
            IsNewFile = true,
            JsonIndent = true,
        });

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        LocalizedTextImportService localizedTextImportService = new(_logger, _options, _console, _jsonSerializerOptionService);

        // act
        bool isSuccessful = await localizedTextImportService.ImportGameStrings();

        // assert
        isSuccessful.Should().BeTrue();
        _console.Output.Should().Contain("New data file created at");

        FileCompare.ShouldBeEqual(_options.Value.OutputFilePath, Path.Combine("TestJsonFiles", "LocalizedTextImport", "herodata_97039_full.json"));
    }

    [TestMethod]
    public async Task ImportGameStrings_EmoticonData_ReturnsNewFile()
    {
        // arrange
        _options.Value.Returns(new LocalizedTextImportOptions()
        {
            DataFilePath = Path.Combine("TestJsonFiles", "LocalizedTextImport", "emoticondata_96881.json"),
            GameStringsFilePath = Path.Combine("TestJsonFiles", "LocalizedTextImport", "gamestrings_96881_enus.json"),
            OutputDirectory = Path.Combine(TestConstants.TestDirectory, nameof(ImportGameStrings_EmoticonData_ReturnsNewFile)),
            IsNewFile = true,
            JsonIndent = true,
        });

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        LocalizedTextImportService localizedTextImportService = new(_logger, _options, _console, _jsonSerializerOptionService);

        // act
        bool isSuccessful = await localizedTextImportService.ImportGameStrings();

        // assert
        isSuccessful.Should().BeTrue();
        _console.Output.Should().Contain("New data file created at");

        File.Exists(_options.Value.OutputFilePath).Should().BeTrue();

        FileCompare.ShouldBeEqual(_options.Value.OutputFilePath, Path.Combine("TestJsonFiles", "LocalizedTextImport", "emoticondata_96881_full.json"));
    }

    [TestMethod]
    public async Task ImportGameStrings_MatchAwardData_ReturnsNewFile()
    {
        // arrange
        _options.Value.Returns(new LocalizedTextImportOptions()
        {
            DataFilePath = Path.Combine("TestJsonFiles", "LocalizedTextImport", "matchawarddata_96881.json"),
            GameStringsFilePath = Path.Combine("TestJsonFiles", "LocalizedTextImport", "gamestrings_96881_enus.json"),
            OutputDirectory = Path.Combine(TestConstants.TestDirectory, nameof(ImportGameStrings_MatchAwardData_ReturnsNewFile)),
            IsNewFile = true,
            JsonIndent = true,
        });

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        LocalizedTextImportService localizedTextImportService = new(_logger, _options, _console, _jsonSerializerOptionService);

        // act
        bool isSuccessful = await localizedTextImportService.ImportGameStrings();

        // assert
        isSuccessful.Should().BeTrue();
        _console.Output.Should().Contain("New data file created at");

        FileCompare.ShouldBeEqual(_options.Value.OutputFilePath, Path.Combine("TestJsonFiles", "LocalizedTextImport", "matchawarddata_96881_full.json"));
    }

    [TestMethod]
    public async Task ImportGameStrings_MatchAwardDataMapBOE_ReturnsNewFile()
    {
        // arrange
        _options.Value.Returns(new LocalizedTextImportOptions()
        {
            DataFilePath = Path.Combine("TestJsonFiles", "LocalizedTextImport", "matchawarddata_96881_boe.json"),
            GameStringsFilePath = Path.Combine("TestJsonFiles", "LocalizedTextImport", "gamestrings_96881_enus_boe.json"),
            OutputDirectory = Path.Combine(TestConstants.TestDirectory, nameof(ImportGameStrings_MatchAwardDataMapBOE_ReturnsNewFile)),
            IsNewFile = true,
            JsonIndent = true,
        });

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        LocalizedTextImportService localizedTextImportService = new(_logger, _options, _console, _jsonSerializerOptionService);

        // act
        bool isSuccessful = await localizedTextImportService.ImportGameStrings();

        // assert
        isSuccessful.Should().BeTrue();
        _console.Output.Should().Contain("New data file created at");

        FileCompare.ShouldBeEqual(_options.Value.OutputFilePath, Path.Combine("TestJsonFiles", "LocalizedTextImport", "matchawarddata_96881_enus_boe_full.json"));
    }

    [TestMethod]
    public async Task ImportGameStrings_MapData_ReturnsNewFile()
    {
        // arrange
        _options.Value.Returns(new LocalizedTextImportOptions()
        {
            DataFilePath = Path.Combine("TestJsonFiles", "LocalizedTextImport", "mapdata_96881.json"),
            GameStringsFilePath = Path.Combine("TestJsonFiles", "LocalizedTextImport", "gamestrings_mapdata_96881_enus.json"),
            OutputDirectory = Path.Combine(TestConstants.TestDirectory, nameof(ImportGameStrings_MapData_ReturnsNewFile)),
            IsNewFile = true,
            JsonIndent = true,
        });

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        LocalizedTextImportService localizedTextImportService = new(_logger, _options, _console, _jsonSerializerOptionService);

        // act
        bool isSuccessful = await localizedTextImportService.ImportGameStrings();

        // assert
        isSuccessful.Should().BeTrue();
        _console.Output.Should().Contain("New data file created at");

        FileCompare.ShouldBeEqual(_options.Value.OutputFilePath, Path.Combine("TestJsonFiles", "LocalizedTextImport", "mapdata_96881_full.json"));
    }

    [TestMethod]
    public async Task ImportGameStrings_MapDataWithNewDEDE_ReturnsNewFile()
    {
        // arrange
        _options.Value.Returns(new LocalizedTextImportOptions()
        {
            DataFilePath = Path.Combine("TestJsonFiles", "LocalizedTextImport", "mapdata_96881_full.json"),
            GameStringsFilePath = Path.Combine("TestJsonFiles", "LocalizedTextImport", "gamestrings_mapdata_96881_dede.json"),
            OutputDirectory = Path.Combine(TestConstants.TestDirectory, nameof(ImportGameStrings_MapDataWithNewDEDE_ReturnsNewFile)),
            IsNewFile = true,
            JsonIndent = true,
        });

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        LocalizedTextImportService localizedTextImportService = new(_logger, _options, _console, _jsonSerializerOptionService);

        // act
        bool isSuccessful = await localizedTextImportService.ImportGameStrings();

        // assert
        isSuccessful.Should().BeTrue();
        _console.Output.Should().Contain("New data file created at");

        FileCompare.ShouldBeEqual(_options.Value.OutputFilePath, Path.Combine("TestJsonFiles", "LocalizedTextImport", "mapdata_96881_dede_full.json"));
    }

    // original is colored with scaling, imported gamestring file is raw text
    [TestMethod]
    public async Task ImportGameStrings_HeroDataColoredTextImportRawText_ReturnsNewFile()
    {
        // arrange
        _options.Value.Returns(new LocalizedTextImportOptions()
        {
            DataFilePath = Path.Combine("TestJsonFiles", "LocalizedTextImport", "herodata_97039_enus_colorwithscaling.json"),
            GameStringsFilePath = Path.Combine("TestJsonFiles", "LocalizedTextImport", "gamestrings_97039_enus.json"),
            OutputDirectory = Path.Combine(TestConstants.TestDirectory, nameof(ImportGameStrings_HeroDataColoredTextImportRawText_ReturnsNewFile)),
            IsNewFile = true,
            JsonIndent = true,
        });

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        LocalizedTextImportService localizedTextImportService = new(_logger, _options, _console, _jsonSerializerOptionService);

        // act
        bool isSuccessful = await localizedTextImportService.ImportGameStrings();

        // assert
        isSuccessful.Should().BeTrue();
        _console.Output.Should().Contain("New data file created at");

        FileCompare.ShouldBeEqual(_options.Value.OutputFilePath, Path.Combine("TestJsonFiles", "LocalizedTextImport", "herodata_97039_full.json"));
    }

    // original is raw text, imported gamestring file is colored with scaling
    [TestMethod]
    public async Task ImportGameStrings_HeroDataRawTextImportColoredTextScaling_ReturnsNewFile()
    {
        // arrange
        _options.Value.Returns(new LocalizedTextImportOptions()
        {
            DataFilePath = Path.Combine("TestJsonFiles", "LocalizedTextImport", "herodata_97039_full.json"),
            GameStringsFilePath = Path.Combine("TestJsonFiles", "LocalizedTextImport", "gamestrings_97039_enus_coloredwithscaling.json"),
            OutputDirectory = Path.Combine(TestConstants.TestDirectory, nameof(ImportGameStrings_HeroDataRawTextImportColoredTextScaling_ReturnsNewFile)),
            IsNewFile = true,
            JsonIndent = true,
        });

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        LocalizedTextImportService localizedTextImportService = new(_logger, _options, _console, _jsonSerializerOptionService);

        // act
        bool isSuccessful = await localizedTextImportService.ImportGameStrings();

        // assert
        isSuccessful.Should().BeTrue();
        _console.Output.Should().Contain("New data file created at");

        FileCompare.ShouldBeEqual(_options.Value.OutputFilePath, Path.Combine("TestJsonFiles", "LocalizedTextImport", "herodata_97039_enus_colorwithscaling.json"));
    }

    [TestMethod]
    public async Task ImportGameStrings_IsNotIndented_ReturnsNewFileAsNotIndented()
    {
        // arrange
        _options.Value.Returns(new LocalizedTextImportOptions()
        {
            DataFilePath = Path.Combine("TestJsonFiles", "LocalizedTextImport", "mapdata_96881.json"),
            GameStringsFilePath = Path.Combine("TestJsonFiles", "LocalizedTextImport", "gamestrings_mapdata_96881_enus.json"),
            OutputDirectory = Path.Combine(TestConstants.TestDirectory, nameof(ImportGameStrings_IsNotIndented_ReturnsNewFileAsNotIndented)),
            IsNewFile = true,
            JsonIndent = false,
        });

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        LocalizedTextImportService localizedTextImportService = new(_logger, _options, _console, _jsonSerializerOptionService);

        // act
        bool isSuccessful = await localizedTextImportService.ImportGameStrings();

        // assert
        isSuccessful.Should().BeTrue();
        _console.Output.Should().Contain("New data file created at");

        FileCompare.ShouldBeEqual(_options.Value.OutputFilePath, Path.Combine("TestJsonFiles", "LocalizedTextImport", "mapdata_96881_enus_full_noindent.json"));
    }

    // just tests the new file, no actually file is updated
    [TestMethod]
    public async Task ImportGameStrings_NotNewFile_FileIsUpdated()
    {
        // arrange
        _options.Value.Returns(new LocalizedTextImportOptions()
        {
            DataFilePath = Path.Combine("TestJsonFiles", "LocalizedTextImport", "mapdata_96881.json"),
            GameStringsFilePath = Path.Combine("TestJsonFiles", "LocalizedTextImport", "gamestrings_mapdata_96881_enus.json"),
            OutputDirectory = Path.Combine(TestConstants.TestDirectory, nameof(ImportGameStrings_NotNewFile_FileIsUpdated)),
            IsNewFile = false,
            JsonIndent = true,
        });

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        LocalizedTextImportService localizedTextImportService = new(_logger, _options, _console, _jsonSerializerOptionService);

        // act
        bool isSuccessful = await localizedTextImportService.ImportGameStrings();

        // assert
        isSuccessful.Should().BeTrue();
        _console.Output.Should().Contain("Updated data file at");

        FileCompare.ShouldBeEqual(_options.Value.OutputFilePath, Path.Combine("TestJsonFiles", "LocalizedTextImport", "mapdata_96881_full.json"));
    }

    // creates the files in their own directory, and selects them in the options
    private string CreateFiles(string testName, string dataText, string gameStringsText)
    {
        string directory = Directory.CreateDirectory(Path.Combine(TestConstants.TestDirectory, testName, Guid.NewGuid().ToString())).FullName;
        string dataFilePath = Path.Combine(directory, "data.json");
        string gameStringsFilePath = Path.Combine(directory, "gamestrings.json");

        File.WriteAllText(dataFilePath, dataText);
        File.WriteAllText(gameStringsFilePath, gameStringsText);

        _console.Profile.Width = 1000; // so the text is not wrapped
        _options.Value.Returns(new LocalizedTextImportOptions()
        {
            DataFilePath = dataFilePath,
            GameStringsFilePath = gameStringsFilePath,
            OutputDirectory = Path.Combine(directory, "output"),
        });

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        return directory;
    }
}
