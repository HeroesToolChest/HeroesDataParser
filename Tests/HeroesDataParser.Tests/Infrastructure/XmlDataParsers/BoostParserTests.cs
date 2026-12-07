namespace HeroesDataParser.Infrastructure.XmlDataParsers.Tests;

[TestClass]
public class BoostParserTests
{
    private readonly ILogger<BoostParser> _logger;
    private readonly IOptions<RootOptions> _options;
    private readonly IHeroesStormLoaderService _heroesStormLoaderService;
    private readonly IGameStringTextService _gameStringTextService;

    private readonly HeroesLoader _heroesStormLoader;

    public BoostParserTests()
    {
        _logger = Substitute.For<ILogger<BoostParser>>();
        _options = Substitute.For<IOptions<RootOptions>>();
        _heroesStormLoaderService = Substitute.For<IHeroesStormLoaderService>();
        _gameStringTextService = Substitute.For<IGameStringTextService>();

        _heroesStormLoader = TestHeroesStormLoader.GetArrangedHeroesStormLoader();
        _heroesStormLoaderService.HeroesLoader.Returns(_heroesStormLoader);
    }

    [TestMethod]
    public void Parse_360DayStimpack_ReturnsBoostData()
    {
        // arrange
        BoostParser boostParser = new(_logger, _options, _heroesStormLoaderService, _gameStringTextService);

        // act
        Boost? boost = boostParser.Parse("360DayStimpack");

        // assert
        boost.Should().NotBeNull();
        boost.Category.Should().BeNull();
        boost.Franchise.Should().BeNull();
        boost.Event.Should().Be("LTO");
        boost.Rarity.Should().BeNull();
        boost.HyperlinkId.Should().Be("360DayStimpack");
        boost.Id.Should().Be("360DayStimpack");
        boost.RewardLicenseIds.Should().BeEmpty();
        boost.ReleaseDate.Should().Be(new DateOnly(2016, 11, 22));
        boost.SortName.Should().BeNull();
        boost.Name.Should().BeNull();
        boost.Description.Should().BeNull();
    }
}
