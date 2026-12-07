namespace HeroesDataParser.Infrastructure.XmlDataParsers;

public class BundleParser : StoreItemParserBase<Bundle>
{
    public BundleParser(ILogger<BundleParser> logger, IOptions<RootOptions> options, IHeroesStormLoaderService heroesStormLoaderService, IGameStringTextService gameStringTextService)
        : base(logger, options, heroesStormLoaderService, gameStringTextService)
    {
    }

    public override string DataObjectType => "Bundle";

    protected override void SetAdditionalProperties(Bundle collectionObject, StormXmlElement stormElement)
    {
        if (stormElement.TryGetMember("Flags", out StormXmlArray? flagsData))
        {
            if (flagsData.TryGetIndexValue("ShowDynamicProductContent", out StormXmlValue dynamicProductContent))
            {
                if (dynamicProductContent.GetInt32() == 1)
                    collectionObject.IsDynamicContent = true;
            }
        }

        if (stormElement.TryGetMember("HeroArray", out StormXmlArray? heroArrayData))
        {
            collectionObject.HeroIds.UnionWith(heroArrayData.GetItemValues().Select(x => x.GetString()).ToHashSet());
        }

        if (stormElement.TryGetMember("MountArray", out StormXmlArray? mountArrayData))
        {
            collectionObject.MountIds.UnionWith(mountArrayData.GetItemValues().Select(x => x.GetString()).ToHashSet());
        }

        foreach ((_, StormXmlMember skinArrayElement) in stormElement.GetArrayItems("SkinArray"))
        {
            if (skinArrayElement.TryGetMemberValue("Hero", out StormXmlValue heroValue) && skinArrayElement.TryGetMemberValue("Skin", out StormXmlValue skinValue))
            {
                if (collectionObject.HeroSkinIdsByHeroId.TryGetValue(heroValue.GetString(), out ISet<string>? currentSkinIds))
                    currentSkinIds.Add(skinValue.GetString());
                else
                    collectionObject.HeroSkinIdsByHeroId[heroValue.GetString()] = new HashSet<string>(StringComparer.Ordinal) { skinValue.GetString() };
            }
        }

        if (stormElement.TryGetMemberValue("BoostBonus", out StormXmlValue boostValue))
        {
            collectionObject.BoostBonusId = boostValue.GetString();
        }

        if (stormElement.TryGetMemberValue("GoldBonus", out StormXmlValue goldValue))
        {
            collectionObject.GoldBonus = goldValue.GetInt32();
        }

        if (stormElement.TryGetMemberValue("GemsBonus", out StormXmlValue gemsValue))
        {
            collectionObject.GemsBonus = gemsValue.GetInt32();
        }

        if (stormElement.TryGetMemberValue("LootChestBonus", out StormXmlValue lootChestValue))
        {
            collectionObject.LootChestBonus = lootChestValue.GetString();
        }
    }
}
