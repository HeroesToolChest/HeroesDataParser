namespace HeroesDataParser.Infrastructure.Tests;

[TestClass]
public class JsonSerializerOptionServiceTests
{
    [TestMethod]
    [DataRow(GameStringTextType.RawText, "Deals <c val=\"#TooltipNumbers\">{{153:scaled(153,0.0400390625):0}}</c><c val=\"#ColorGray\">~~0.04~~</c> damage.<n/>Slows.")]
    [DataRow(GameStringTextType.PlainText, "Deals 153 damage. Slows.")]
    [DataRow(GameStringTextType.PlainTextWithNewlines, "Deals 153 damage.<n/>Slows.")]
    [DataRow(GameStringTextType.PlainTextWithScaling, "Deals 153 (+4% per level) damage. Slows.")]
    [DataRow(GameStringTextType.PlainTextWithScalingWithNewlines, "Deals 153 (+4% per level) damage.<n/>Slows.")]
    [DataRow(GameStringTextType.ColoredText, "Deals <c val=\"#TooltipNumbers\">153</c> damage.<n/>Slows.")]
    [DataRow(GameStringTextType.ColoredTextWithScaling, "Deals <c val=\"#TooltipNumbers\">153</c><c val=\"#ColorGray\"> (+4% per level)</c> damage.<n/>Slows.")]
    public void JsonSerializerOptions_LevelExpression_IsOnlyKeptInRawText(GameStringTextType gameStringTextType, string expected)
    {
        // arrange
        IOptions<RootOptions> options = Substitute.For<IOptions<RootOptions>>();
        options.Value.Returns(new RootOptions()
        {
            GameStringText = new GameStringTextOptions()
            {
                Type = gameStringTextType,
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
