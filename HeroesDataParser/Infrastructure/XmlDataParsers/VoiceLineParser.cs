namespace HeroesDataParser.Infrastructure.XmlDataParsers;

public class VoiceLineParser : LoadoutItemParserBase<VoiceLine>
{
    public VoiceLineParser(ILogger<VoiceLineParser> logger, IOptions<RootOptions> options, IHeroesStormLoaderService heroesStormLoaderService, IGameStringTextService gameStringTextService)
        : base(logger, options, heroesStormLoaderService, gameStringTextService)
    {
    }

    public override string DataObjectType => "VoiceLine";

    protected override void SetAdditionalProperties(VoiceLine collectionObject, StormXmlElement stormElement)
    {
        // the Hero element is the voice line's own value, while the heroid token can be inherited from its parent (e.g. GreymaneWorgen lines have the heroid of Greymane)
        if (stormElement.TryGetMemberValue("Hero", out StormXmlValue heroValue))
            collectionObject.HeroId = heroValue.GetString();
        if (string.IsNullOrEmpty(collectionObject.HeroId) && stormElement.TryGetMemberValue("heroid", out StormXmlValue heroIdValue))
            collectionObject.HeroId = heroIdValue.GetString();
    }
}
