namespace HeroesDataParser.Infrastructure.ImageParsers;

public class UnitAbilityImageParser : UnitAbilityTalentImageParser
{
    public UnitAbilityImageParser(ILogger<UnitAbilityImageParser> logger, IHeroesStormLoaderService heroesStormLoaderService)
        : base(logger, heroesStormLoaderService)
    {
    }

    public override ExtractImageOptions ExtractImageOption => ExtractImageOptions.Ability;

    protected override string Subdirectory => "abilities";

    protected override void SetImages(Unit element)
    {
        SetAbilityImages(element);
    }
}
