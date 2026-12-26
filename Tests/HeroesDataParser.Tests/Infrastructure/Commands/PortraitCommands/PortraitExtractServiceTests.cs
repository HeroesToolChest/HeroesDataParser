namespace HeroesDataParser.Infrastructure.Commands.PortraitCommands.Tests;

[TestClass]
public class PortraitExtractServiceTests
{
    private readonly ILogger<PortraitExtractService> _logger;
    private readonly IOptions<PortraitExtractOptions> _options;
    private readonly TestConsole _console;

    public PortraitExtractServiceTests()
    {
        _logger = Substitute.For<ILogger<PortraitExtractService>>();
        _options = Substitute.For<IOptions<PortraitExtractOptions>>();
        _console = new TestConsole();
    }

    [TestMethod]
    public async Task DisplayAvailablePortraits_DisplayAvailablePortraits_Displays()
    {
        // arrange
        _options.Value.Returns(new PortraitExtractOptions()
        {
            RewardPortraitDataFilePath = Path.Combine("TestJsonFiles", "rewardportraitdata_96477_enus.json"),
            RewardPortraitTextureSheetImage = "ui_heroes_portraits_sheet5.png",
        });

        PortraitExtractService service = new(_logger, _options, _console);

        // act
        await service.LoadRewardPortraits();
        service.DisplayAvailablePortraits();

        // assert
        _console.Output.Should().Contain("There are 36 images in 'ui_heroes_portraits_sheet5.png'");
        _console.Output.Should().Contain("│ Slot │ Name                              │ Id                                │");
        _console.Output.Should().Contain("35 │ Preseason Team League Portrait");
    }

    [TestMethod]
    public async Task DisplayInfo_DisplayPortraitsFromTextureSheetImageWithNoPortraits_Displays()
    {
        // arrange
        _options.Value.Returns(new PortraitExtractOptions()
        {
            RewardPortraitDataFilePath = Path.Combine("TestJsonFiles", "rewardportraitdata_96477_enus.json"),
            RewardPortraitTextureSheetImage = "other.png",
        });

        PortraitExtractService portraitExtractService = new(_logger, _options, _console);

        // act
        await portraitExtractService.LoadRewardPortraits();
        portraitExtractService.DisplayAvailablePortraits();

        // assert
        _console.Output.Should().Contain("There are 0 images in 'other.png'");
    }

    [TestMethod]
    [DataRow("ui_heroes_portraits_sheet5.png", true)]
    [DataRow("other.png", false)]
    public async Task Extract_DeleteTextureSheet_OnlyDeletedIfPortraitsWereExtracted(string textureSheetImage, bool isExtracted)
    {
        // arrange
        string directory = Path.Combine(TestConstants.TestDirectory, nameof(Extract_DeleteTextureSheet_OnlyDeletedIfPortraitsWereExtracted), $"{isExtracted}");
        Directory.CreateDirectory(directory);

        string textureSheetFilePath = Path.Combine(directory, "sheet.dds");
        File.Copy(Path.Combine("TestImages", "PortraitsCache", "c6c454cfd845c7367d09eb26b9273feb76fefc7344eecadb6932e35ceabba46f.dds"), textureSheetFilePath, true);

        _options.Value.Returns(new PortraitExtractOptions()
        {
            RewardPortraitDataFilePath = Path.Combine("TestJsonFiles", "rewardportraitdata_96477_enus.json"),
            RewardPortraitTextureSheetImage = textureSheetImage,
            CacheTextureSheetImageFilePath = textureSheetFilePath,
            OutputDirectory = directory,
            DeleteTextureSheet = true,
        });

        PortraitExtractService service = new(_logger, _options, _console);

        // act
        await service.LoadRewardPortraits();
        bool isSuccessful = await service.Extract();

        // assert
        isSuccessful.Should().Be(isExtracted);
        File.Exists(textureSheetFilePath).Should().Be(!isExtracted);
        Directory.GetFiles(directory, "*.png").Any().Should().Be(isExtracted);
    }

