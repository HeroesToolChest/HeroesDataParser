namespace HeroesDataParser.Display;

/// <summary>
/// Formats the locale and the map that console output is for, as Spectre markup.
/// </summary>
public static class ParsingContextFormatter
{
    // the same name the result summary gives the data that is not map specific
    private const string BaseName = "(base)";

    /// <summary>
    /// Formats the tag that starts a line of output, such as <c>[enus|Alterac Pass]</c>.
    /// </summary>
    /// <param name="locale">The locale being parsed.</param>
    /// <param name="mapTitle">The title of the map being parsed, or <see langword="null"/> when it is the base data.</param>
    /// <returns>The markup of the tag.</returns>
    public static string GetTag(StormLocale locale, string? mapTitle) =>
        $"[grey][[{locale.ToString().ToLowerInvariant()}|{Markup.Escape(mapTitle ?? BaseName)}]][/]";

    /// <summary>
    /// Formats the tag that starts a line of output that names the map itself, such as <c>[enus]</c>.
    /// </summary>
    /// <param name="locale">The locale being parsed.</param>
    /// <returns>The markup of the tag.</returns>
    public static string GetTag(StormLocale locale) => $"[grey][[{locale.ToString().ToLowerInvariant()}]][/]";

    /// <summary>
    /// Formats the header of a map, such as <c>[ Map: Alterac Pass ... 1 of 35 ] ENUS (1 of 12)</c>.
    /// </summary>
    /// <param name="mapTitle">The title of the map.</param>
    /// <param name="mapNumber">The position of the map, starting at 1.</param>
    /// <param name="mapCount">The number of maps.</param>
    /// <param name="locale">The locale being parsed.</param>
    /// <param name="locales">The locales of the run, in the order they are parsed.</param>
    /// <returns>The markup of the header.</returns>
    public static string GetMapHeader(string mapTitle, int mapNumber, int mapCount, StormLocale locale, IReadOnlyCollection<StormLocale> locales)
    {
        int localeNumber = locales.TakeWhile(x => x != locale).Count() + 1;
        string localeProgress = localeNumber <= locales.Count ? $" [LightSkyBlue3_1]({localeNumber} of {locales.Count})[/]" : string.Empty;

        return $"[[ [DarkSeaGreen2]Map: {Markup.Escape(mapTitle)}[/] ... [LightSkyBlue3_1]{mapNumber} of {mapCount}[/] ]] [DarkSeaGreen3_1]{locale}[/]{localeProgress}";
    }
}
