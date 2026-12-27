namespace HeroesDataParser.Infrastructure.XmlDataParsers.Tests;

[TestClass]
public class AnnouncerParserTests
{
    private readonly ILogger<AnnouncerPackParser> _logger;
    private readonly IOptions<RootOptions> _options;
    private readonly IHeroesStormLoaderService _heroesStormLoaderService;
    private readonly IGameStringTextService _gameStringTextService;

    private readonly HeroesLoader _heroesStormLoader;

    public AnnouncerParserTests()
    {
        _logger = Substitute.For<ILogger<AnnouncerPackParser>>();
        _options = Substitute.For<IOptions<RootOptions>>();
        _heroesStormLoaderService = Substitute.For<IHeroesStormLoaderService>();
        _gameStringTextService = Substitute.For<IGameStringTextService>();

        _heroesStormLoader = TestHeroesStormLoader.GetArrangedHeroesStormLoader();
        _heroesStormLoaderService.HeroesLoader.Returns(_heroesStormLoader);
    }

    [TestMethod]
    public void Parse_Adjutant_ReturnsAnnouncerData()
    {
        // arrange
        _gameStringTextService.GetGameStringTextFromId("AnnouncerPack/Description/Adjutant").Returns(new GameStringText("adjustant description"));

        AnnouncerPackParser announcerParser = new(_logger, _options, _heroesStormLoaderService, _gameStringTextService);

        // act
        AnnouncerPack? announcer = announcerParser.Parse("Adjutant");

        // assert
        announcer.Should().NotBeNull();
        announcer.AttributeId.Should().Be("AADJ");
        announcer.Category.Should().Be("Starcraft");
        announcer.Description!.RawText.Should().Be("adjustant description");
        announcer.Gender.Should().Be("Female");
        announcer.HeroId.Should().Be("AI");
        announcer.HyperlinkId.Should().Be("AdjutantAnnouncer");
        announcer.Id.Should().Be("Adjutant");
        announcer.IsFreePlay.Should().BeFalse();
        announcer.RewardLicenseIds.Should().ContainSingle()
            .And.Contain("Adjutant");
        announcer.Rarity.Should().Be(Rarity.Legendary);
        announcer.ReleaseDate.Should().Be(new DateOnly(2018, 3, 27));
        announcer.Image.Should().Be("storm_ui_announcer_adjutant.png");
    }

    [TestMethod]
    public void Parse_NoAnnouncerPack_ReturnsAnnouncerData()
    {
        // arrange
        AnnouncerPackParser announcerParser = new(_logger, _options, _heroesStormLoaderService, _gameStringTextService);

        // act
        AnnouncerPack? announcer = announcerParser.Parse("NoAnnouncerPack");

        // assert
        announcer.Should().NotBeNull();
        announcer.AttributeId.Should().Be("NoAP");
        announcer.Category.Should().Be("Default");
        announcer.HeroId.Should().Be("AI");
        announcer.Id.Should().Be("NoAnnouncerPack");
        announcer.IsFreePlay.Should().BeTrue();
        announcer.RewardLicenseIds.Should().BeEmpty();
    }

    [TestMethod]
    public void Parse_GarroshAHasHeroIdAttribute_ReturnsHeroIdAndHyperlinkId()
    {
        // arrange
        AnnouncerPackParser announcerParser = new(_logger, _options, _heroesStormLoaderService, _gameStringTextService);

        // act
        AnnouncerPack? announcer = announcerParser.Parse("GarroshA");

        // assert
        announcer.Should().NotBeNull();
        announcer.HeroId.Should().Be("Garrosh");
        announcer.HyperlinkId.Should().Be("GarroshAnnouncer");
    }

    [TestMethod]
    public void Parse_CookHasNoHeroIdAttribute_HeroIdAndHyperlinkIdAreNull()
    {
        // arrange
        AnnouncerPackParser announcerParser = new(_logger, _options, _heroesStormLoaderService, _gameStringTextService);

        // act
        AnnouncerPack? announcer = announcerParser.Parse("Cook");

        // assert
        announcer.Should().NotBeNull();
        announcer.AttributeId.Should().Be("COOK");
        announcer.HeroId.Should().BeNull();
        announcer.HyperlinkId.Should().BeNull();
    }
}
