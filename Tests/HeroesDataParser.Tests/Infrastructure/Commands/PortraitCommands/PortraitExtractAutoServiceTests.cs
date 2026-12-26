namespace HeroesDataParser.Infrastructure.Commands.PortraitCommands.Tests;

[TestClass]
public class PortraitExtractAutoServiceTests
{
    private readonly ILogger<PortraitExtractAutoService> _logger;
    private readonly IOptions<PortraitExtractAutoOptions> _options;
    private readonly TestConsole _console;

    public PortraitExtractAutoServiceTests()
    {
        _logger = Substitute.For<ILogger<PortraitExtractAutoService>>();
        _options = Substitute.For<IOptions<PortraitExtractAutoOptions>>();
        _console = new TestConsole();
    }

    [TestMethod]
    public async Task Extract_NoTextureSheets_ReturnsDisplay()
    {
        // arrange
        _options.Value.Returns(new PortraitExtractAutoOptions()
        {
            BattleNetCacheDirectory = "TestJsonFiles",
            XmlConfigFilePath = Path.Combine("TestConfigFiles", "portrait-extract-empty.xml"),
            OutputDirectory = Path.Combine(TestConstants.TestDirectory, nameof(Extract_NoTextureSheets_ReturnsDisplay)),
        });

        PortraitExtractAutoService service = new(_logger, _options, _console);

        // act
        bool isSuccessful = await service.Extract();

        // assert
        isSuccessful.Should().BeFalse();
        _console.Output.Should().Contain("No texture sheets were found to auto-extract in the XML configuration");
    }

    [TestMethod]
    public async Task Extract_TextureSheets_ExtractsPortraits()
    {
        // arrange
        _options.Value.Returns(new PortraitExtractAutoOptions()
        {
            BattleNetCacheDirectory = Path.Combine("TestImages", "PortraitsCache"),
            RewardPortraitDataFilePath = Path.Combine("TestJsonFiles", "rewardportraitdata_96477_enus.json"),
            XmlConfigFilePath = Path.Combine("TestConfigFiles", "portrait-extract-found.xml"),
            OutputDirectory = Path.Combine(TestConstants.TestDirectory, nameof(Extract_TextureSheets_ExtractsPortraits)),
        });

        PortraitExtractAutoService service = new(_logger, _options, _console);

        // act
        bool isSuccessful = await service.Extract();

        // assert
        isSuccessful.Should().BeTrue();
        _console.Output.Should().Contain("There are 1 texture sheets to be found in the cache for auto-extraction");
        _console.Output.Should().Contain("There are 44 texture sheets found in the reward data json file");
        _console.Output.Should().Contain("Extracting portraits from texture sheet...");
        _console.Output.Should().Contain("storm_portrait_abathurepic.png");
        _console.Output.Should().Contain("storm_portrait_zeratulepic.png");
        _console.Output.Should().Contain("36 portrait images extracted to");
        _console.Output.Should().Contain("1 out of 1 texture sheets were found in the cache");
        _console.Output.Should().Contain("auto-extraction xml file (need to be added)");
        _console.Output.Should().Contain("ui_heroes_portraits_sheet9.png");
        _console.Output.Should().Contain("1 out of 1 texture sheets in the auto-extract xml file were up to date");

        Directory.GetFiles(Path.Combine(TestConstants.TestDirectory, nameof(Extract_TextureSheets_ExtractsPortraits)), "*.png").Should().HaveCount(36);
    }

    [TestMethod]
    public async Task Extract_TextureSheetsPartialFind_ExtractsPortraits()
    {
        // arrange
        _options.Value.Returns(new PortraitExtractAutoOptions()
        {
            BattleNetCacheDirectory = Path.Combine("TestImages", "PortraitsCache"),
            RewardPortraitDataFilePath = Path.Combine("TestJsonFiles", "rewardportraitdata_96477_enus.json"),
            XmlConfigFilePath = Path.Combine("TestConfigFiles", "portrait-extract.xml"),
            OutputDirectory = Path.Combine(TestConstants.TestDirectory, nameof(Extract_TextureSheetsPartialFind_ExtractsPortraits)),
        });

        PortraitExtractAutoService service = new(_logger, _options, _console);

        // act
        bool isSuccessful = await service.Extract();

        // assert
        isSuccessful.Should().BeTrue();
        _console.Output.Should().Contain("There are 2 texture sheets to be found in the cache for auto-extraction");
        _console.Output.Should().Contain("There are 44 texture sheets found in the reward data json file");
        _console.Output.Should().Contain("Could not find the file ");
        _console.Output.Should().Contain("Extracting portraits from texture sheet...");
        _console.Output.Should().Contain("storm_portrait_abathurepic.png");
        _console.Output.Should().Contain("storm_portrait_zeratulepic.png");
        _console.Output.Should().Contain("36 portrait images extracted to");
        _console.Output.Should().Contain("Only 1 out of 2 texture sheets were found in the cache");
        _console.Output.Should().Contain("auto-extraction xml file (need to be added)");
        _console.Output.Should().Contain("ui_heroes_portraits_sheet9.png");
        _console.Output.Should().Contain("1 out of 1 texture sheets in the auto-extract xml file were up to date");

        Directory.GetFiles(Path.Combine(TestConstants.TestDirectory, nameof(Extract_TextureSheetsPartialFind_ExtractsPortraits)), "*.png").Should().HaveCount(36);
    }

