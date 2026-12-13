using Spectre.Console;
using Spectre.Console.Rendering;
using System.Globalization;

namespace HeroesDataParser.Display.Tests;

[TestClass]
public class ProgressSizeColumnTests
{
    [TestMethod]
    [DataRow(0D, 83246940D, "0 bytes / 79.39 MiB")]
    [DataRow(42068377D, 83246940D, "40.12 MiB / 79.39 MiB")]
    [DataRow(83246940D, 83246940D, "79.39 MiB / 79.39 MiB")]
    [DataRow(512D, 459625D, "512 bytes / 448.85 KiB")]
    public void Render_BytesAndTotal_DisplaysBothFormatted(double value, double maxValue, string expected)
    {
        // arrange
        CultureInfo culture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

        try
        {
            ProgressTask task = new(1, "Extracting", maxValue);
            task.Value = value;

            TestConsole console = new();

            // act
            console.Write(new ProgressSizeColumn().Render(RenderOptions.Create(console, console.Profile.Capabilities), task, TimeSpan.Zero));

            // assert
            console.Output.Should().Be(expected);
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    }
}
