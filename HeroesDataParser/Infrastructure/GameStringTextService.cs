using System.Diagnostics.CodeAnalysis;

namespace HeroesDataParser.Infrastructure;

public class GameStringTextService : IGameStringTextService
{
    private readonly ILogger<GameStringTextService> _logger;
    private readonly RootOptions _options;
    private readonly IHeroesStormLoaderService _heroesStormLoaderService;

    public GameStringTextService(ILogger<GameStringTextService> logger, IOptions<RootOptions> options, IHeroesStormLoaderService heroesStormLoaderService)
    {
        _logger = logger;
        _options = options.Value;
        _heroesStormLoaderService = heroesStormLoaderService;
    }

    public ConcurrentDictionary<string, string> ValByStyleConstantName { get; } = [];

    public ConcurrentDictionary<string, string> ValByStyleName { get; } = [];

    public bool ShouldExtractFontValues
    {
        get
        {
            if (_options.GameStringText is { Type: GameStringTextType.RawText or GameStringTextType.ColoredText or GameStringTextType.ColoredTextWithScaling })
            {
                if (_options.GameStringText.ReplaceFontConstantVars || _options.GameStringText.ReplaceFontStylesVars)
                    return true;
            }

            return false;
        }
    }

    private StormCatalog StormCatalog => _heroesStormLoaderService.HeroesLoader.StormCatalog;

    public GameStringText GetGameStringText(string text)
    {
        GameStringText gameStringText = new(text, _options.CurrentLocale, ShouldExtractFontValues);
        ExtractFontValues(gameStringText);

        return gameStringText;
    }

    public GameStringText? GetGameStringTextFromId(string id)
    {
        if (!StormCatalog.TryGetGameString(id, out string? stormGameString))
            return null;

        try
        {
            return ParseGameStringText(stormGameString);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not parse gamestring {Id}", id);
            throw;
        }
    }

    public GameStringText GetGameStringTextFromGameString(string gameString)
    {
        try
        {
            return ParseGameStringText(gameString);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not parse gamestring {Gamestring}", gameString);
            throw;
        }
    }

    public string? GetStormGameString(string id)
    {
        return StormCatalog.TryGetGameString(id, out string? gameString) ? gameString : null;
    }

    private GameStringText ParseGameStringText(string gamestring)
    {
        GameStringText gameStringText = StormCatalog.ParseGameString(gamestring, _options.CurrentLocale, ShouldExtractFontValues);
        ExtractFontValues(gameStringText);

        return gameStringText;
    }

    // extract the font values out and save them so we don't have to perform the "lookup" from heroesdata every time
    private void ExtractFontValues(GameStringText gameStringText)
    {
        if (!gameStringText.IsFontValuesExtracted)
            return;

        if (_options.GameStringText.ReplaceFontConstantVars)
            ExtractFontConstants(gameStringText);

        if (_options.GameStringText.ReplaceFontStylesVars)
            ExtractFontStyles(gameStringText);
    }

    private void ExtractFontConstants(GameStringText gameStringText)
    {
        List<string> fontStyleConstantValues = [.. gameStringText.FontConstantValues!];

        foreach (string item in fontStyleConstantValues)
        {
            if (ValByStyleConstantName.TryGetValue(item, out string? existingValue))
            {
                gameStringText.AddFontValueReplacement(item, existingValue, FontTagType.Constant, _options.GameStringText.PreserveFontConstantVars);
                continue;
            }

            if (!TryGetStyleConstantVal(item, out string? val))
                continue;

            ValByStyleConstantName[item] = val;

            gameStringText.AddFontValueReplacement(item, val, FontTagType.Constant, _options.GameStringText.PreserveFontConstantVars);
        }
    }

    private void ExtractFontStyles(GameStringText gameStringText)
    {
        List<string> fontStyleValues = [.. gameStringText.FontStyleValues!];

        foreach (string item in fontStyleValues)
        {
            if (ValByStyleName.TryGetValue(item, out string? existingValue))
            {
                gameStringText.AddFontValueReplacement(item, existingValue, FontTagType.Style, _options.GameStringText.PreserveFontStyleVars);
                continue;
            }

            if (!StormCatalog.TryGetStyle(item, out StormXmlStyleElement? stormStyleElement) || !stormStyleElement.Members.TryGetMember("textcolor", out StormXmlArray? textColorData))
                continue;

            // maybe a constant
            string textColorValue = textColorData.Value.GetString();

            if (TryGetStyleConstantVal(textColorValue, out string? val))
                ValByStyleName[item] = val;
            else
                ValByStyleName[item] = textColorValue;

            gameStringText.AddFontValueReplacement(item, ValByStyleName[item], FontTagType.Style, _options.GameStringText.PreserveFontStyleVars);
        }
    }

    // the val of a style constant, the name may start with a #
    private bool TryGetStyleConstantVal(string name, [NotNullWhen(true)] out string? val)
    {
        val = null;

        if (!StormCatalog.TryGetStyleConstant(name.AsSpan().TrimStart('#'), out StormXmlStyleConstantElement? styleConstantElement) ||
            !styleConstantElement.Members.TryGetMember("val", out StormXmlArray? valData) || !valData.Value.HasValue)
            return false;

        val = valData.Value.RawValue;
        return true;
    }
}
