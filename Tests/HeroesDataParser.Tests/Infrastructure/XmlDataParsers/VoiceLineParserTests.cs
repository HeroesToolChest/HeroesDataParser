namespace HeroesDataParser.Infrastructure.XmlDataParsers.Tests;

[TestClass]
public class VoiceLineParserTests
{
    private readonly ILogger<VoiceLineParser> _logger;
    private readonly IOptions<RootOptions> _options;
    private readonly IHeroesStormLoaderService _heroesStormLoaderService;
    private readonly IGameStringTextService _gameStringTextService;

    private readonly HeroesLoader _heroesStormLoader;

    public VoiceLineParserTests()
    {
        _logger = Substitute.For<ILogger<VoiceLineParser>>();
        _options = Substitute.For<IOptions<RootOptions>>();
        _heroesStormLoaderService = Substitute.For<IHeroesStormLoaderService>();
        _gameStringTextService = Substitute.For<IGameStringTextService>();

        _heroesStormLoader = TestHeroesStormLoader.GetArrangedHeroesStormLoader();
        _heroesStormLoaderService.HeroesLoader.Returns(_heroesStormLoader);
    }

    [TestMethod]
    public void Parse_AbathurBase_VoiceLine01_ReturnsVoiceLineData()
    {
        // arrange
        _gameStringTextService.GetGameStringTextFromId("VoiceLine/Description/AbathurBase_VoiceLine01").Returns(new GameStringText("aba voiceline1"));

        VoiceLineParser voiceLineParser = new(_logger, _options, _heroesStormLoaderService, _gameStringTextService);

        // act
        VoiceLine? voiceLine = voiceLineParser.Parse("AbathurBase_VoiceLine01");

        // assert
        voiceLine.Should().NotBeNull();
        voiceLine.AttributeId.Should().Be("AB01");
        voiceLine.Category.Should().BeNull();
        voiceLine.Description!.RawText.Should().Be("aba voiceline1");
        voiceLine.HeroId.Should().Be("Abathur");
        voiceLine.HyperlinkId.Should().Be("AbathurVoiceLine01");
        voiceLine.Id.Should().Be("AbathurBase_VoiceLine01");
        voiceLine.IsFreePlay.Should().BeTrue();
        voiceLine.RewardLicenseIds.Should().BeEmpty();
        voiceLine.Rarity.Should().Be(Rarity.Common);
        voiceLine.ReleaseDate.Should().Be(new DateOnly(2014, 3, 13));
        voiceLine.Image.Should().Be("storm_ui_voice_abathur.png");
    }

    [TestMethod]
    public void Parse_AbathurBase_VoiceLine02_ReturnsVoiceLineData()
    {
        // arrange
        VoiceLineParser voiceLineParser = new(_logger, _options, _heroesStormLoaderService, _gameStringTextService);

        // act
        VoiceLine? voiceLine = voiceLineParser.Parse("AbathurBase_VoiceLine02");

        // assert
        voiceLine.Should().NotBeNull();
        voiceLine.AttributeId.Should().Be("AB02");
        voiceLine.HeroId.Should().Be("Abathur");
        voiceLine.HyperlinkId.Should().Be("AbathurVoiceLine02");
        voiceLine.Id.Should().Be("AbathurBase_VoiceLine02");
        voiceLine.IsFreePlay.Should().BeFalse();
        voiceLine.RewardLicenseIds.Should().ContainSingle()
            .And.Contain("AbathurBase_VoiceLine02");
    }

    [TestMethod]
    public void Parse_HeroDifferentFromInheritedHeroIdToken_ReturnsHero()
    {
        // arrange
        VoiceLineParser voiceLineParser = new(_logger, _options, _heroesStormLoaderService, _gameStringTextService);

        // act
        VoiceLine? voiceLine = voiceLineParser.Parse("GreymaneBase_W_VoiceLine01");

        // assert
        voiceLine.Should().NotBeNull();
        voiceLine.AttributeId.Should().Be("GRW1");
        voiceLine.HeroId.Should().Be("GreymaneWorgen");
    }
}
