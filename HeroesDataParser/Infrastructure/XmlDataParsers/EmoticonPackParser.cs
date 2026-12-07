namespace HeroesDataParser.Infrastructure.XmlDataParsers;

public class EmoticonPackParser : StoreItemParserBase<EmoticonPack>
{
    public EmoticonPackParser(ILogger<EmoticonPackParser> logger, IOptions<RootOptions> options, IHeroesStormLoaderService heroesStormLoaderService, IGameStringTextService gameStringTextService)
        : base(logger, options, heroesStormLoaderService, gameStringTextService)
    {
    }

    public override string DataObjectType => "EmoticonPack";

    protected override void SetAdditionalProperties(EmoticonPack collectionObject, StormXmlElement stormElement)
    {
        foreach ((_, StormXmlMember item) in stormElement.GetArrayItems("EmoticonArray"))
        {
            collectionObject.EmoticonIds.Add(item.Value.GetString());
        }
    }
}
