namespace HeroesDataParser.Infrastructure.XmlDataParsers;

public abstract class LoadoutItemParserBase<T> : StoreItemParserBase<T>
    where T : ElementObject, IElementObject, ILoadoutItem
{
    public LoadoutItemParserBase(ILogger logger, IOptions<RootOptions> options, IHeroesStormLoaderService heroesStormLoaderService, IGameStringTextService gameStringTextService)
        : base(logger, options, heroesStormLoaderService, gameStringTextService)
    {
    }

    public override T? Parse(string id)
    {
        T? collectionObject = base.Parse(id);

        if (collectionObject is null || collectionObject.AttributeId is null)
            return null;

        return collectionObject;
    }

    protected override void SetProperties(T elementObject, StormXmlElement stormElement)
    {
        base.SetProperties(elementObject, stormElement);
    }

    protected override void SetCommonProperties(T collectionObject, StormXmlElement stormElement)
    {
        base.SetCommonProperties(collectionObject, stormElement);

        if (stormElement.TryGetMemberValue("AttributeId", out StormXmlValue attributeIdValue))
            collectionObject.AttributeId = attributeIdValue.GetString();
    }
}