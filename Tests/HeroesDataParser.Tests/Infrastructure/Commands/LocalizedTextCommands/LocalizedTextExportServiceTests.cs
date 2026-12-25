using System.Text.Json.Nodes;

namespace HeroesDataParser.Infrastructure.Commands.LocalizedTextCommands.Tests;

[TestClass]
public class LocalizedTextExportServiceTests
{
    private const string ValidDataText = """{"meta":{"heroesVersion":"2.57.1.98858","hdpVersion":"6.0.0","itemsType":"Data","dataType":"BannerData","localizedText":"None","gameStringText":{"locale":"ENUS","textType":"RawText"}},"items":{"Id1":{"name":"Banner 1"}}}""";
    private const string ValidGameStringsText = """{"meta":{"heroesVersion":"2.57.1.98858","hdpVersion":"6.0.0","itemsType":"GameStrings","dataTypes":["SprayData"],"gameStringText":{"locale":"ENUS","textType":"RawText"}},"items":{"spray":{"name":{"Id2":"Spray 2"}}}}""";

    private readonly ILogger<LocalizedTextExportService> _logger;
    private readonly IOptions<LocalizedTextExportOptions> _options;
    private readonly TestConsole _console;
    private readonly IJsonSerializerOptionService _jsonSerializerOptionService;
    private readonly IGameStringSerializerService _gameStringSerializerService;

    public LocalizedTextExportServiceTests()
    {
        _logger = Substitute.For<ILogger<LocalizedTextExportService>>();
        _options = Substitute.For<IOptions<LocalizedTextExportOptions>>();
        _console = new TestConsole();
        _jsonSerializerOptionService = Substitute.For<IJsonSerializerOptionService>();
        _gameStringSerializerService = new GameStringSerializerService(Substitute.For<ILogger<GameStringSerializerService>>());
    }

    [TestMethod]
    public async Task ExportGameStrings_AbilLinkDataFile_DoesNotComplete()
    {
        // arrange
        string outputDirectory = Path.Combine(TestConstants.TestDirectory, nameof(ExportGameStrings_AbilLinkDataFile_DoesNotComplete));

        _options.Value.Returns(new LocalizedTextExportOptions()
        {
            DataFilePath = Path.Combine("TestJsonFiles", "abillinkdata_97407.json"),
            OutputDirectory = outputDirectory,
            JsonIndent = true,
        });

        LocalizedTextExportService localizedTextExportService = new(_logger, _options, _console, _jsonSerializerOptionService, _gameStringSerializerService);

        // act
        bool isSuccessful = await localizedTextExportService.ExportGameStrings();

        // assert
        isSuccessful.Should().BeTrue();
        _console.Output.Should().Contain("ability link data");
        File.Exists(Path.Combine(outputDirectory, "abillinkdata_97407.json")).Should().BeFalse();
    }

    [TestMethod]
    public async Task ExportGameStrings_AlreadyExtracted_DoesNotComplete()
    {
        // arrange
        _options.Value.Returns(new LocalizedTextExportOptions()
        {
            DataFilePath = Path.Combine("TestJsonFiles", "rewardportraitdata_96477_enus_empty_lt_extract.json"),
            OutputDirectory = TestConstants.TestDirectory,
            JsonIndent = true,
        });

        LocalizedTextExportService localizedTextExportService = new(_logger, _options, _console, _jsonSerializerOptionService, _gameStringSerializerService);

        // act
        bool isSuccessful = await localizedTextExportService.ExportGameStrings();

        // assert
        isSuccessful.Should().BeTrue();
        _console.Output.Should().Contain("The provided data file already has gamestrings extracted");
    }

    [TestMethod]
    public async Task ExportGameStrings_DataFileAlreadyExists_DoesNotComplete()
    {
        // arrange
        _options.Value.Returns(new LocalizedTextExportOptions()
        {
            DataFilePath = Path.Combine("TestJsonFiles", "announcerpackdata_96477_enus.json"),
            OutputDirectory = "TestJsonFiles",
            ExtractType = ExtractType.Extract,
            JsonIndent = true,
            AllowOverwrite = false,
        });

        LocalizedTextExportService localizedTextExportService = new(_logger, _options, _console, _jsonSerializerOptionService, _gameStringSerializerService);

        // act
        bool isSuccessful = await localizedTextExportService.ExportGameStrings();

        // assert
        isSuccessful.Should().BeFalse();
        _console.Output.Should().Contain("Output file already exists");
    }

