namespace HeroesDataParser.Infrastructure.XmlDataParsers;

public class PortraitPackParser : StoreItemParserBase<PortraitPack>
{
    public PortraitPackParser(ILogger<PortraitPackParser> logger, IOptions<RootOptions> options, IHeroesStormLoaderService heroesStormLoaderService, IGameStringTextService gameStringTextService)
        : base(logger, options, heroesStormLoaderService, gameStringTextService)
    {
    }

    public override string DataObjectType => "PortraitPack";

    protected override void SetAdditionalProperties(PortraitPack collectionObject, StormXmlElement stormElement)
    {
        foreach ((_, StormXmlMember item) in stormElement.GetArrayItems("PortraitArray"))
        {
            collectionObject.RewardPortraitIds.Add(item.Value.GetString());
        }
    }
}
