namespace HeroesDataParser.Infrastructure.XmlDataParsers.Tests;

[TestClass]
public class AbilLinkParserTests
{
    private readonly ILogger<AbilLinkParser> _logger;
    private readonly IHeroesStormLoaderService _heroesStormLoaderService;

    public AbilLinkParserTests()
    {
        _logger = Substitute.For<ILogger<AbilLinkParser>>();
        _heroesStormLoaderService = Substitute.For<IHeroesStormLoaderService>();
    }

    [TestMethod]
    public void DataObjectType_IsAbilLink()
    {
        // arrange
        AbilLinkParser abilLinkParser = new(_logger, _heroesStormLoaderService);

        // act
        string dataObjectType = abilLinkParser.DataObjectType;

        // assert
        dataObjectType.Should().Be("AbilLink");
    }

    [TestMethod]
    public void Parse_OnlyCustomModsLoaded_ReturnsNoAbilLinks()
    {
        // arrange
        // the test data is all loaded as a custom mod, and the custom mods (HDP's own) are left out
        HeroesLoader heroesLoader = TestHeroesStormLoader.GetArrangedHeroesStormLoader();
        _heroesStormLoaderService.HeroesLoader.Returns(heroesLoader);

        heroesLoader.StormCatalog.GetAbilLinkIds(includeCustom: true).Should().NotBeEmpty();

        AbilLinkParser abilLinkParser = new(_logger, _heroesStormLoaderService);

        // act
        SortedDictionary<int, string> idsByAbilLink = abilLinkParser.Parse();

        // assert
        idsByAbilLink.Should().BeEmpty();
    }

    [TestMethod]
    public void GetIdsByAbilLink_IdsInIndexOrder_ReturnsIdsByIndex()
    {
        // arrange
        List<string> ids = ["AttackAbil", "MoveAbil", "AlarakDiscordStrike"];

        // act
        SortedDictionary<int, string> idsByAbilLink = AbilLinkParser.GetIdsByAbilLink(ids);

        // assert
        idsByAbilLink.Keys.Should().Equal(0, 1, 2);
        idsByAbilLink.Values.Should().Equal("AttackAbil", "MoveAbil", "AlarakDiscordStrike");
    }

    [TestMethod]
    public void GetIdsByAbilLink_IndexesWithNoId_AreLeftOut()
    {
        // arrange
        List<string> ids = [string.Empty, "AttackAbil", string.Empty, string.Empty, "SamuroMirrorImage,Execute", "##abil##"];

        // act
        SortedDictionary<int, string> idsByAbilLink = AbilLinkParser.GetIdsByAbilLink(ids);

        // assert
        idsByAbilLink.Keys.Should().Equal(1, 4, 5);
        idsByAbilLink.Values.Should().Equal("AttackAbil", "SamuroMirrorImage,Execute", "##abil##");
    }

    [TestMethod]
    public void GetIdsByAbilLink_NoIds_ReturnsEmpty()
    {
        // act
        SortedDictionary<int, string> idsByAbilLink = AbilLinkParser.GetIdsByAbilLink([]);

        // assert
        idsByAbilLink.Should().BeEmpty();
    }
}