    // the data file is not changed by copy, so it does not have to be allowed to be overwritten
    [TestMethod]
    public async Task ExportGameStrings_CopyInSameDirectoryNoOverwrite_GameStringsFileCreated()
    {
        // arrange
        string directory = CreateFiles(nameof(ExportGameStrings_CopyInSameDirectoryNoOverwrite_GameStringsFileCreated), ValidDataText, null, ExtractType.Copy);
        _options.Value.OutputDirectory = directory;

        LocalizedTextExportService localizedTextExportService = new(_logger, _options, _console, _jsonSerializerOptionService, _gameStringSerializerService);

        // act
        bool isSuccessful = await localizedTextExportService.ExportGameStrings();

        // assert
        isSuccessful.Should().BeTrue();
        File.ReadAllText(Path.Combine(directory, "data.json")).Should().Be(ValidDataText);
        File.ReadAllText(Path.Combine(directory, "gamestrings_98858_enus.json")).Should().Contain("Banner 1");
    }

    // the same file name as when the files are created by the map extractor
    [TestMethod]
    [DataRow(ExtractType.Copy)]
    [DataRow(ExtractType.Extract)]
    public async Task ExportGameStrings_MapData_GameStringsFileHasMapDataName(ExtractType extractType)
    {
        // arrange
        string directory = CreateFiles(nameof(ExportGameStrings_MapData_GameStringsFileHasMapDataName), ValidDataText.Replace("BannerData", "MapData", StringComparison.Ordinal), null, extractType);

        LocalizedTextExportService localizedTextExportService = new(_logger, _options, _console, _jsonSerializerOptionService, _gameStringSerializerService);

        // act
        bool isSuccessful = await localizedTextExportService.ExportGameStrings();

        // assert
        isSuccessful.Should().BeTrue();
        File.Exists(Path.Combine(directory, "output", "gamestrings_mapdata_98858_enus.json")).Should().BeTrue();
        File.Exists(Path.Combine(directory, "output", "gamestrings_98858_enus.json")).Should().BeFalse();
    }

    [TestMethod]
    [DataRow("not json", null, "Failed to parse JSON file from", "data.json")]
    [DataRow("[]", null, "json-patch apply", "data.json")]
    [DataRow(ValidGameStringsText, null, "Not a data file:", "data.json")]
    [DataRow(ValidDataText, "not json", "Failed to parse JSON file from", "gamestrings.json")]
    [DataRow(ValidDataText, "[]", "json-patch apply", "gamestrings.json")]
    [DataRow(ValidDataText, ValidDataText, "Not a gamestrings file:", "gamestrings.json")]
    public async Task ExportGameStrings_InvalidFile_ReturnsFalse(string dataText, string? gameStringsText, string expected, string expectedFileName)
    {
        // arrange
        string directory = CreateFiles(nameof(ExportGameStrings_InvalidFile_ReturnsFalse), dataText, gameStringsText, ExtractType.Extract);

        LocalizedTextExportService localizedTextExportService = new(_logger, _options, _console, _jsonSerializerOptionService, _gameStringSerializerService);

        // act
        bool isSuccessful = await localizedTextExportService.ExportGameStrings();

        // assert
        isSuccessful.Should().BeFalse();
        _console.Output.Should().Contain(expected);
        _console.Output.Should().Contain(Path.Combine(directory, expectedFileName));
        Directory.Exists(Path.Combine(directory, "output")).Should().BeFalse();
    }

    [TestMethod]
    [DataRow(ExtractType.Copy)]
    [DataRow(ExtractType.Extract)]
    public async Task ExportGameStrings_NoGameStringTextPropertyWithNewGameStringsFile_ReturnsFalse(ExtractType extractType)
    {
        // arrange
        string directory = CreateFiles(nameof(ExportGameStrings_NoGameStringTextPropertyWithNewGameStringsFile_ReturnsFalse), ValidDataText.Replace(",\"gameStringText\":{\"locale\":\"ENUS\",\"textType\":\"RawText\"}", string.Empty, StringComparison.Ordinal), null, extractType);

        LocalizedTextExportService localizedTextExportService = new(_logger, _options, _console, _jsonSerializerOptionService, _gameStringSerializerService);

        // act
        bool isSuccessful = await localizedTextExportService.ExportGameStrings();

        // assert
        isSuccessful.Should().BeFalse();
        _console.Output.Should().Contain("'gameStringText' properties is missing");
        Directory.Exists(Path.Combine(directory, "output")).Should().BeFalse();
    }

