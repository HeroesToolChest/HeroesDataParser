using Spectre.Console;

namespace HeroesDataParser.Display.Tests;

[TestClass]
public class ParsingContextFormatterTests
{
    [TestMethod]
    [DataRow(null, "[enus|(base)]")]
    [DataRow("Alterac Pass", "[enus|Alterac Pass]")]
    [DataRow("Map [One]", "[enus|Map [One]]")]
    public void GetTag_MapTitle_DisplaysLocaleAndMap(string? mapTitle, string expected)
    {
        // act
        string tag = ParsingContextFormatter.GetTag(StormLocale.ENUS, mapTitle);

        // assert
        Markup.Remove(tag).Should().Be(expected);
    }

    [TestMethod]
    public void GetTag_NoMap_DisplaysLocale()
    {
        // act
        string tag = ParsingContextFormatter.GetTag(StormLocale.ENUS);

        // assert
        Markup.Remove(tag).Should().Be("[enus]");
    }

    [TestMethod]
    [DataRow(StormLocale.ENUS, "[ Map: Map [One] ... 3 of 35 ] ENUS (1 of 2)")]
    [DataRow(StormLocale.FRFR, "[ Map: Map [One] ... 3 of 35 ] FRFR (2 of 2)")]
    [DataRow(StormLocale.KOKR, "[ Map: Map [One] ... 3 of 35 ] KOKR")]
    public void GetMapHeader_Locale_DisplaysMapAndLocaleProgress(StormLocale locale, string expected)
    {
        // act
        string header = ParsingContextFormatter.GetMapHeader("Map [One]", 3, 35, locale, [StormLocale.ENUS, StormLocale.FRFR]);

        // assert
        Markup.Remove(header).Should().Be(expected);
    }
}