    [TestMethod]
    [DataRow("not json", "Failed to parse JSON file from")]
    [DataRow("[]", "json-patch apply")]
    [DataRow("{\"meta\":{\"itemsType\":\"Data\",\"dataType\":\"AnnouncerPackData\"},\"items\":{}}", "Not a RewardPortraitData file:")]
    public async Task LoadRewardPortraits_InvalidFile_ReturnsFalse(string fileText, string expected)
    {
        // arrange
        string directory = CreateDirectory(nameof(LoadRewardPortraits_InvalidFile_ReturnsFalse));
        string filePath = Path.Combine(directory, "data.json");
        File.WriteAllText(filePath, fileText);

        _options.Value.Returns(new PortraitExtractOptions()
        {
            RewardPortraitDataFilePath = filePath,
        });

        PortraitExtractService service = new(_logger, _options, _console);

        // act
        bool isLoaded = await service.LoadRewardPortraits();

        // assert
        isLoaded.Should().BeFalse();
        _console.Output.Should().Contain(expected).And.Contain(filePath);
    }

    [TestMethod]
    [DataRow("ui_heroes_portraits_sheet5.png", true)]
    [DataRow("ui_heroes_portraits_sheet5", false)]
    [DataRow("UI_heroes_portraits_sheet5.png", false)]
    [DataRow("[other]", false)]
    public async Task HasTextureSheetImage_TextureSheetImage_DisplaysErrorIfNotFound(string textureSheetImage, bool expected)
    {
        // arrange
        _console.Profile.Width = 1000; // so the text is not wrapped
        _options.Value.Returns(new PortraitExtractOptions()
        {
            RewardPortraitDataFilePath = Path.Combine("TestJsonFiles", "rewardportraitdata_96477_enus.json"),
            RewardPortraitTextureSheetImage = textureSheetImage,
        });

        PortraitExtractService service = new(_logger, _options, _console);

        // act
        await service.LoadRewardPortraits();
        bool isFound = service.HasTextureSheetImage();

        // assert
        isFound.Should().Be(expected);

        if (expected)
            _console.Output.Should().BeEmpty();
        else
            _console.Output.Should().Contain($"The texture sheet image '{textureSheetImage}' is not in the data file").And.Contain("portrait info");
    }

    [TestMethod]
    [DataRow("not_a_dds_file.jpg", "is not a valid texture sheet image file")]
    [DataRow("Storm_UI_Gamemode_MapSelect_Hanamura.png", "is not a valid texture sheet image file")]
    [DataRow("storm_ui_heroes_rewardicons_sheet.dds", "is too small to be the texture sheet, it is 560x1344 instead of 912x912")]
    [DataRow("storm_ui_homescreenbackground_trialgrounds.dds", null)]
    public async Task Extract_TextureSheetFile_ReturnsFalseIfNotUsable(string imageFileName, string? expected)
    {
        // arrange
        string directory = CreateDirectory(nameof(Extract_TextureSheetFile_ReturnsFalseIfNotUsable));
        string imageFilePath = Path.Combine(directory, imageFileName);
        string outputDirectory = Path.Combine(directory, "output");
        File.Copy(Path.Combine("TestImages", imageFileName), imageFilePath);

        _options.Value.Returns(new PortraitExtractOptions()
        {
            RewardPortraitDataFilePath = Path.Combine("TestJsonFiles", "rewardportraitdata_96477_enus.json"),
            RewardPortraitTextureSheetImage = "ui_heroes_portraits_sheet5.png",
            CacheTextureSheetImageFilePath = imageFilePath,
            OutputDirectory = outputDirectory,
            DeleteTextureSheet = true,
        });

        PortraitExtractService service = new(_logger, _options, _console);

        // act
        await service.LoadRewardPortraits();
        bool isSuccessful = await service.Extract();

        // assert
        isSuccessful.Should().Be(expected is null);
        File.Exists(imageFilePath).Should().Be(expected is not null);
        Directory.Exists(outputDirectory).Should().Be(expected is null);

        if (expected is not null)
            _console.Output.Should().Contain($"{imageFilePath} {expected}");
    }

    private string CreateDirectory(string testName)
    {
        _console.Profile.Width = 1000; // so the text is not wrapped

        return Directory.CreateDirectory(Path.Combine(TestConstants.TestDirectory, testName, Guid.NewGuid().ToString())).FullName;
    }
}