    [TestMethod]
    public async Task ExportGameStrings_GameStringFileAlreadyExists_DoesNotComplete()
    {
        // arrange
        _options.Value.Returns(new LocalizedTextExportOptions()
        {
            DataFilePath = Path.Combine("TestJsonFiles", "announcerpackdata_96477_enus.json"),
            OutputDirectory = Path.Combine(TestConstants.TestDirectory, nameof(ExportGameStrings_GameStringFileAlreadyExists_DoesNotComplete)),
            JsonIndent = true,
            AllowOverwrite = false,
        });

        Directory.CreateDirectory(_options.Value.OutputDirectory);
        File.Copy(Path.Combine("TestJsonFiles", "LocalizedTextExport", "gamestrings_96477_enus_ann.json"), Path.Combine(_options.Value.OutputDirectory, "gamestrings_96477_enus.json"));

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        LocalizedTextExportService localizedTextExportService = new(_logger, _options, _console, _jsonSerializerOptionService, _gameStringSerializerService);

        // act
        bool isSuccessful = await localizedTextExportService.ExportGameStrings();

        // assert
        isSuccessful.Should().BeFalse();
        _console.Output.Should().Contain("Output file already exists");
    }

    [TestMethod]
    public async Task ExportGameStrings_ProvidedGameStringFileAlreadyExists_DoesNotComplete()
    {
        // arrange
        _options.Value.Returns(new LocalizedTextExportOptions()
        {
            DataFilePath = Path.Combine("TestJsonFiles", "announcerpackdata_96477_enus.json"),
            GameStringFilePath = Path.Combine("TestJsonFiles", "LocalizedTextExport", "gamestrings_96477_enus_ann.json"),
            OutputDirectory = Path.Combine(TestConstants.TestDirectory, nameof(ExportGameStrings_ProvidedGameStringFileAlreadyExists_DoesNotComplete)),
            JsonIndent = true,
            AllowOverwrite = false,
        });

        Directory.CreateDirectory(_options.Value.OutputDirectory);
        File.Copy(Path.Combine("TestJsonFiles", "LocalizedTextExport", "gamestrings_96477_enus_ann.json"), Path.Combine(_options.Value.OutputDirectory, "gamestrings_96477_enus_ann.json"));

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        LocalizedTextExportService localizedTextExportService = new(_logger, _options, _console, _jsonSerializerOptionService, _gameStringSerializerService);

        // act
        bool isSuccessful = await localizedTextExportService.ExportGameStrings();

        // assert
        isSuccessful.Should().BeFalse();
        _console.Output.Should().Contain("Output file already exists");
    }

    [TestMethod]
    public async Task ExportGameStrings_MismatchHdpVersion_DoesNotComplete()
    {
        // arrange
        _options.Value.Returns(new LocalizedTextExportOptions()
        {
            DataFilePath = Path.Combine("TestJsonFiles", "bannerdata_95774_emtpy_diff_hdp_version.json"),
            GameStringFilePath = Path.Combine("TestJsonFiles", "LocalizedTextExport", "gamestrings_96881_enus_ann_hero.json"),
            OutputDirectory = Path.Combine(TestConstants.TestDirectory, nameof(ExportGameStrings_MismatchHdpVersion_DoesNotComplete)),
            ExtractType = ExtractType.Extract,
            JsonIndent = true,
        });

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        LocalizedTextExportService localizedTextExportService = new(_logger, _options, _console, _jsonSerializerOptionService, _gameStringSerializerService);

        // act
        bool isSuccessful = await localizedTextExportService.ExportGameStrings();

        // assert
        isSuccessful.Should().BeFalse();
        _console.Output.Should().Contain("The HDP version of the data file does not match");
    }

    [TestMethod]
    public async Task ExportGameStrings_MismatchHeroesVersion_DoesNotComplete()
    {
        // arrange
        _options.Value.Returns(new LocalizedTextExportOptions()
        {
            DataFilePath = Path.Combine("TestJsonFiles", "announcerpackdata_96477_enus.json"),
            GameStringFilePath = Path.Combine("TestJsonFiles", "LocalizedTextExport", "gamestrings_96881_enus_ann_hero.json"),
            OutputDirectory = Path.Combine(TestConstants.TestDirectory, nameof(ExportGameStrings_MismatchHeroesVersion_DoesNotComplete)),
            ExtractType = ExtractType.Extract,
            JsonIndent = true,
        });

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        LocalizedTextExportService localizedTextExportService = new(_logger, _options, _console, _jsonSerializerOptionService, _gameStringSerializerService);

        // act
        bool isSuccessful = await localizedTextExportService.ExportGameStrings();

        // assert
        isSuccessful.Should().BeFalse();
        _console.Output.Should().Contain("The Heroes of the Storm version of the data file does not match");
    }

