using HeroesDataParser.Infrastructure.Commands.PortraitCommands;

namespace HeroesDataParser.Tests.Infrastructure.Commands.PortraitCommands;

[TestClass]
public class PortraitInfoServiceTests
{
    private readonly ILogger<PortraitInfoService> _logger;
    private readonly IOptions<PortraitInfoOptions> _options;
    private readonly TestConsole _console;

    public PortraitInfoServiceTests()
    {
        _logger = Substitute.For<ILogger<PortraitInfoService>>();
        _options = Substitute.For<IOptions<PortraitInfoOptions>>();
        _console = new TestConsole();
    }

    [TestMethod]
    public async Task DisplayInfo_DisplayTextureSheetImageFileNames_Displays()
    {
        // arrange
        _options.Value.Returns(new PortraitInfoOptions()
        {
            RewardPortraitDataFilePath = Path.Combine("TestJsonFiles", "rewardportraitdata_96477_enus.json"),
            ShowTextureSheetsFileNames = true,
        });

        PortraitInfoService portraitInfoService = new(_logger, _options, _console);

        // act
        bool isSuccessful = await portraitInfoService.DisplayInfo();

        // assert
        isSuccessful.Should().BeTrue();
        _console.Output.Should().Contain("There are 44 texture sheet image file names in the reward portrait data json");
        _console.Output.Should().Contain("ui_heroes_portraits_sheet19.png");
        _console.Output.Should().Contain("ui_heroes_portraits_sheet36.png");
        _console.Output.Should().Contain("ui_heroes_portraits_sheet9.png");
    }

    [TestMethod]
    public async Task DisplayInfo_DisplayTextureSheetImageFileNamesWithEmptyRewardData_Displays()
    {
        // arrange
        _options.Value.Returns(new PortraitInfoOptions()
        {
            RewardPortraitDataFilePath = Path.Combine("TestJsonFiles", "rewardportraitdata_96477_enus_empty.json"),
            ShowTextureSheetsFileNames = true,
        });

        PortraitInfoService portraitInfoService = new(_logger, _options, _console);

        // act
        bool isSuccessful = await portraitInfoService.DisplayInfo();

        // assert
        isSuccessful.Should().BeTrue();
        _console.Output.Should().Contain("There are 0 texture sheet image files in the reward portrait data json file");
    }

    [TestMethod]
    public async Task DisplayInfo_DisplayFileNamesWithIconSlot_Displays()
    {
        // arrange
        _options.Value.Returns(new PortraitInfoOptions()
        {
            RewardPortraitDataFilePath = Path.Combine("TestJsonFiles", "rewardportraitdata_96477_enus.json"),
            ShowIconSlotFileNames = 0,
        });

        PortraitInfoService portraitInfoService = new(_logger, _options, _console);

        // act
        bool isSuccessful = await portraitInfoService.DisplayInfo();

        // assert
        isSuccessful.Should().BeTrue();
        _console.Output.Should().Contain("There are 4 texture sheet image file names that do not have the icon slot 0");
        _console.Output.Should().Contain("ui_heroes_portraits_sheet41.png");
        _console.Output.Should().Contain("ui_heroes_portraits_sheet44.png");
        _console.Output.Should().Contain("All the 40 texture sheet image file names that have icon slot 0:");
        _console.Output.Should().Contain("│ Name                     │ Id                      │ Texture Sheet           │");
        _console.Output.Should().Contain("Zergling Stocking");
    }

    [TestMethod]
    public async Task DisplayInfo_DisplayFileNamesWithIconSlotWithEmptyRewardData_Displays()
    {
        // arrange
        _options.Value.Returns(new PortraitInfoOptions()
        {
            RewardPortraitDataFilePath = Path.Combine("TestJsonFiles", "rewardportraitdata_96477_enus_empty.json"),
            ShowIconSlotFileNames = 0,
        });

        PortraitInfoService portraitInfoService = new(_logger, _options, _console);

        // act
        bool isSuccessful = await portraitInfoService.DisplayInfo();

        // assert
        isSuccessful.Should().BeTrue();
        _console.Output.Should().Contain("There are no texture sheet image file names that have icon slot 0");
    }

    [TestMethod]
    public async Task DisplayInfo_DisplayFileNamesWithIconSlotWithLocalizedTextExtractRewardData_DisplaysWarning()
    {
        // arrange
        _options.Value.Returns(new PortraitInfoOptions()
        {
            RewardPortraitDataFilePath = Path.Combine("TestJsonFiles", "rewardportraitdata_96477_enus_empty_lt_extract.json"),
            ShowIconSlotFileNames = 0,
        });

        PortraitInfoService portraitInfoService = new(_logger, _options, _console);

        // act
        bool isSuccessful = await portraitInfoService.DisplayInfo();

        // assert
        isSuccessful.Should().BeTrue();
        _console.Output.Should().Contain("Localized text is set to 'Extract'");
    }

