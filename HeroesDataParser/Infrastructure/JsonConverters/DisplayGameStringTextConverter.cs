namespace HeroesDataParser.Infrastructure.JsonConverters;

/// <summary>
/// A <see cref="GameStringTextConverter"/> that keeps the level expressions (<c>{{value:formula:precision}}</c>) in <see cref="GameStringTextType.RawText"/> only.
/// The other types are for display, so each level expression is written as just its value.
/// </summary>
public class DisplayGameStringTextConverter : GameStringTextConverter
{
    public DisplayGameStringTextConverter(GameStringTextConverterOptions gameStringTextConverterOptions)
        : base(gameStringTextConverterOptions)
    {
    }

    public override void Write(Utf8JsonWriter writer, GameStringText value, JsonSerializerOptions options)
    {
        value.IncludeLevelExpressionsInPlainText = false;
        value.IncludeLevelExpressionsInPlainTextWithNewlines = false;
        value.IncludeLevelExpressionsInPlainTextWithScaling = false;
        value.IncludeLevelExpressionsInPlainTextWithScalingWithNewlines = false;
        value.IncludeLevelExpressionsInColoredText = false;
        value.IncludeLevelExpressionsInColoredTextWithScaling = false;

        base.Write(writer, value, options);
    }
}