    [TestMethod]
    public async Task ExportGameStrings_GameStringsFileAlreadyContainsDataType_DoesNotComplete()
    {
        // arrange
        _options.Value.Returns(new LocalizedTextExportOptions()
        {
            DataFilePath = Path.Combine("TestJsonFiles", "announcerpackdata_96881_enus.json"),
            GameStringFilePath = Path.Combine("TestJsonFiles", "LocalizedTextExport", "gamestrings_96881_enus_alterac_pass.json"),
            OutputDirectory = Path.Combine(TestConstants.TestDirectory, nameof(ExportGameStrings_GameStringsFileAlreadyContainsDataType_DoesNotComplete)),
            ExtractType = ExtractType.Extract,
            JsonIndent = true,
        });

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        LocalizedTextExportService localizedTextExportService = new(_logger, _options, _console, _jsonSerializerOptionService, _gameStringSerializerService);

        // act
        bool isSuccessful = await localizedTextExportService.ExportGameStrings();

        // assert
        isSuccessful.Should().BeFalse();
        _console.Output.Should().Contain("The gamestrings file already contains the data type");
    }

    [TestMethod]
    public async Task ExportGameStrings_NoMapNameInData_DoesNotComplete()
    {
        // arrange
        _options.Value.Returns(new LocalizedTextExportOptions()
        {
            DataFilePath = Path.Combine("TestJsonFiles", "spraydata_96881_enus.json"),
            GameStringFilePath = Path.Combine("TestJsonFiles", "LocalizedTextExport", "gamestrings_96881_enus_alterac_pass.json"),
            OutputDirectory = Path.Combine(TestConstants.TestDirectory, nameof(ExportGameStrings_NoMapNameInData_DoesNotComplete)),
            ExtractType = ExtractType.Extract,
            JsonIndent = true,
        });

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        LocalizedTextExportService localizedTextExportService = new(_logger, _options, _console, _jsonSerializerOptionService, _gameStringSerializerService);

        // act
        bool isSuccessful = await localizedTextExportService.ExportGameStrings();

        // assert
        isSuccessful.Should().BeFalse();
        _console.Output.Should().Contain("The map name of the data file does not match");
    }

    [TestMethod]
    public async Task ExportGameStrings_NoMapNameInGameStrings_DoesNotComplete()
    {
        // arrange
        _options.Value.Returns(new LocalizedTextExportOptions()
        {
            DataFilePath = Path.Combine("TestJsonFiles", "LocalizedTextExport", "matchawarddata_96881_enus_alterac_pass.json"),
            GameStringFilePath = Path.Combine("TestJsonFiles", "LocalizedTextExport", "gamestrings_96881_enus_ann_hero.json"),
            OutputDirectory = Path.Combine(TestConstants.TestDirectory, nameof(ExportGameStrings_NoMapNameInGameStrings_DoesNotComplete)),
            ExtractType = ExtractType.Extract,
            JsonIndent = true,
        });

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        LocalizedTextExportService localizedTextExportService = new(_logger, _options, _console, _jsonSerializerOptionService, _gameStringSerializerService);

        // act
        bool isSuccessful = await localizedTextExportService.ExportGameStrings();

        // assert
        isSuccessful.Should().BeFalse();
        _console.Output.Should().Contain("The map name of the data file does not match");
    }

    [TestMethod]
    public async Task ExportGameStrings_MismatchedMapNames_DoesNotComplete()
    {
        // arrange
        _options.Value.Returns(new LocalizedTextExportOptions()
        {
            DataFilePath = Path.Combine("TestJsonFiles", "LocalizedTextExport", "spraydata_96881_enus_alterac_pass.json"),
            GameStringFilePath = Path.Combine("TestJsonFiles", "LocalizedTextExport", "gamestrings_96881_enus_boe.json"),
            OutputDirectory = Path.Combine(TestConstants.TestDirectory, nameof(ExportGameStrings_MismatchedMapNames_DoesNotComplete)),
            ExtractType = ExtractType.Extract,
            JsonIndent = true,
        });

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        LocalizedTextExportService localizedTextExportService = new(_logger, _options, _console, _jsonSerializerOptionService, _gameStringSerializerService);

        // act
        bool isSuccessful = await localizedTextExportService.ExportGameStrings();

        // assert
        isSuccessful.Should().BeFalse();
        _console.Output.Should().Contain("The map name of the data file does not match");
    }

