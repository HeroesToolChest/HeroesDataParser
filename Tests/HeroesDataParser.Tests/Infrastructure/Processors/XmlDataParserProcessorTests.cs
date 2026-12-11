using HeroesDataParser.Infrastructure.XmlDataParsers;

namespace HeroesDataParser.Infrastructure.Processors.Tests;

[TestClass]
public class XmlDataParserProcessorTests
{
    private readonly IKeyedServiceProvider _keyedServiceProvider;
    private readonly RootOptions _rootOptions;
    private readonly IDataExtractorService _dataExtractorService;
    private readonly IJsonDataFileWriterProcessor _jsonDataFileWriterProcessor;
    private readonly IImageParserProcessor _imageParserProcessor;
    private readonly IAbilLinkParser _abilLinkParser;

    private readonly XmlDataParserProcessor _processor;

    public XmlDataParserProcessorTests()
    {
        _keyedServiceProvider = Substitute.For<IKeyedServiceProvider>();
        _rootOptions = new RootOptions()
        {
            Localizations = [StormLocale.ENUS, StormLocale.DEDE],
            CurrentLocale = StormLocale.ENUS,
        };
        _dataExtractorService = Substitute.For<IDataExtractorService>();
        _jsonDataFileWriterProcessor = Substitute.For<IJsonDataFileWriterProcessor>();
        _imageParserProcessor = Substitute.For<IImageParserProcessor>();
        _abilLinkParser = Substitute.For<IAbilLinkParser>();

        _keyedServiceProvider.GetService(typeof(IAbilLinkParser)).Returns(_abilLinkParser);

        IOptions<RootOptions> options = Substitute.For<IOptions<RootOptions>>();
        options.Value.Returns(_rootOptions);

        _processor = new XmlDataParserProcessor(
            _keyedServiceProvider,
            options,
            _dataExtractorService,
            _jsonDataFileWriterProcessor,
            _imageParserProcessor);
    }

    [TestMethod]
    public void GetAssociatedExtractDataParsers_ReturnsAllRegisteredOptions()
    {
        // act
        IEnumerable<ExtractDataOptions> result = _processor.GetAssociatedExtractDataParsers();

        // assert
        result.Should().BeEquivalentTo(new[]
        {
            ExtractDataOptions.AbilLink,
            ExtractDataOptions.AnnouncerPack,
            ExtractDataOptions.Banner,
            ExtractDataOptions.Bundle,
            ExtractDataOptions.Boost,
            ExtractDataOptions.Emoticon,
            ExtractDataOptions.EmoticonPack,
            ExtractDataOptions.Hero,
            ExtractDataOptions.LootChest,
            ExtractDataOptions.Mount,
            ExtractDataOptions.MatchAward,
            ExtractDataOptions.PortraitPack,
            ExtractDataOptions.RewardLicense,
            ExtractDataOptions.RewardPortrait,
            ExtractDataOptions.Skin,
            ExtractDataOptions.Spray,
            ExtractDataOptions.TypeDescription,
            ExtractDataOptions.Unit,
            ExtractDataOptions.Veterancy,
            ExtractDataOptions.VoiceLine,
        });
    }

    [TestMethod]
    public void GetAssociatedExtractDataParsers_DoesNotContainSpecificOptions()
    {
        // act
        IEnumerable<ExtractDataOptions> result = _processor.GetAssociatedExtractDataParsers();

        // assert
        result.Should().NotContain([ExtractDataOptions.None, ExtractDataOptions.Map, ExtractDataOptions.All]);
    }

    [TestMethod]
    public void ExecuteDataParser_AnnouncerOption_ExtractsDataAndSavesJsonAndImages()
    {
        // arrange
        SortedDictionary<string, AnnouncerPack> extractedItems = new()
        {
            ["Announcer1"] = new AnnouncerPack("Announcer1"),
        };

        _dataExtractorService.Extract<AnnouncerPack, AnnouncerPackParser>(Arg.Any<AnnouncerPackParser>(), Arg.Any<Map?>())
            .Returns(extractedItems);

        // act
        _processor.ExecuteDataParser(ExtractDataOptions.AnnouncerPack, null);

        // assert
        _dataExtractorService.Received(1).Extract<AnnouncerPack, AnnouncerPackParser>(Arg.Any<AnnouncerPackParser>(), null);

        _jsonDataFileWriterProcessor.Received(1).SaveJsonDataFileWrite(extractedItems, null);
        _imageParserProcessor.Received(1).SaveImages(extractedItems);
    }

