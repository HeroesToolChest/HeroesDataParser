using System.Globalization;

namespace HeroesDataParser.Infrastructure.XmlDataParsers.Tests;

[TestClass]
public class LevelScalingFormulaTests
{
    [TestMethod]
    [DataRow(1442, 0.0400390625, "scaled(1442,0.0400390625)")]
    [DataRow(130, 0.044921875, "scaled(130,0.044921875)")]
    [DataRow(103.75, 0.0400390625, "scaled(103.75,0.0400390625)")]
    [DataRow(-700, 0.0400390625, "scaled(-700,0.0400390625)")]
    [DataRow(100, 0.000244140625, "scaled(100,0.000244140625)")] // the smallest step, 1/4096, needs all 12 decimal places
    public void GetFormula_ValueScales_ReturnsFormula(double value, double storedScaling, string expected)
    {
        // act
        string? formula = LevelScalingFormula.GetFormula(value, storedScaling);

        // assert
        formula.Should().Be(expected);
    }

    [TestMethod]
    [DataRow(3, 0.0400390625, "scaled(0.1875,0.0400390625)*16")]
    [DataRow(76, 0.0400390625, "scaled(4.75,0.0400390625)*16")]
    [DataRow(2.2, 0.0400390625, "scaled(0.137451171875,0.0400390625)*16")] // 2.2 is stored as 9011/4096, per game loop 563/4096
    [DataRow(1.4257, 0.050048828125, "scaled(0.089111328125,0.050048828125)*16")] // 1.4257 is stored as 5840/4096, per game loop 365/4096
    [DataRow(5.8853, 0.0400390625, "scaled(0.36767578125,0.0400390625)*16")] // Diablo: 24106/4096, per game loop 1506/4096 rounding down, not the nearest 1507/4096
    [DataRow(4.94, 0.0400390625, "scaled(0.30859375,0.0400390625)*16")] // Gazlowe: 20234/4096, per game loop 1264/4096 rounding down, not the nearest 1265/4096
    [DataRow(-13.235, 0.0400390625, "scaled(-0.827392578125,0.0400390625)*16")] // Abathur's locust: -54211/4096, per game loop -3389/4096 rounding down (not confirmed in game)
    public void GetPerGameLoopFormula_RateScales_ReturnsFormulaOfTheStoredRatePerGameLoop(double ratePerSecond, double storedScaling, string expected)
    {
        // act
        string? formula = LevelScalingFormula.GetPerGameLoopFormula(ratePerSecond, storedScaling);

        // assert
        formula.Should().Be(expected);
    }

    [TestMethod]
    public void GetFormula_NoScaling_ReturnsNull()
    {
        // act
        string? formula = LevelScalingFormula.GetFormula(1442, 0);
        string? perGameLoopFormula = LevelScalingFormula.GetPerGameLoopFormula(3, 0);

        // assert
        formula.Should().BeNull();
        perGameLoopFormula.Should().BeNull();
    }

    [TestMethod]
    public void GetFormula_CultureUsesDecimalComma_WritesDecimalPoints()
    {
        // arrange
        CultureInfo culture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");

        try
        {
            // act
            string? formula = LevelScalingFormula.GetPerGameLoopFormula(2.2, 0.0400390625);

            // assert
            formula.Should().Be("scaled(0.137451171875,0.0400390625)*16");
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    }
}