    [TestMethod]
    public async Task ExportGameStrings_DataHasNoGamestringTextProperties_DoesNotComplete()
    {
        // arrange
        _options.Value.Returns(new LocalizedTextExportOptions()
        {
            DataFilePath = Path.Combine("TestJsonFiles", "LocalizedTextExport", "spraydata_96881_enus_alterac_pass_no_gst.json"),
            GameStringFilePath = Path.Combine("TestJsonFiles", "LocalizedTextExport", "gamestrings_96881_enus_boe.json"),
            OutputDirectory = Path.Combine(TestConstants.TestDirectory, nameof(ExportGameStrings_DataHasNoGamestringTextProperties_DoesNotComplete)),
            ExtractType = ExtractType.Extract,
            JsonIndent = true,
        });

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        LocalizedTextExportService localizedTextExportService = new(_logger, _options, _console, _jsonSerializerOptionService, _gameStringSerializerService);

        // act
        bool isSuccessful = await localizedTextExportService.ExportGameStrings();

        // assert
        isSuccessful.Should().BeFalse();
        _console.Output.Should().Contain("'gameStringText' properties is missing");
    }

    [TestMethod]
    public async Task ExportGameStrings_GameStringsTextPropertiesDoNotMatch_DoesNotComplete()
    {
        // arrange
        _options.Value.Returns(new LocalizedTextExportOptions()
        {
            DataFilePath = Path.Combine("TestJsonFiles", "LocalizedTextExport", "spraydata_96881_enus_all_true.json"),
            GameStringFilePath = Path.Combine("TestJsonFiles", "LocalizedTextExport", "gamestrings_96881_enus_ann_hero.json"),
            OutputDirectory = Path.Combine(TestConstants.TestDirectory, nameof(ExportGameStrings_GameStringsTextPropertiesDoNotMatch_DoesNotComplete)),
            ExtractType = ExtractType.Extract,
            JsonIndent = true,
        });

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        LocalizedTextExportService localizedTextExportService = new(_logger, _options, _console, _jsonSerializerOptionService, _gameStringSerializerService);

        // act
        bool isSuccessful = await localizedTextExportService.ExportGameStrings();

        // assert
        isSuccessful.Should().BeFalse();
        _console.Output.Should().Contain("The 'gameStringText' properties of the data file does not match");
    }

    [TestMethod]
    public async Task ExportGameStrings_ExtractTypeRemove_DataFileCreated()
    {
        // arrange
        _options.Value.Returns(new LocalizedTextExportOptions()
        {
            DataFilePath = Path.Combine("TestJsonFiles", "announcerpackdata_96477_enus.json"),
            OutputDirectory = Path.Combine(TestConstants.TestDirectory, nameof(ExportGameStrings_ExtractTypeRemove_DataFileCreated)),
            ExtractType = ExtractType.Remove,
            JsonIndent = true,
            AllowOverwrite = false,
        });

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        LocalizedTextExportService localizedTextExportService = new(_logger, _options, _console, _jsonSerializerOptionService, _gameStringSerializerService);

        // act
        bool isSuccessful = await localizedTextExportService.ExportGameStrings();

        // assert
        isSuccessful.Should().BeTrue();
        _console.Output.Should().Contain("New data file created");

        FileCompare.ShouldBeEqual(_options.Value.OutputDataFilePath, Path.Combine("TestJsonFiles", "LocalizedTextExport", "announcerpackdata_96477_enus_extracted.json"));
    }

    [TestMethod]
    public async Task ExportGameStrings_ExtractTypeRemoveFileOverwritten_DataFileUpdated()
    {
        // arrange
        _options.Value.Returns(new LocalizedTextExportOptions()
        {
            DataFilePath = Path.Combine("TestJsonFiles", "announcerpackdata_96477_enus.json"),
            OutputDirectory = Path.Combine(TestConstants.TestDirectory, nameof(ExportGameStrings_ExtractTypeRemoveFileOverwritten_DataFileUpdated)),
            ExtractType = ExtractType.Remove,
            JsonIndent = true,
            AllowOverwrite = true,
        });

        Directory.CreateDirectory(_options.Value.OutputDirectory);
        File.Copy(_options.Value.DataFilePath, Path.Combine(_options.Value.OutputDirectory, "announcerpackdata_96477_enus.json"));

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        LocalizedTextExportService localizedTextExportService = new(_logger, _options, _console, _jsonSerializerOptionService, _gameStringSerializerService);

        // act
        bool isSuccessful = await localizedTextExportService.ExportGameStrings();

        // assert
        isSuccessful.Should().BeTrue();
        _console.Output.Should().Contain("Updated data file");

        FileCompare.ShouldBeEqual(_options.Value.OutputDataFilePath, Path.Combine("TestJsonFiles", "LocalizedTextExport", "announcerpackdata_96477_enus_extracted.json"));
    }

