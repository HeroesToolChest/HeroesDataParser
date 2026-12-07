namespace HeroesDataParser.Infrastructure.XmlDataParsers;

/// <summary>
/// Writes the formulas that work out a unit's value at a hero level, such as its life or damage,
/// in the same notation as the formula of a gamestring's scaling tag, e.g. <c>scaled(1442,0.0400390625)</c>.
/// </summary>
/// <remarks>
/// <c>scaled(base,scaling)</c> is the base value scaled one level at a time, rounding down to a step of 1/4096 after each level.
/// The scaling is the value the game stores, e.g. 0.0400390625 for 0.04. The formulas have no rounding for display, as that depends on the value:
/// the game shows life rounded up, shields rounded down, damage to 1 decimal, and regeneration rates to 2 decimals.
/// </remarks>
public static class LevelScalingFormula
{
    /// <summary>
    /// The name of the function a scaled number is written with, the same as in a gamestring's formula.
    /// </summary>
    public const string ScaledFunctionName = "scaled";

    /// <summary>
    /// The number of game loops in a second. The game stores a regeneration rate per game loop.
    /// </summary>
    public const int GameLoopsPerSecond = 16;

    // the game stores numbers in steps of 1/4096, which 12 decimal places write exactly
    private const double StormFixedScale = 4096;
    private const string NumberFormat = "0.############";

    /// <summary>
    /// Gets the formula of a value that scales per level, e.g. <c>scaled(1442,0.0400390625)</c>.
    /// </summary>
    /// <param name="value">The value at level 0.</param>
    /// <param name="storedScaling">The scaling as the game stores it (<see cref="StormNumber.FixedValue"/>), e.g. 0.0400390625 for 0.04.</param>
    /// <returns>The formula, or <see langword="null"/> if the value doesn't scale.</returns>
    public static string? GetFormula(double value, double storedScaling)
    {
        if (storedScaling == 0)
            return null;

        return $"{ScaledFunctionName}({ToText(value)},{ToText(storedScaling)})";
    }

    /// <summary>
    /// Gets the formula of a rate per second that the game stores and scales per game loop, such as a regeneration rate,
    /// e.g. <c>scaled(0.1875,0.0400390625)*16</c> for 3 per second.
    /// </summary>
    /// <param name="ratePerSecond">The rate per second at level 0, as written in the data.</param>
    /// <param name="storedScaling">The scaling as the game stores it (<see cref="StormNumber.FixedValue"/>), e.g. 0.0400390625 for 0.04.</param>
    /// <returns>The formula, or <see langword="null"/> if the rate doesn't scale.</returns>
    public static string? GetPerGameLoopFormula(double ratePerSecond, double storedScaling)
    {
        if (storedScaling == 0)
            return null;

        // the rate per game loop is a number the game stores, so it is rounded to the nearest step, e.g. 2.2/16 is 0.137451171875
        double ratePerGameLoop = Math.Round(ratePerSecond / GameLoopsPerSecond * StormFixedScale, MidpointRounding.AwayFromZero) / StormFixedScale;

        return $"{ScaledFunctionName}({ToText(ratePerGameLoop)},{ToText(storedScaling)})*{GameLoopsPerSecond}";
    }

    // -0 would otherwise be written as "-0"
    private static string ToText(double number) => (number == 0 ? 0 : number).ToString(NumberFormat, CultureInfo.InvariantCulture);
}