    [TestMethod]
    public void ExecuteDataParser_RewardLicenseOption_ExtractsDataAndSavesJsonAndImages()
    {
        // arrange
        SortedDictionary<string, RewardLicense> extractedItems = new()
        {
            ["Reward1"] = new RewardLicense("Reward1") { LicenseId = 12345 },
        };

        _dataExtractorService.Extract<RewardLicense, RewardLicenseParser>(Arg.Any<RewardLicenseParser>(), Arg.Any<Map?>())
            .Returns(extractedItems);

        // act
        _processor.ExecuteDataParser(ExtractDataOptions.RewardLicense, null);

        // assert
        _dataExtractorService.Received(1).Extract<RewardLicense, RewardLicenseParser>(Arg.Any<RewardLicenseParser>(), null);

        _jsonDataFileWriterProcessor.Received(1).SaveJsonDataFileWrite(extractedItems, null);
        _imageParserProcessor.Received(1).SaveImages(extractedItems);
    }

    [TestMethod]
    public void ExecuteDataParser_WithMap_PassesMapToExtractAndSave()
    {
        // arrange
        Map map = new("TestMap");

        SortedDictionary<string, AnnouncerPack> extractedItems = [];

        _dataExtractorService.Extract<AnnouncerPack, AnnouncerPackParser>(Arg.Any<AnnouncerPackParser>(), Arg.Any<Map?>())
            .Returns(extractedItems);

        // act
        _processor.ExecuteDataParser(ExtractDataOptions.AnnouncerPack, map);

        // assert
        _dataExtractorService.Received(1).Extract<AnnouncerPack, AnnouncerPackParser>(Arg.Any<AnnouncerPackParser>(), map);

        _jsonDataFileWriterProcessor.Received(1).SaveJsonDataFileWrite(extractedItems, map);
        _imageParserProcessor.Received(1).SaveImages(extractedItems);
    }

    [TestMethod]
    public void ExecuteDataParser_AbilLinkOption_ExtractsAbilLinksAndSavesJson()
    {
        // arrange
        SortedDictionary<int, string> idsByAbilLink = new()
        {
            [1] = "AttackAbil",
            [10] = "AlarakDiscordStrike",
        };

        _dataExtractorService.ExtractAbilLinks(_abilLinkParser, Arg.Any<Map?>()).Returns(idsByAbilLink);

        // act
        _processor.ExecuteDataParser(ExtractDataOptions.AbilLink, null);

        // assert
        _dataExtractorService.Received(1).ExtractAbilLinks(_abilLinkParser, null);
        _jsonDataFileWriterProcessor.Received(1).SaveAbilLinkDataFileWrite(idsByAbilLink, null);
        _imageParserProcessor.ReceivedCalls().Should().BeEmpty();
    }

    [TestMethod]
    public void ExecuteDataParser_AbilLinkOptionWithMap_PassesMapToExtractAndSave()
    {
        // arrange
        Map map = new("TestMap");

        SortedDictionary<int, string> idsByAbilLink = new()
        {
            [1] = "AttackAbil",
        };

        _dataExtractorService.ExtractAbilLinks(_abilLinkParser, Arg.Any<Map?>()).Returns(idsByAbilLink);

        // act
        _processor.ExecuteDataParser(ExtractDataOptions.AbilLink, map);

        // assert
        _dataExtractorService.Received(1).ExtractAbilLinks(_abilLinkParser, map);
        _jsonDataFileWriterProcessor.Received(1).SaveAbilLinkDataFileWrite(idsByAbilLink, map);
    }

    [TestMethod]
    public void ExecuteDataParser_AbilLinkOptionNotFirstLocale_DoesNotExtract()
    {
        // arrange
        _rootOptions.CurrentLocale = StormLocale.DEDE;

        // act
        _processor.ExecuteDataParser(ExtractDataOptions.AbilLink, null);

        // assert
        _dataExtractorService.DidNotReceiveWithAnyArgs().ExtractAbilLinks(default!, default);
        _jsonDataFileWriterProcessor.DidNotReceiveWithAnyArgs().SaveAbilLinkDataFileWrite(default!, default);
    }

    [TestMethod]
    public void ExecuteDataParser_InvalidOption_ThrowsKeyNotFoundException()
    {
        // act & assert
        Action act = () => _processor.ExecuteDataParser(ExtractDataOptions.None, null);

        act.Should().Throw<KeyNotFoundException>();
    }

    [TestMethod]
    public async Task ExecuteJsonDataFileWriteTasks_DelegatesToJsonDataFileWriterProcessor()
    {
        // arrange
        _jsonDataFileWriterProcessor.ExecuteJsonDataFileWriteTasks().Returns(Task.CompletedTask);

        // act
        await _processor.ExecuteJsonDataFileWriteTasks();

        // assert
        await _jsonDataFileWriterProcessor.Received(1).ExecuteJsonDataFileWriteTasks();
    }
}
