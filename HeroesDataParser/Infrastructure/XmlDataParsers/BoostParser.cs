namespace HeroesDataParser.Infrastructure.XmlDataParsers;

public class BoostParser : StoreItemParserBase<Boost>
{
    public BoostParser(ILogger<BoostParser> logger, IOptions<RootOptions> options, IHeroesStormLoaderService heroesStormLoaderService, IGameStringTextService gameStringTextService)
        : base(logger, options, heroesStormLoaderService, gameStringTextService)
    {
    }

    public override string DataObjectType => "Boost";

    protected override void SetAdditionalProperties(Boost collectionObject, StormXmlElement stormElement)
    {
        return;
    }
}