    [TestMethod]
    public async Task Extract_RewardPortraitsAllFound_ExtractsPortraits()
    {
        // arrange
        _options.Value.Returns(new PortraitExtractAutoOptions()
        {
            BattleNetCacheDirectory = Path.Combine("TestImages", "PortraitsCache"),
            RewardPortraitDataFilePath = Path.Combine("TestJsonFiles", "rewardportraitdata_96477_enus_1.json"),
            XmlConfigFilePath = Path.Combine("TestConfigFiles", "portrait-extract-found.xml"),
            OutputDirectory = Path.Combine(TestConstants.TestDirectory, nameof(Extract_RewardPortraitsAllFound_ExtractsPortraits)),
        });

        PortraitExtractAutoService service = new(_logger, _options, _console);

        // act
        bool isSuccessful = await service.Extract();

        // assert
        isSuccessful.Should().BeTrue();
        _console.Output.Should().Contain("There are 1 texture sheets to be found in the cache for auto-extraction");
        _console.Output.Should().Contain("There are 1 texture sheets found in the reward data json file");
        _console.Output.Should().Contain("Extracting portraits from texture sheet...");
        _console.Output.Should().Contain("ui_heroes_portraits_sheet2.png");
        _console.Output.Should().Contain("storm_portrait_abathurepic.png");
        _console.Output.Should().Contain("1 portrait images extracted to ");
        _console.Output.Should().Contain("1 out of 1 texture sheets were found in the cache");
        _console.Output.Should().Contain("All texture sheets in the reward data json file were found in the cache");
        _console.Output.Should().Contain("1 out of 1 texture sheets in the auto-extract xml file were up to date");

        Directory.GetFiles(Path.Combine(TestConstants.TestDirectory, nameof(Extract_RewardPortraitsAllFound_ExtractsPortraits)), "*.png").Should().ContainSingle();
    }

    [TestMethod]
    public async Task Extract_RewardPortraitsNotUpToDate_AutoExtractFileNotUpToDate()
    {
        // arrange
        _options.Value.Returns(new PortraitExtractAutoOptions()
        {
            BattleNetCacheDirectory = Path.Combine("TestImages", "PortraitsCache"),
            RewardPortraitDataFilePath = Path.Combine("TestJsonFiles", "rewardportraitdata_98025_enus_1.json"),
            XmlConfigFilePath = Path.Combine("TestConfigFiles", "portrait-extract-not-up-to-date.xml"),
            OutputDirectory = Path.Combine(TestConstants.TestDirectory, nameof(Extract_RewardPortraitsNotUpToDate_AutoExtractFileNotUpToDate)),
        });

        PortraitExtractAutoService service = new(_logger, _options, _console);

        // act
        bool isSuccessful = await service.Extract();

        // assert
        isSuccessful.Should().BeFalse();
        _console.Output.Should().Contain("There are 1 texture sheets to be found in the cache for auto-extraction");
        _console.Output.Should().Contain("There are 2 texture sheets found in the reward data json file");
        _console.Output.Should().Contain("Extracting portraits from texture sheet...");
        _console.Output.Should().Contain("ui_heroes_portraits_sheet44.png");
        _console.Output.Should().Contain("Skipping storm_portrait_blizzcon2026giveaway.png because it was not found.");
        _console.Output.Should().Contain("Skipping storm_portrait_blizzcon2026logo.png because it was not found.");
        _console.Output.Should().Contain("0 portrait images extracted to ");
        _console.Output.Should().Contain("Only 0 out of 1 texture sheets in the auto-extract xml file were up to date");
    }

