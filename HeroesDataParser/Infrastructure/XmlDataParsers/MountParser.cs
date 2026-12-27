namespace HeroesDataParser.Infrastructure.XmlDataParsers;

public class MountParser : LoadoutItemParserBase<Mount>
{
    public MountParser(ILogger<MountParser> logger, IOptions<RootOptions> options, IHeroesStormLoaderService heroesStormLoaderService, IGameStringTextService gameStringTextService)
    : base(logger, options, heroesStormLoaderService, gameStringTextService)
    {
    }

    public override string DataObjectType => "Mount";

    protected override void SetAdditionalProperties(Mount collectionObject, StormXmlElement stormElement)
    {
        if (stormElement.TryGetMemberValue("MountCategory", out StormXmlValue mountCategoryValue))
        {
            collectionObject.MountCategory = mountCategoryValue.GetString();
        }

        foreach ((_, StormXmlMember item) in stormElement.GetArrayItems("VariationArray"))
        {
            string value = item.Value.GetString();

            if (StormCatalog.ElementExists("Mount", value))
                collectionObject.VariationMountIds.Add(value);
        }
    }
}