    [TestMethod]
    public async Task ExportGameStrings_ExtractTypeExtractWithNewGameStringsFile_DataFileAndGameStringsFileCreated()
    {
        // arrange
        _options.Value.Returns(new LocalizedTextExportOptions()
        {
            DataFilePath = Path.Combine("TestJsonFiles", "announcerpackdata_96477_enus.json"),
            OutputDirectory = Path.Combine(TestConstants.TestDirectory, nameof(ExportGameStrings_ExtractTypeExtractWithNewGameStringsFile_DataFileAndGameStringsFileCreated)),
            ExtractType = ExtractType.Extract,
            JsonIndent = true,
            AllowOverwrite = false,
        });

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        LocalizedTextExportService localizedTextExportService = new(_logger, _options, _console, _jsonSerializerOptionService, _gameStringSerializerService);

        // act
        bool isSuccessful = await localizedTextExportService.ExportGameStrings();

        // assert
        isSuccessful.Should().BeTrue();
        _console.Output.Should().Contain("New data file created");
        _console.Output.Should().Contain("New gamestring file created");

        FileCompare.ShouldBeEqual(_options.Value.OutputDataFilePath, Path.Combine("TestJsonFiles", "LocalizedTextExport", "announcerpackdata_96477_enus_extracted.json"));
        FileCompare.ShouldBeEqual(Path.Combine(_options.Value.OutputDirectory, "gamestrings_96477_enus.json"), Path.Combine("TestJsonFiles", "LocalizedTextExport", "gamestrings_96477_enus_ann.json"));
    }

    [TestMethod]
    public async Task ExportGameStrings_ExtractTypeExtractWithExistingGameStringsFile_DataFileCreatedAndGameStringsFileUpdated()
    {
        // arrange
        _options.Value.Returns(new LocalizedTextExportOptions()
        {
            DataFilePath = Path.Combine("TestJsonFiles", "announcerpackdata_96477_enus.json"),
            OutputDirectory = Path.Combine(TestConstants.TestDirectory, nameof(ExportGameStrings_ExtractTypeExtractWithExistingGameStringsFile_DataFileCreatedAndGameStringsFileUpdated)),
            ExtractType = ExtractType.Extract,
            JsonIndent = true,
            AllowOverwrite = true,
        });

        Directory.CreateDirectory(_options.Value.OutputDirectory);

        File.Copy(Path.Combine("TestJsonFiles", "LocalizedTextExport", "gamestrings_96881_enus_boe.json"), Path.Combine(_options.Value.OutputDirectory, "gamestrings_96477_enus.json"));

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        LocalizedTextExportService localizedTextExportService = new(_logger, _options, _console, _jsonSerializerOptionService, _gameStringSerializerService);

        // act
        bool isSuccessful = await localizedTextExportService.ExportGameStrings();

        // assert
        isSuccessful.Should().BeTrue();
        _console.Output.Should().Contain("New data file created");
        _console.Output.Should().Contain("Updated gamestring file");

        FileCompare.ShouldBeEqual(_options.Value.OutputDataFilePath, Path.Combine("TestJsonFiles", "LocalizedTextExport", "announcerpackdata_96477_enus_extracted.json"));
        FileCompare.ShouldBeEqual(Path.Combine(_options.Value.OutputDirectory, "gamestrings_96477_enus.json"), Path.Combine("TestJsonFiles", "LocalizedTextExport", "gamestrings_96477_enus_ann.json"));
    }

