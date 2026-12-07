namespace HeroesDataParser.Infrastructure.XmlDataParsers.Tests;

[TestClass]
public class BannerParserTests
{
    private readonly ILogger<BannerParser> _logger;
    private readonly IOptions<RootOptions> _options;
    private readonly IHeroesStormLoaderService _heroesStormLoaderService;
    private readonly IGameStringTextService _gameStringTextService;

    private readonly HeroesLoader _heroesStormLoader;

    public BannerParserTests()
    {
        _logger = Substitute.For<ILogger<BannerParser>>();
        _options = Substitute.For<IOptions<RootOptions>>();
        _heroesStormLoaderService = Substitute.For<IHeroesStormLoaderService>();
        _gameStringTextService = Substitute.For<IGameStringTextService>();

        _heroesStormLoader = TestHeroesStormLoader.GetArrangedHeroesStormLoader();
        _heroesStormLoaderService.HeroesLoader.Returns(_heroesStormLoader);
    }

    [TestMethod]
    public void Parse_BannerDFEsportsWarChest18RareBallistix_ReturnsBannerData()
    {
        // arrange
        _gameStringTextService.GetGameStringTextFromId("Banner/SortName/BannerDFEsportsWarChestTeam18").Returns(new GameStringText("sort name"));
        _gameStringTextService.GetGameStringTextFromId("Banner/Name/BannerDFEsportsWarChest18RareBallistix").Returns(new GameStringText("name"));
        _gameStringTextService.GetGameStringTextFromId("Banner/Description/BannerDFEsportsWarChestRareEsports").Returns(new GameStringText("description"));

        BannerParser bannerParser = new(_logger, _options, _heroesStormLoaderService, _gameStringTextService);

        // act
        Banner? banner = bannerParser.Parse("BannerDFEsportsWarChest18RareBallistix");

        // assert
        banner.Should().NotBeNull();
        banner.AttributeId.Should().Be("BN9a");
        banner.Category.Should().Be("Default");
        banner.Franchise.Should().BeNull();
        banner.Event.Should().BeNull();
        banner.Rarity.Should().Be(Rarity.Common);
        banner.HyperlinkId.Should().Be("Ballistix2018PhaseOneWarbanner");
        banner.Id.Should().Be("BannerDFEsportsWarChest18RareBallistix");
        banner.IsFreePlay.Should().BeFalse();
        banner.RewardLicenseIds.Should().ContainSingle()
            .And.Contain("BannerDFEsportsWarChest18RareBallistix");
        banner.ReleaseDate.Should().Be(new DateOnly(2018, 5, 22));
        banner.SortName!.RawText.Should().Be("sort name");
        banner.Name!.RawText.Should().Be("name");
        banner.Description!.RawText.Should().Be("description");
    }

    [TestMethod]
    public void Parse_BannerDefault_ReturnsBannerData()
    {
        // arrange
        BannerParser bannerParser = new(_logger, _options, _heroesStormLoaderService, _gameStringTextService);

        // act
        Banner? banner = bannerParser.Parse("BannerDefault");

        // assert
        banner.Should().NotBeNull();
        banner.AttributeId.Should().Be("BN17");
        banner.Category.Should().Be("Default");
        banner.HyperlinkId.Should().Be("NexusBanner");
        banner.Id.Should().Be("BannerDefault");
        banner.IsFreePlay.Should().BeTrue();
        banner.RewardLicenseIds.Should().BeEmpty();
    }
}
