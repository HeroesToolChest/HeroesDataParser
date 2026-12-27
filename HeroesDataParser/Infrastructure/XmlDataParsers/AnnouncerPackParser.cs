namespace HeroesDataParser.Infrastructure.XmlDataParsers;

public class AnnouncerPackParser : LoadoutItemParserBase<AnnouncerPack>
{
    // stays in the values when the announcer does not have a heroid attribute
    private const string HeroIdPlaceHolder = "##heroid##";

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

    protected override void SetValidatedProperties(AnnouncerPack collectionObject)
    {
        base.SetValidatedProperties(collectionObject);

        if (HasHeroIdPlaceHolder(collectionObject.HeroId))
            collectionObject.HeroId = null;

        if (HasHeroIdPlaceHolder(collectionObject.HyperlinkId))
            collectionObject.HyperlinkId = null;
    }

    private static bool HasHeroIdPlaceHolder(string? value) => value is not null && value.Contains(HeroIdPlaceHolder, StringComparison.OrdinalIgnoreCase);
}
