using System.Globalization;

namespace HeroesDataParser.Display.Tests;

[TestClass]
public class FileSizeFormatterTests
{
    [TestMethod]
    [DataRow(0L, "0 bytes")]
    [DataRow(1L, "1 bytes")]
    [DataRow(1023L, "1,023 bytes")]
    [DataRow(1024L, "1 KiB")]
    [DataRow(1536L, "1.5 KiB")]
    [DataRow(459625L, "448.85 KiB")]
    [DataRow(1048064L, "1023.5 KiB")]
    [DataRow(1048570L, "1023.99 KiB")] // 1023.994 KiB
    [DataRow(1048571L, "1 MiB")] // 1023.995 KiB, which rounds to 1024
    [DataRow(1048575L, "1 MiB")] // 1023.999 KiB
    [DataRow(1048576L, "1 MiB")]
    [DataRow(1073741823L, "1 GiB")] // 1023.999 MiB
    [DataRow(1073741824L, "1 GiB")]
    [DataRow(1099511627776L, "1 TiB")]
    [DataRow(1125899906842623L, "1024 TiB")] // TiB is the largest unit
    [DataRow(1125899906842624L, "1024 TiB")]
    public void Format_Bytes_ReturnsSizeInLargestUnit(long bytes, string expected)
    {
        // arrange
        CultureInfo culture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

        try
        {
            // act
            string result = FileSizeFormatter.Format(bytes);

            // assert
            result.Should().Be(expected);
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    }
}