    [TestMethod]
    public async Task Extract_TextureSheetNotInCache_DoesNotDisplayAllFound()
    {
        // arrange
        string directory = CreateDirectory(nameof(Extract_TextureSheetNotInCache_DoesNotDisplayAllFound));

        _options.Value.Returns(new PortraitExtractAutoOptions()
        {
            BattleNetCacheDirectory = directory,
            RewardPortraitDataFilePath = Path.Combine("TestJsonFiles", "rewardportraitdata_96477_enus_1.json"),
            XmlConfigFilePath = Path.Combine("TestConfigFiles", "portrait-extract-found.xml"),
            OutputDirectory = Path.Combine(directory, "output"),
        });

        PortraitExtractAutoService service = new(_logger, _options, _console);

        // act
        bool isSuccessful = await service.Extract();

        // assert
        isSuccessful.Should().BeFalse();
        _console.Output.Should().Contain("Only 0 out of 1 texture sheets were found in the cache");
        _console.Output.Should().NotContain("All texture sheets in the reward data json file were found in the cache");
        _console.Output.Should().NotContain("up to date");
    }

    // the amount of texture sheets is the same in both files, but they are not the same ones
    [TestMethod]
    public async Task Extract_TextureSheetNotInXmlWithSameCount_DisplaysTextureSheet()
    {
        // arrange
        string directory = CreateDirectory(nameof(Extract_TextureSheetNotInXmlWithSameCount_DisplaysTextureSheet));

        _options.Value.Returns(new PortraitExtractAutoOptions()
        {
            BattleNetCacheDirectory = Path.Combine("TestImages", "PortraitsCache"),
            RewardPortraitDataFilePath = Path.Combine("TestJsonFiles", "rewardportraitdata_96477_enus_1.json"),
            XmlConfigFilePath = Path.Combine("TestConfigFiles", "portrait-extract-not-up-to-date.xml"),
            OutputDirectory = Path.Combine(directory, "output"),
        });

        PortraitExtractAutoService service = new(_logger, _options, _console);

        // act
        await service.Extract();

        // assert
        _console.Output.Should().Contain("The following 1 texture sheet(s) are in the reward data json file and not in the auto-extraction xml file (need to be added)");
        _console.Output.Should().Contain("ui_heroes_portraits_sheet2.png");
        _console.Output.Should().NotContain("All texture sheets in the reward data json file were found in the cache");
    }

    [TestMethod]
    [DataRow("not json", "<Portraits><TextureSheet><Image>a.png</Image><File>a</File></TextureSheet></Portraits>", "Failed to parse JSON file from", "data.json")]
    [DataRow("{\"meta\":{\"itemsType\":\"Data\",\"dataType\":\"AnnouncerPackData\"},\"items\":{}}", "<Portraits><TextureSheet><Image>a.png</Image><File>a</File></TextureSheet></Portraits>", "Not a RewardPortraitData file:", "data.json")]
    [DataRow("{}", "<Portraits>", "Failed to parse XML file from", "config.xml")]
    [DataRow("{}", "", "Failed to parse XML file from", "config.xml")]
    public async Task Extract_InvalidFile_ReturnsFalse(string dataText, string xmlText, string expected, string expectedFileName)
    {
        // arrange
        string directory = CreateDirectory(nameof(Extract_InvalidFile_ReturnsFalse));
        string dataFilePath = Path.Combine(directory, "data.json");
        string xmlFilePath = Path.Combine(directory, "config.xml");
        string outputDirectory = Path.Combine(directory, "output");
        File.WriteAllText(dataFilePath, dataText);
        File.WriteAllText(xmlFilePath, xmlText);

        _options.Value.Returns(new PortraitExtractAutoOptions()
        {
            BattleNetCacheDirectory = directory,
            RewardPortraitDataFilePath = dataFilePath,
            XmlConfigFilePath = xmlFilePath,
            OutputDirectory = outputDirectory,
        });

        PortraitExtractAutoService service = new(_logger, _options, _console);

        // act
        bool isSuccessful = await service.Extract();

        // assert
        isSuccessful.Should().BeFalse();
        _console.Output.Should().Contain($"{expected} {Path.Combine(directory, expectedFileName)}");
        Directory.Exists(outputDirectory).Should().BeFalse();
    }

    private string CreateDirectory(string testName)
    {
        _console.Profile.Width = 1000; // so the text is not wrapped

        return Directory.CreateDirectory(Path.Combine(TestConstants.TestDirectory, testName, Guid.NewGuid().ToString())).FullName;
    }
}
