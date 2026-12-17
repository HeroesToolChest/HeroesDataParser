namespace HeroesDataParser.Infrastructure.XmlDataParsers;

/// <summary>
/// Writes the formulas that work out a unit's value at a hero level, such as its life or damage,
/// in the same notation as the formula of a gamestring's scaling tag, e.g. <c>scaled(1442,0.0400390625)</c>.
/// </summary>
/// <remarks>
/// <c>scaled(base,scaling)</c> is the base value scaled one level at a time, rounding down to a step of 1/4096 after each level.
/// The scaling is the value the game stores, e.g. 0.0400390625 for 0.04. The formulas have no rounding for display, as that depends on the value:
/// the game shows life rounded up, shields rounded down, damage to 1 decimal, and regeneration rates to 2 decimals.
/// <para>
/// <c>scaledRegen(base,scaling)</c> is a regeneration rate per game loop scaled the way the game scales it. At each level, the rate per game loop
/// times 16 is scaled and rounded down to a step, then divided by 16 rounding toward zero to a step. In steps of 1/4096, with <c>m</c> as
/// 4096 plus the scaling's steps, each level is <c>steps = truncate(((steps * 16 * m) &gt;&gt; 12) / 16)</c>.
/// For a positive rate it gives the same as <c>scaled</c>; for a negative rate <c>scaled</c> would round away from zero, so every regeneration rate is written with <c>scaledRegen</c>.
/// </para>
/// </remarks>
public static class LevelScalingFormula
{
    /// <summary>
    /// The name of the function a scaled number is written with, the same as in a gamestring's formula.
    /// </summary>
    public const string ScaledFunctionName = "scaled";

    /// <summary>
    /// The name of the function a regeneration rate per game loop is written with, as <c>scaled</c> can't express how the game rounds a negative rate.
    /// </summary>
    public const string ScaledRegenFunctionName = "scaledRegen";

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
    /// e.g. <c>scaledRegen(0.1875,0.0400390625)*16</c> for 3 per second, or <c>scaledRegen(-0.8271484375,0.0400390625)*16</c> for -225/17.
    /// </summary>
    /// <remarks>
    /// The game stores the rate per second in steps of 1/4096, rounded to the nearest step (halves away from zero),
    /// then divides that number of steps by 16, rounding toward zero to a step, to get the rate per game loop.
    /// That is scaled with <c>scaledRegen</c> (see <see cref="ScaledRegenFunctionName"/>), which rounds a negative rate toward zero at each level, as the game does.
    /// </remarks>
    /// <param name="ratePerSecond">The rate per second at level 0, as written in the data.</param>
    /// <param name="storedScaling">The scaling as the game stores it (<see cref="StormNumber.FixedValue"/>), e.g. 0.0400390625 for 0.04.</param>
    /// <returns>The formula, or <see langword="null"/> if the rate doesn't scale.</returns>
    public static string? GetPerGameLoopFormula(double ratePerSecond, double storedScaling)
    {
        if (storedScaling == 0)
            return null;

        // the rate per second is stored to the nearest step, then its steps are divided by 16 rounding toward zero (confirmed in game),
        // e.g. 2.2 is 9011/4096, so per game loop it is 563/4096 (0.137451171875),
        // 5.8853 (Diablo) is 24106/4096, so per game loop it is 1506/4096, not the nearest step 1507/4096,
        // and -225/17 (Abathur's locust) is -54212/4096, so per game loop it is -3388/4096, not -3389/4096 as rounding down would give
        long steps = (long)Math.Round(ratePerSecond * StormFixedScale, MidpointRounding.AwayFromZero);
        long stepsPerGameLoop = steps / GameLoopsPerSecond; // integer division rounds toward zero
        double ratePerGameLoop = stepsPerGameLoop / StormFixedScale;

        // scaledRegen rather than scaled: scaled rounds down at each level, which for a negative rate is away from zero, and the game rounds it back toward zero,
        // e.g. Zagara's Hydralisk (-50, 0.045) shows -186.77 at level 30, where rounding down gives -186.96. For a positive rate both give the same.
        return $"{ScaledRegenFunctionName}({ToText(ratePerGameLoop)},{ToText(storedScaling)})*{GameLoopsPerSecond}";
    }

    // -0 would otherwise be written as "-0"
    private static string ToText(double number) => (number == 0 ? 0 : number).ToString(NumberFormat, CultureInfo.InvariantCulture);
}
