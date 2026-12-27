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
            string value = item.Value.GetString();

            if (StormCatalog.ElementExists("Skin", value))
                collectionObject.VariationSkinIds.Add(value);
        }

        foreach ((_, StormXmlMember item) in stormElement.GetArrayItems("VoiceLineArray"))
        {
            string value = item.Value.GetString();

            if (StormCatalog.ElementExists("VoiceLine", value))
                collectionObject.VoiceLineIds.Add(value);
        }

        foreach ((_, StormXmlMember item) in stormElement.GetArrayItems("AdditionalMountCategoryArray"))
        {
            collectionObject.MountCategoryIds.Add(item.Value.GetString());
        }
    }
}
