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
    /// <remarks>
    /// The game stores the rate per second in steps of 1/4096, rounded to the nearest step (halves away from zero),
    /// then divides that number of steps by 16, rounding down to a step, to get the rate per game loop.
    /// </remarks>
    /// <param name="ratePerSecond">The rate per second at level 0, as written in the data.</param>
    /// <param name="storedScaling">The scaling as the game stores it (<see cref="StormNumber.FixedValue"/>), e.g. 0.0400390625 for 0.04.</param>
    /// <returns>The formula, or <see langword="null"/> if the rate doesn't scale.</returns>
    public static string? GetPerGameLoopFormula(double ratePerSecond, double storedScaling)
    {
        if (storedScaling == 0)
            return null;

        // the rate per second is stored to the nearest step, then its steps are divided by 16 rounding down,
        // e.g. 2.2 is 9011/4096, so per game loop it is 563/4096 (0.137451171875),
        // and 5.8853 (Diablo) is 24106/4096, so per game loop it is 1506/4096, not the nearest step 1507/4096.
        // rounding down is confirmed in game only for positive rates; a negative rate is rounded down too (towards negative infinity),
        // the same as Heroes.StormData does
        long steps = (long)Math.Round(ratePerSecond * StormFixedScale, MidpointRounding.AwayFromZero);
        double ratePerGameLoop = (steps >> 4) / StormFixedScale; // >> 4 divides by 16 (GameLoopsPerSecond), rounding down

        return $"{ScaledFunctionName}({ToText(ratePerGameLoop)},{ToText(storedScaling)})*{GameLoopsPerSecond}";
    }

    // -0 would otherwise be written as "-0"
    private static string ToText(double number) => (number == 0 ? 0 : number).ToString(NumberFormat, CultureInfo.InvariantCulture);
}