    [TestMethod]
    public async Task ExportGameStrings_CopyWithNoChangesToOriginalDataFile_DataFileNotUpdatedAndGameStringsFileCreated()
    {
        // arrange
        string outputDirectory = Path.Combine(TestConstants.TestDirectory, nameof(ExportGameStrings_CopyWithNoChangesToOriginalDataFile_DataFileNotUpdatedAndGameStringsFileCreated));

        _options.Value.Returns(new LocalizedTextExportOptions()
        {
            DataFilePath = Path.Combine(outputDirectory, "announcerpackdata_96477_enus.json"),
            OutputDirectory = outputDirectory,
            ExtractType = ExtractType.Copy,
            JsonIndent = true,
            AllowOverwrite = true,
        });

        Directory.CreateDirectory(_options.Value.OutputDirectory);

        // copy the input data file to the output directory
        File.Copy(Path.Combine("TestJsonFiles", "announcerpackdata_96477_enus.json"), Path.Combine(_options.Value.OutputDirectory, "announcerpackdata_96477_enus.json"));

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        LocalizedTextExportService localizedTextExportService = new(_logger, _options, _console, _jsonSerializerOptionService, _gameStringSerializerService);

        // act
        bool isSuccessful = await localizedTextExportService.ExportGameStrings();

        // assert
        isSuccessful.Should().BeTrue();
        _console.Output.Should().NotContain("data file");
        _console.Output.Should().Contain("New gamestring file");

        FileCompare.ShouldBeEqual(_options.Value.OutputDataFilePath, Path.Combine("TestJsonFiles", "announcerpackdata_96477_enus.json"));
        FileCompare.ShouldBeEqual(Path.Combine(_options.Value.OutputDirectory, "gamestrings_96477_enus.json"), Path.Combine("TestJsonFiles", "LocalizedTextExport", "gamestrings_96477_enus_ann.json"));
    }

    [TestMethod]
    public async Task ExportGameStrings_UpdateGameStringFileWithExtractedGameStrings_DataFileCreatedAndGameStringsFileUpdated()
    {
        // arrange
        _options.Value.Returns(new LocalizedTextExportOptions()
        {
            DataFilePath = Path.Combine("TestJsonFiles", "LocalizedTextExport", "herodata_97039_enus_plaintext_all_true.json"),
            GameStringFilePath = Path.Combine("TestJsonFiles", "LocalizedTextExport", "gamestrings_97039_enus_plaintext_all_true_ann.json"),
            OutputDirectory = Path.Combine(TestConstants.TestDirectory, nameof(ExportGameStrings_UpdateGameStringFileWithExtractedGameStrings_DataFileCreatedAndGameStringsFileUpdated)),
            ExtractType = ExtractType.Extract,
            JsonIndent = true,
            AllowOverwrite = false,
        });

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        LocalizedTextExportService localizedTextExportService = new(_logger, _options, _console, _jsonSerializerOptionService, _gameStringSerializerService);

        // act
        bool isSuccessful = await localizedTextExportService.ExportGameStrings();

        // assert
        isSuccessful.Should().BeTrue();
        _console.Output.Should().Contain("New data file created");
        _console.Output.Should().Contain("New gamestring file");

        FileCompare.ShouldBeEqual(_options.Value.OutputDataFilePath, Path.Combine("TestJsonFiles", "LocalizedTextExport", "herodata_97039_enus_extracted.json"));
        FileCompare.ShouldBeEqual(Path.Combine(_options.Value.OutputDirectory, "gamestrings_97039_enus_plaintext_all_true_ann.json"), Path.Combine("TestJsonFiles", "LocalizedTextExport", "gamestrings_97039_enus_plaintext_all_true_ann_hero.json"));
    }

    [TestMethod]
    public async Task ExportGameStrings_UpdateGameStringFileWithCopiedGameStrings_GameStringsFileUpdated()
    {
        // arrange
        _options.Value.Returns(new LocalizedTextExportOptions()
        {
            DataFilePath = Path.Combine("TestJsonFiles", "LocalizedTextExport", "herodata_97039_enus_plaintext_all_true.json"),
            GameStringFilePath = Path.Combine("TestJsonFiles", "LocalizedTextExport", "gamestrings_97039_enus_plaintext_all_true_ann.json"),
            OutputDirectory = Path.Combine(TestConstants.TestDirectory, nameof(ExportGameStrings_UpdateGameStringFileWithCopiedGameStrings_GameStringsFileUpdated)),
            ExtractType = ExtractType.Copy,
            JsonIndent = true,
            AllowOverwrite = false,
        });

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        LocalizedTextExportService localizedTextExportService = new(_logger, _options, _console, _jsonSerializerOptionService, _gameStringSerializerService);

        // act
        bool isSuccessful = await localizedTextExportService.ExportGameStrings();

        // assert
        isSuccessful.Should().BeTrue();
        _console.Output.Should().NotContain("data file");
        _console.Output.Should().Contain("New gamestring file");

        FileCompare.ShouldBeEqual(Path.Combine(_options.Value.OutputDirectory, "gamestrings_97039_enus_plaintext_all_true_ann.json"), Path.Combine("TestJsonFiles", "LocalizedTextExport", "gamestrings_97039_enus_plaintext_all_true_ann_hero.json"));
    }

