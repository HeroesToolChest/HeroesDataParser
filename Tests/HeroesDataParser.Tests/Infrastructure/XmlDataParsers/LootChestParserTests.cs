namespace HeroesDataParser.Infrastructure.XmlDataParsers.Tests;

[TestClass]
public class LootChestParserTests
{
    private readonly ILogger<LootChestParser> _logger;
    private readonly IOptions<RootOptions> _options;
    private readonly IHeroesStormLoaderService _heroesStormLoaderService;
    private readonly IGameStringTextService _gameStringTextService;

    private readonly HeroesLoader _heroesStormLoader;

    public LootChestParserTests()
    {
        _logger = Substitute.For<ILogger<LootChestParser>>();
        _options = Substitute.For<IOptions<RootOptions>>();
        _heroesStormLoaderService = Substitute.For<IHeroesStormLoaderService>();
        _gameStringTextService = Substitute.For<IGameStringTextService>();

        _heroesStormLoader = TestHeroesStormLoader.GetArrangedHeroesStormLoader();
        _heroesStormLoaderService.HeroesLoader.Returns(_heroesStormLoader);
    }

    [TestMethod]
    public void Parse_AlarakChest_ReturnsLootChestData()
    {
        // arrange
        _gameStringTextService.GetGameStringTextFromId("LootChest/Name/AlarakChest").Returns(new GameStringText("name"));

        LootChestParser lootChestParser = new(_logger, _options, _heroesStormLoaderService, _gameStringTextService);

        // act
        LootChest? lootChest = lootChestParser.Parse("AlarakChest");

        // assert
        lootChest.Should().NotBeNull();
        lootChest.HyperlinkId.Should().Be("AlarakChest");
        lootChest.Id.Should().Be("AlarakChest");
        lootChest.Description.Should().BeNull();
        lootChest.Event.Should().BeNull();
        lootChest.MaxRerolls.Should().Be(3);
        lootChest.Name!.RawText.Should().Be("name");
        lootChest.Rarity.Should().Be(Rarity.Common);
        lootChest.TypeDescriptionId.Should().Be("LootChestCommon");
    }

    [TestMethod]
    public void Parse_Halloween2018EpicLootChest_ReturnsNullSinceDefault()
    {
        // arrange
        LootChestParser lootChestParser = new(_logger, _options, _heroesStormLoaderService, _gameStringTextService);

        // act
        LootChest? lootChest = lootChestParser.Parse("Halloween2018EpicLootChest");

        // assert
        lootChest.Should().BeNull();
    }

    [TestMethod]
    public void Parse_LootChestHalloween2018Epic_ReturnsLootChestData()
    {
        // arrange
        _gameStringTextService.GetGameStringTextFromId("LootChest/Name/LootChestHalloween2018Epic").Returns(new GameStringText("name"));

        LootChestParser lootChestParser = new(_logger, _options, _heroesStormLoaderService, _gameStringTextService);

        // act
        LootChest? lootChest = lootChestParser.Parse("LootChestHalloween2018Epic");

        // assert
        lootChest.Should().NotBeNull();
        lootChest.HyperlinkId.Should().Be("LootChestHalloween2018Epic");
        lootChest.Id.Should().Be("LootChestHalloween2018Epic");
        lootChest.Description.Should().BeNull();
        lootChest.Event.Should().Be("Halloween18");
        lootChest.MaxRerolls.Should().Be(3);
        lootChest.Name!.RawText.Should().Be("name");
        lootChest.Rarity.Should().Be(Rarity.Epic);
        lootChest.TypeDescriptionId.Should().Be("LootChestHalloween2018Epic");
    }

    [TestMethod]
    public void Parse_TypeDescriptionDoesNotExist_TypeDescriptionIdIsNull()
    {
        // arrange
        LootChestParser lootChestParser = new(_logger, _options, _heroesStormLoaderService, _gameStringTextService);

        // act
        LootChest? lootChest = lootChestParser.Parse("BoostPromoLegendaryChest");

        // assert
        lootChest.Should().NotBeNull();
        lootChest.Rarity.Should().Be(Rarity.Legendary);
        lootChest.TypeDescriptionId.Should().BeNull();
    }
}
