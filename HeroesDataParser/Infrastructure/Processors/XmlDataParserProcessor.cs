namespace HeroesDataParser.Infrastructure.Processors;

public class XmlDataParserProcessor : IXmlDataParserProcessor
{
    private readonly IServiceProvider _serviceProvider;
    private readonly RootOptions _options;
    private readonly IDataExtractorService _dataExtractorService;
    private readonly IJsonDataFileWriterProcessor _jsonDataFileWriterProcessor;
    private readonly IImageParserProcessor _imageParserProcessor;

    private readonly Dictionary<ExtractDataOptions, Action<Map?>> _elementTypeByExtractDataOption;

    public XmlDataParserProcessor(
        IServiceProvider serviceProvider,
        IOptions<RootOptions> options,
        IDataExtractorService dataExtractorService,
        IJsonDataFileWriterProcessor jsonDataFileWriterProcessor,
        IImageParserProcessor imageParserProcessor)
    {
        _serviceProvider = serviceProvider;
        _options = options.Value;
        _dataExtractorService = dataExtractorService;
        _jsonDataFileWriterProcessor = jsonDataFileWriterProcessor;
        _imageParserProcessor = imageParserProcessor;

        _elementTypeByExtractDataOption = new()
        {
            [ExtractDataOptions.AbilLink] = ExecuteAbilLink,
            [ExtractDataOptions.AnnouncerPack] = Execute<AnnouncerPack, AnnouncerPackParser>,
            [ExtractDataOptions.Banner] = Execute<Banner, BannerParser>,
            [ExtractDataOptions.Bundle] = Execute<Bundle, BundleParser>,
            [ExtractDataOptions.Boost] = Execute<Boost, BoostParser>,
            [ExtractDataOptions.Emoticon] = Execute<Emoticon, EmoticonParser>,
            [ExtractDataOptions.EmoticonPack] = Execute<EmoticonPack, EmoticonPackParser>,
            [ExtractDataOptions.Hero] = Execute<Hero, HeroParser>,
            [ExtractDataOptions.LootChest] = Execute<LootChest, LootChestParser>,
            [ExtractDataOptions.Mount] = Execute<Mount, MountParser>,
            [ExtractDataOptions.MatchAward] = Execute<MatchAward, MatchAwardParser>,
            [ExtractDataOptions.PortraitPack] = Execute<PortraitPack, PortraitPackParser>,
            [ExtractDataOptions.RewardLicense] = Execute<RewardLicense, RewardLicenseParser>,
            [ExtractDataOptions.RewardPortrait] = Execute<RewardPortrait, RewardPortraitParser>,
            [ExtractDataOptions.Skin] = Execute<Skin, SkinParser>,
            [ExtractDataOptions.Spray] = Execute<Spray, SprayParser>,
            [ExtractDataOptions.TypeDescription] = Execute<TypeDescription, TypeDescriptionParser>,
            [ExtractDataOptions.Unit] = Execute<Unit, UnitParser>,
            [ExtractDataOptions.Veterancy] = Execute<Veterancy, VeterancyParser>,
            [ExtractDataOptions.VoiceLine] = Execute<VoiceLine, VoiceLineParser>,
        };
    }

    public IEnumerable<ExtractDataOptions> GetAssociatedExtractDataParsers() => _elementTypeByExtractDataOption.Keys;

    public void ExecuteDataParser(ExtractDataOptions option, Map? map)
    {
        _elementTypeByExtractDataOption[option].Invoke(map);
    }

    public Task ExecuteJsonDataFileWriteTasks()
    {
        // execute all the json data file write tasks
        return _jsonDataFileWriterProcessor.ExecuteJsonDataFileWriteTasks();
    }

    private void Execute<TElementObject, TParser>(Map? map)
        where TElementObject : IElementObject
        where TParser : IDataParser<TElementObject>
    {
        SortedDictionary<string, TElementObject> itemsToSerialize = _dataExtractorService.Extract<TElementObject, TParser>((TParser)GetParser<TElementObject>(), map);

        // delay until after all data extraction is done (done for each map specific)
        _jsonDataFileWriterProcessor.SaveJsonDataFileWrite(itemsToSerialize, map);

        // save images for all items - extraction is done after all localization is completed
        _imageParserProcessor.SaveImages(itemsToSerialize);
    }

    // the ability links have no text and no images, and they are the same in every locale, so they are only extracted for the first locale
    private void ExecuteAbilLink(Map? map)
    {
        if (!IsFirstLocale())
            return;

        SortedDictionary<int, string> idsByAbilLink = _dataExtractorService.ExtractAbilLinks(_serviceProvider.GetRequiredService<IAbilLinkParser>(), map);

        _jsonDataFileWriterProcessor.SaveAbilLinkDataFileWrite(idsByAbilLink, map);
    }

    // the locales are run in the order of the set
    private bool IsFirstLocale() => _options.Localizations.Count == 0 || _options.Localizations.First() == _options.CurrentLocale;

    private IDataParser<TElementObject> GetParser<TElementObject>()
        where TElementObject : IElementObject
    {
        return _serviceProvider.GetRequiredKeyedService<IDataParser<TElementObject>>(typeof(TElementObject));
    }
}
