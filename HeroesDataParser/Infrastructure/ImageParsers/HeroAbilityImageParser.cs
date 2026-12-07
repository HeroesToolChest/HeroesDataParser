namespace HeroesDataParser.Infrastructure.ImageParsers;

public class HeroAbilityImageParser : HeroAbilityTalentImageParser
{
    public HeroAbilityImageParser(ILogger<HeroAbilityImageParser> logger, IHeroesStormLoaderService heroesStormLoaderService)
        : base(logger, heroesStormLoaderService)
    {
    }

    public override ExtractImageOptions ExtractImageOption => ExtractImageOptions.Ability;

    protected override string Subdirectory => "abilities";

    protected override void SetImages(Hero element)
    {
        SetAbilityImages(element);
        SetHeroUnitAbilityImages(element);
    }
}
