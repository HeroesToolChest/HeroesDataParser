namespace HeroesDataParser.Infrastructure.XmlDataParsers;

public class LootChestParser : DataParser<LootChest>
{
    public LootChestParser(ILogger<LootChestParser> logger, IOptions<RootOptions> options, IHeroesStormLoaderService heroesStormLoaderService, IGameStringTextService gameStringTextService)
        : base(logger, options, heroesStormLoaderService, gameStringTextService)
    {
    }

    public override string DataObjectType => "LootChest";

    protected override void SetProperties(LootChest elementObject, StormXmlElement stormElement)
    {
        SetNameProperty(elementObject, stormElement);
        SetHyperlinkIdProperty(elementObject, stormElement);
        SetRarityProperty(elementObject, stormElement);
        SetEventNameProperty(elementObject, stormElement);
        SetDescriptionProperty(elementObject, stormElement);

        if (stormElement.TryGetMemberValue("MaxRerolls", out StormXmlValue maxRerollsData) && maxRerollsData.TryGetInt32(out int maxRerollsValue))
            elementObject.MaxRerolls = maxRerollsValue;

        if (stormElement.TryGetMemberValue("TypeDescription", out StormXmlValue typeDescriptionValue))
            elementObject.TypeDescriptionId = typeDescriptionValue.GetString();
    }
}
