namespace HeroesDataParser.Infrastructure.ImageParsers;

public class BundleImageParser : ImageParserBase<Bundle>
{
    public BundleImageParser(ILogger<BundleImageParser> logger, IHeroesStormLoaderService heroesStormLoaderService)
        : base(logger, heroesStormLoaderService)
    {
    }

    public override ExtractImageOptions ExtractImageOption => ExtractImageOptions.Bundle;

    protected override string Subdirectory => "bundles";

    protected override void SetImages(Bundle element)
    {
        AddStaticImage(element);
    }
}
