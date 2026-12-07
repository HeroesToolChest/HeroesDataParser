namespace HeroesDataParser.Infrastructure.XmlDataParsers.Tests;

[TestClass]
public class TypeDescriptionParserTests
{
    private readonly ILogger<TypeDescriptionParser> _logger;
    private readonly IOptions<RootOptions> _options;
    private readonly IHeroesStormLoaderService _heroesStormLoaderService;
    private readonly IGameStringTextService _gameStringTextService;

    private readonly HeroesLoader _heroesStormLoader;

    public TypeDescriptionParserTests()
    {
        _logger = Substitute.For<ILogger<TypeDescriptionParser>>();
        _options = Substitute.For<IOptions<RootOptions>>();
        _heroesStormLoaderService = Substitute.For<IHeroesStormLoaderService>();
        _gameStringTextService = Substitute.For<IGameStringTextService>();

        _heroesStormLoader = TestHeroesStormLoader.GetArrangedHeroesStormLoader();
        _heroesStormLoaderService.HeroesLoader.Returns(_heroesStormLoader);
    }

    [TestMethod]
    public void Parse_LootChestSummer2018Epic_ReturnsLootChestData()
    {
        // arrange
        _gameStringTextService.GetGameStringTextFromId("TypeDescription/Name/LootChestSummer2018Epic").Returns(new GameStringText("name"));

        TypeDescriptionParser typeDescriptionParser = new(_logger, _options, _heroesStormLoaderService, _gameStringTextService);

        // act
        TypeDescription? typeDescription = typeDescriptionParser.Parse("LootChestSummer2018Epic");

        // assert
        typeDescription.Should().NotBeNull();
        typeDescription.Id.Should().Be("LootChestSummer2018Epic");
        typeDescription.Name!.RawText.Should().Be("name");
        typeDescription.IconSlot.Should().Be(37);
        typeDescription.TextureSheet.Columns.Should().Be(5);
        typeDescription.TextureSheet.Rows.Should().Be(12);
        typeDescription.TextureSheet.ImagePath.Should().Be("Assets\\Textures\\storm_ui_heroes_rewardicons_sheet.dds");
        typeDescription.LargeIcon.Should().Be("storm_ui_profile_hero_progression_icon_epicsummerlootchest.png");
        typeDescription.LargeIconPath!.FilePath.Should().Be(Path.Combine("Assets", "Textures", "storm_ui_profile_hero_progression_icon_epicsummerlootchest.dds"));
        typeDescription.RewardIcon.Should().Be("storm_ui_heroes_reward_icon_lootchestsummer2018epic.png");
        typeDescription.RewardIconPath!.FilePath.Should().Be(Path.Combine("Assets", "Textures", "storm_ui_heroes_rewardicons_sheet.dds"));
    }
}