    [TestMethod]
    public async Task DisplayInfo_DisplayPortraitsFromTextureSheetImage_Displays()
    {
        // arrange
        _options.Value.Returns(new PortraitInfoOptions()
        {
            RewardPortraitDataFilePath = Path.Combine("TestJsonFiles", "rewardportraitdata_96477_enus.json"),
            TextureSheetImageName = "ui_heroes_portraits_sheet9.png",
        });

        PortraitInfoService portraitInfoService = new(_logger, _options, _console);

        // act
        bool isSuccessful = await portraitInfoService.DisplayInfo();

        // assert
        isSuccessful.Should().BeTrue();
        _console.Output.Should().Contain("There are 36 images in 'ui_heroes_portraits_sheet9.png'");
        _console.Output.Should().Contain("│ Slot │ Name                         │ Id                                   │");
        _console.Output.Should().Contain("│   35 │ 2016 S3 Team League Portrait │ Season3TeamLeaguePortraitBronze      │");
    }

    [TestMethod]
    public async Task DisplayInfo_DisplayPortraitsFromTextureSheetImageWithNoPortraits_Displays()
    {
        // arrange
        _options.Value.Returns(new PortraitInfoOptions()
        {
            RewardPortraitDataFilePath = Path.Combine("TestJsonFiles", "rewardportraitdata_96477_enus.json"),
            TextureSheetImageName = "other.png",
        });

        PortraitInfoService portraitInfoService = new(_logger, _options, _console);

        // act
        bool isSuccessful = await portraitInfoService.DisplayInfo();

        // assert
        isSuccessful.Should().BeTrue();
        _console.Output.Should().Contain("There are 0 images in 'other.png'");
    }

    // the text is not needed to know which texture sheets have the slot
    [TestMethod]
    public async Task DisplayInfo_DisplayFileNamesWithIconSlotWithLocalizedTextExtract_DisplaysWithoutNames()
    {
        // arrange
        string filePath = CreateFile(nameof(DisplayInfo_DisplayFileNamesWithIconSlotWithLocalizedTextExtract_DisplaysWithoutNames), """
            {
              "meta": { "heroesVersion": "2.57.1.98858", "hdpVersion": "6.0.0", "itemsType": "Data", "dataType": "RewardPortraitData", "localizedText": "Extracted" },
              "items": {
                "IdB": { "iconSlot": 0, "textureSheet": { "image": "sheet2.png", "rows": 6, "columns": 6 } },
                "IdA": { "iconSlot": 0, "textureSheet": { "image": "sheet1.png", "rows": 6, "columns": 6 } },
                "IdC": { "iconSlot": 1, "textureSheet": { "image": "sheet3.png", "rows": 6, "columns": 6 } }
              }
            }
            """);

        _options.Value.Returns(new PortraitInfoOptions()
        {
            RewardPortraitDataFilePath = filePath,
            ShowIconSlotFileNames = 0,
            TextureSheetImageName = "sheet1.png",
        });

        PortraitInfoService portraitInfoService = new(_logger, _options, _console);

        // act
        bool isSuccessful = await portraitInfoService.DisplayInfo();

        // assert
        isSuccessful.Should().BeTrue();
        _console.Output.Should().Contain("There are 1 texture sheet image file names that do not have the icon slot 0");
        _console.Output.Should().Contain("All the 2 texture sheet image file names that have icon slot 0:");
        _console.Output.Should().MatchRegex("(?s)IdA .*sheet1.png.*IdB .*sheet2.png");
        _console.Output.Split("Localized text is set to 'Extract'").Should().HaveCount(2, "the warning is only displayed once");
    }

    [TestMethod]
    [DataRow("not json", "Failed to parse JSON file from")]
    [DataRow("[]", "json-patch apply")]
    [DataRow("{\"meta\":{\"itemsType\":\"GameStrings\"},\"items\":{}}", "Not a RewardPortraitData file:")]
    [DataRow("{\"meta\":{\"itemsType\":\"Data\"},\"items\":{}}", "Not a RewardPortraitData file:")]
    [DataRow("{\"meta\":{\"itemsType\":\"Data\",\"dataType\":\"AnnouncerPackData\"},\"items\":{}}", "Not a RewardPortraitData file:")]
    public async Task DisplayInfo_InvalidFile_ReturnsFalse(string fileText, string expected)
    {
        // arrange
        string filePath = CreateFile(nameof(DisplayInfo_InvalidFile_ReturnsFalse), fileText);

        _options.Value.Returns(new PortraitInfoOptions()
        {
            RewardPortraitDataFilePath = filePath,
            ShowTextureSheetsFileNames = true,
        });

        PortraitInfoService portraitInfoService = new(_logger, _options, _console);

        // act
        bool isSuccessful = await portraitInfoService.DisplayInfo();

        // assert
        isSuccessful.Should().BeFalse();
        _console.Output.Should().Contain(expected).And.Contain(filePath);
    }

    private string CreateFile(string testName, string fileText)
    {
        string directory = Directory.CreateDirectory(Path.Combine(TestConstants.TestDirectory, testName, Guid.NewGuid().ToString())).FullName;
        string filePath = Path.Combine(directory, "rewardportraitdata.json");
        File.WriteAllText(filePath, fileText);

        _console.Profile.Width = 1000; // so the text is not wrapped

        return filePath;
    }
}
