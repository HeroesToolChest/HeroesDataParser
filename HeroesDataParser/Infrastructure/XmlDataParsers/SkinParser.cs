namespace HeroesDataParser.Infrastructure.XmlDataParsers;

public class SkinParser : LoadoutItemParserBase<Skin>
{
    public SkinParser(ILogger<SkinParser> logger, IOptions<RootOptions> options, IHeroesStormLoaderService heroesStormLoaderService, IGameStringTextService gameStringTextService)
        : base(logger, options, heroesStormLoaderService, gameStringTextService)
    {
    }

    public override string DataObjectType => "Skin";

    protected override void SetAdditionalProperties(Skin collectionObject, StormXmlElement stormElement)
    {
        foreach ((_, StormXmlMember item) in stormElement.GetArrayItems("FeatureArray"))
        {
            collectionObject.Features.Add(item.Value.GetString());
        }

        foreach ((_, StormXmlMember item) in stormElement.GetArrayItems("VariationArray"))
        {
            collectionObject.VariationSkinIds.Add(item.Value.GetString());
        }

        foreach ((_, StormXmlMember item) in stormElement.GetArrayItems("VoiceLineArray"))
        {
            collectionObject.VoiceLineIds.Add(item.Value.GetString());
        }
    }
}
