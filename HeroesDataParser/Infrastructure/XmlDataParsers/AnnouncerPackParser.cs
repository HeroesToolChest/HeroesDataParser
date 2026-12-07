namespace HeroesDataParser.Infrastructure.XmlDataParsers;

public class AnnouncerPackParser : LoadoutItemParserBase<AnnouncerPack>
{
    public AnnouncerPackParser(ILogger<AnnouncerPackParser> logger, IOptions<RootOptions> options, IHeroesStormLoaderService heroesStormLoaderService, IGameStringTextService gameStringTextService)
        : base(logger, options, heroesStormLoaderService, gameStringTextService)
    {
    }

    public override string DataObjectType => "AnnouncerPack";

    protected override void SetAdditionalProperties(AnnouncerPack collectionObject, StormXmlElement stormElement)
    {
        if (stormElement.TryGetMemberValue("Gender", out StormXmlValue genderValue))
            collectionObject.Gender = genderValue.GetString();

        if (stormElement.TryGetMemberValue("heroid", out StormXmlValue heroIdValue))
            collectionObject.HeroId = heroIdValue.GetString();
        if (string.IsNullOrEmpty(collectionObject.HeroId) && stormElement.TryGetMemberValue("Hero", out StormXmlValue heroValue))
            collectionObject.HeroId = heroValue.GetString();
    }
}
