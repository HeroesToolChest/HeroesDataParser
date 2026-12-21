namespace HeroesDataParser.Options;

public class GameStringTextOptions
{
    public GameStringTextType Type { get; set; } = GameStringTextType.RawText;

    public bool ReplaceFontConstantVars { get; set; }

    // should be false if ReplaceFontConstantsVars is false
    public bool PreserveFontConstantVars { get; set; }

    public bool ReplaceFontStylesVars { get; set; }

    // should be false if ReplaceFontStylesVars is false
    public bool PreserveFontStyleVars { get; set; }

    public bool RemoveLevelExpressions { get; set; }
}
