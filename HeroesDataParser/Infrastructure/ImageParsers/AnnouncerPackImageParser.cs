namespace HeroesDataParser.Infrastructure.ImageParsers;

public class AnnouncerPackImageParser : ImageParserBase<AnnouncerPack>
{
    public AnnouncerPackImageParser(ILogger<AnnouncerPackImageParser> logger, IHeroesStormLoaderService heroesStormLoaderService)
        : base(logger, heroesStormLoaderService)
    {
    }

    public override ExtractImageOptions ExtractImageOption => ExtractImageOptions.AnnouncerPack;

    protected override string Subdirectory => "announcers";

    protected override void SetImages(AnnouncerPack element)
    {
        AddStaticImage(element);
    }
}
