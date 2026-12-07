namespace HeroesDataParser.Infrastructure.XmlDataParsers;

public class BannerParser : LoadoutItemParserBase<Banner>
{
    public BannerParser(ILogger<BannerParser> logger, IOptions<RootOptions> options, IHeroesStormLoaderService heroesStormLoaderService, IGameStringTextService gameStringTextService)
        : base(logger, options, heroesStormLoaderService, gameStringTextService)
    {
    }

    public override string DataObjectType => "Banner";

    protected override void SetAdditionalProperties(Banner collectionObject, StormXmlElement stormElement)
    {
        return;
    }
}
