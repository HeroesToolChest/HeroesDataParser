namespace HeroesDataParser.Display;

/// <summary>
/// Formats a number of bytes for display in binary (IEC) units, 1024-based (e.g. <c>448.85 KiB</c>).
/// </summary>
public static class FileSizeFormatter
{
    /// <summary>
    /// Formats a number of bytes in the largest unit that keeps the value at least 1, with at most 2 decimals.
    /// </summary>
    /// <param name="bytes">The number of bytes.</param>
    /// <returns>The size, such as <c>1,023 bytes</c>, <c>1.5 KiB</c> or <c>79.39 MiB</c>.</returns>
    public static string Format(long bytes)
    {
        string[] units = ["bytes", "KiB", "MiB", "GiB", "TiB"];

        double size = bytes;
        int unitIndex = 0;

        // compared after rounding to the 2 decimals shown, so a size that would show as 1024 (e.g. 1023.999 KiB) moves up to the next unit (1 MiB).
        // the format rounds midpoints away from zero, so this does too
        while (Math.Round(size, 2, MidpointRounding.AwayFromZero) >= 1024 && unitIndex < units.Length - 1)
        {
            size /= 1024;
            unitIndex++;
        }

        return unitIndex == 0 ? $"{bytes:N0} {units[0]}" : $"{size:0.##} {units[unitIndex]}";
    }
}
