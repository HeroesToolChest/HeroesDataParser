namespace HeroesDataParser.Infrastructure.Tests;

[TestClass]
public class JsonSerializerOptionServiceTests
{
    [TestMethod]
    [DataRow(GameStringTextType.RawText, false, "Deals <c val=\"#TooltipNumbers\">{{153:scaled(153,0.0400390625):0}}</c><c val=\"#ColorGray\">~~0.04~~</c> damage.<n/>Slows.")]
    [DataRow(GameStringTextType.PlainText, false, "Deals {{153:scaled(153,0.0400390625):0}} damage. Slows.")]
    [DataRow(GameStringTextType.PlainTextWithNewlines, false, "Deals {{153:scaled(153,0.0400390625):0}} damage.<n/>Slows.")]
    [DataRow(GameStringTextType.PlainTextWithScaling, false, "Deals {{153:scaled(153,0.0400390625):0}} (+4% per level) damage. Slows.")]
    [DataRow(GameStringTextType.PlainTextWithScalingWithNewlines, false, "Deals {{153:scaled(153,0.0400390625):0}} (+4% per level) damage.<n/>Slows.")]
    [DataRow(GameStringTextType.ColoredText, false, "Deals <c val=\"#TooltipNumbers\">{{153:scaled(153,0.0400390625):0}}</c> damage.<n/>Slows.")]
    [DataRow(GameStringTextType.ColoredTextWithScaling, false, "Deals <c val=\"#TooltipNumbers\">{{153:scaled(153,0.0400390625):0}}</c><c val=\"#ColorGray\"> (+4% per level)</c> damage.<n/>Slows.")]
    [DataRow(GameStringTextType.RawText, true, "Deals <c val=\"#TooltipNumbers\">153</c><c val=\"#ColorGray\">~~0.04~~</c> damage.<n/>Slows.")]
    [DataRow(GameStringTextType.PlainText, true, "Deals 153 damage. Slows.")]
    [DataRow(GameStringTextType.PlainTextWithNewlines, true, "Deals 153 damage.<n/>Slows.")]
    [DataRow(GameStringTextType.PlainTextWithScaling, true, "Deals 153 (+4% per level) damage. Slows.")]
    [DataRow(GameStringTextType.PlainTextWithScalingWithNewlines, true, "Deals 153 (+4% per level) damage.<n/>Slows.")]
    [DataRow(GameStringTextType.ColoredText, true, "Deals <c val=\"#TooltipNumbers\">153</c> damage.<n/>Slows.")]
    [DataRow(GameStringTextType.ColoredTextWithScaling, true, "Deals <c val=\"#TooltipNumbers\">153</c><c val=\"#ColorGray\"> (+4% per level)</c> damage.<n/>Slows.")]
    public void JsonSerializerOptions_LevelExpression_IsOnlyRemovedWithOption(GameStringTextType gameStringTextType, bool removeLevelExpressions, string expected)
    {
        // arrange
        IOptions<RootOptions> options = Substitute.For<IOptions<RootOptions>>();
        options.Value.Returns(new RootOptions()
        {
            GameStringText = new GameStringTextOptions()
            {
                Type = gameStringTextType,
                RemoveLevelExpressions = removeLevelExpressions,
            },
        });

        JsonSerializerOptionService jsonSerializerOptionService = new(options, Substitute.For<IGameStringSerializerService>());
        GameStringText gameStringText = new("Deals <c val=\"#TooltipNumbers\">{{153:scaled(153,0.0400390625):0}}</c><c val=\"#ColorGray\">~~0.04~~</c> damage.<n/>Slows.");

        // act
        string dataJson = JsonSerializer.Serialize(gameStringText, jsonSerializerOptionService.JsonSerializerDataOptions);
        string gameStringJson = JsonSerializer.Serialize(gameStringText, jsonSerializerOptionService.JsonSerializerGameStringOptions);

        // assert
        JsonSerializer.Deserialize<string>(dataJson).Should().Be(expected);
        JsonSerializer.Deserialize<string>(gameStringJson).Should().Be(expected);
    }
}
