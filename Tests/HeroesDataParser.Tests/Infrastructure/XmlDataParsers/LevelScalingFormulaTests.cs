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
    [DataRow(3, 0.0400390625, "scaledRegen(0.1875,0.0400390625)*16")]
    [DataRow(76, 0.0400390625, "scaledRegen(4.75,0.0400390625)*16")]
    [DataRow(2.2, 0.0400390625, "scaledRegen(0.137451171875,0.0400390625)*16")] // 2.2 is stored as 9011/4096, per game loop 563/4096
    [DataRow(1.4257, 0.050048828125, "scaledRegen(0.089111328125,0.050048828125)*16")] // 1.4257 is stored as 5840/4096, per game loop 365/4096
    [DataRow(5.8853, 0.0400390625, "scaledRegen(0.36767578125,0.0400390625)*16")] // Diablo: 24106/4096, per game loop 1506/4096 rounding down, not the nearest 1507/4096
    [DataRow(4.94, 0.0400390625, "scaledRegen(0.30859375,0.0400390625)*16")] // Gazlowe: 20234/4096, per game loop 1264/4096 rounding down, not the nearest 1265/4096
    [DataRow(-0.0002, 0.0400390625, "scaledRegen(0,0.0400390625)*16")] // -1/4096 per second is 0 per game loop, rounding toward zero
    public void GetPerGameLoopFormula_RateScales_ReturnsFormulaOfTheStoredRatePerGameLoop(double ratePerSecond, double storedScaling, string expected)
    {
        // act
        string? formula = LevelScalingFormula.GetPerGameLoopFormula(ratePerSecond, storedScaling);

        // assert
        formula.Should().Be(expected);
    }

    // in-game readings (build 98785) of these units match scaledRegen at levels 1 to 30, e.g. the Hydralisk shows -186.77 at level 30
    [TestMethod]
    [DataRow(-13.235, 0.0400390625, "scaledRegen(-0.8271484375,0.0400390625)*16")] // Abathur's locust (-225/17): -54211/4096, per game loop -3388/4096 rounding toward zero, not -3389/4096 rounding down
    [DataRow(-222, 0.0400390625, "scaledRegen(-13.875,0.0400390625)*16")] // Ragnaros's Molten Core
    [DataRow(-50, 0.044921875, "scaledRegen(-3.125,0.044921875)*16")] // Zagara's Hydralisk
    [DataRow(-10.714285714285714, 0.044921875, "scaledRegen(-0.66943359375,0.044921875)*16")] // Zagara's Mutalisk (-450/42): -43886/4096, per game loop -2742/4096 rounding toward zero, not -2743/4096 rounding down
    [DataRow(-36, 0.0400390625, "scaledRegen(-2.25,0.0400390625)*16")] // Zagara's Roach
    public void GetPerGameLoopFormula_NegativeRateScales_ReturnsScaledRegenFormula(double ratePerSecond, double storedScaling, string expected)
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
            formula.Should().Be("scaledRegen(0.137451171875,0.0400390625)*16");
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    }
}
