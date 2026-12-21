namespace HeroesDataParser.Infrastructure.JsonConverters;

/// <summary>
/// A <see cref="GameStringTextConverter"/> that can remove the level expressions (<c>{{value:formula:precision}}</c>), writing each one as just its value.
/// </summary>
public class LevelExpressionGameStringTextConverter : GameStringTextConverter
{
    private readonly bool _removeLevelExpressions;

    public LevelExpressionGameStringTextConverter(GameStringTextConverterOptions gameStringTextConverterOptions, bool removeLevelExpressions)
        : base(gameStringTextConverterOptions)
    {
        _removeLevelExpressions = removeLevelExpressions;
    }

    public override void Write(Utf8JsonWriter writer, GameStringText value, JsonSerializerOptions options)
    {
        if (_removeLevelExpressions)
        {
            value.IncludeLevelExpressionsInRawText = false;
            value.IncludeLevelExpressionsInPlainText = false;
            value.IncludeLevelExpressionsInPlainTextWithNewlines = false;
            value.IncludeLevelExpressionsInPlainTextWithScaling = false;
            value.IncludeLevelExpressionsInPlainTextWithScalingWithNewlines = false;
            value.IncludeLevelExpressionsInColoredText = false;
            value.IncludeLevelExpressionsInColoredTextWithScaling = false;
        }

        base.Write(writer, value, options);
    }
}