    [TestMethod]
    public async Task ExportGameStrings_HasLevelExpressionsWithNewGameStringsFile_HasLevelExpressionsIsCopied()
    {
        // arrange
        string testDirectory = Path.Combine(TestConstants.TestDirectory, nameof(ExportGameStrings_HasLevelExpressionsWithNewGameStringsFile_HasLevelExpressionsIsCopied));

        _options.Value.Returns(new LocalizedTextExportOptions()
        {
            DataFilePath = CreateDataFileWithLevelExpressions(testDirectory, Path.Combine("TestJsonFiles", "announcerpackdata_96477_enus.json")),
            OutputDirectory = Path.Combine(testDirectory, "output"),
            ExtractType = ExtractType.Extract,
            JsonIndent = true,
            IsNewDataFile = true,
        });

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        LocalizedTextExportService localizedTextExportService = new(_logger, _options, _console, _jsonSerializerOptionService, _gameStringSerializerService);

        // act
        bool isSuccessful = await localizedTextExportService.ExportGameStrings();

        // assert
        isSuccessful.Should().BeTrue();
        using JsonDocument jsonDocument = JsonDocument.Parse(File.ReadAllText(Path.Combine(_options.Value.OutputDirectory, "gamestrings_96477_enus.json")));

        jsonDocument.RootElement.GetProperty("meta").GetProperty("gameStringText").GetProperty("hasLevelExpressions").GetBoolean().Should().BeTrue();
    }

    [TestMethod]
    public async Task ExportGameStrings_OnlyDataFileHasLevelExpressions_DoesNotComplete()
    {
        // arrange
        string testDirectory = Path.Combine(TestConstants.TestDirectory, nameof(ExportGameStrings_OnlyDataFileHasLevelExpressions_DoesNotComplete));

        _options.Value.Returns(new LocalizedTextExportOptions()
        {
            DataFilePath = CreateDataFileWithLevelExpressions(testDirectory, Path.Combine("TestJsonFiles", "LocalizedTextExport", "herodata_97039_enus_plaintext_all_true.json")),
            GameStringFilePath = Path.Combine("TestJsonFiles", "LocalizedTextExport", "gamestrings_97039_enus_plaintext_all_true_ann.json"),
            OutputDirectory = Path.Combine(testDirectory, "output"),
            ExtractType = ExtractType.Extract,
            JsonIndent = true,
        });

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        LocalizedTextExportService localizedTextExportService = new(_logger, _options, _console, _jsonSerializerOptionService, _gameStringSerializerService);

        // act
        bool isSuccessful = await localizedTextExportService.ExportGameStrings();

        // assert
        isSuccessful.Should().BeFalse();
        _console.Output.Should().Contain("The 'gameStringText' properties of the data file does not match");
    }

    // copies the data file and sets hasLevelExpressions to true
    private static string CreateDataFileWithLevelExpressions(string testDirectory, string dataFilePath)
    {
        JsonNode rootNode = JsonNode.Parse(File.ReadAllText(dataFilePath))!;
        rootNode["meta"]!["gameStringText"]!["hasLevelExpressions"] = true;

        string newDataFilePath = Path.Combine(testDirectory, "input", Path.GetFileName(dataFilePath));

        Directory.CreateDirectory(Path.GetDirectoryName(newDataFilePath)!);
        File.WriteAllText(newDataFilePath, rootNode.ToJsonString());

        return newDataFilePath;
    }

    // creates the files in their own directory, and selects them in the options
    private string CreateFiles(string testName, string dataText, string? gameStringsText, ExtractType extractType)
    {
        string directory = Directory.CreateDirectory(Path.Combine(TestConstants.TestDirectory, testName, Guid.NewGuid().ToString())).FullName;
        string dataFilePath = Path.Combine(directory, "data.json");
        string gameStringsFilePath = Path.Combine(directory, "gamestrings.json");

        File.WriteAllText(dataFilePath, dataText);

        if (gameStringsText is not null)
            File.WriteAllText(gameStringsFilePath, gameStringsText);

        _console.Profile.Width = 1000; // so the text is not wrapped
        _options.Value.Returns(new LocalizedTextExportOptions()
        {
            DataFilePath = dataFilePath,
            GameStringFilePath = gameStringsText is null ? null : gameStringsFilePath,
            OutputDirectory = Path.Combine(directory, "output"),
            ExtractType = extractType,
        });

        _jsonSerializerOptionService.GeneralJsonSerializerOptions.Returns(JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions());

        return directory;
    }
}
