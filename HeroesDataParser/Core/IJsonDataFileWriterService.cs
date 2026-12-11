namespace HeroesDataParser.Core;

public interface IJsonDataFileWriterService
{
    Task Write<TElement>(SortedDictionary<string, TElement> elementsById)
        where TElement : IElementObject;

    Task WriteToMapSpecific<TElement>(Map map, SortedDictionary<string, TElement> elementsById)
        where TElement : IElementObject;

    /// <summary>
    /// Writes the ability link data file. It does not depend on the locale, so its file name has no locale.
    /// </summary>
    /// <param name="idsByAbilLink">The <c>id</c>s of the ability links by their index.</param>
    /// <returns>A task that represents the write.</returns>
    Task WriteAbilLinks(SortedDictionary<int, string> idsByAbilLink);

    /// <summary>
    /// Writes the ability link data file of a map. It does not depend on the locale, so its file name has no locale.
    /// </summary>
    /// <param name="map">The map whose ability links they are.</param>
    /// <param name="idsByAbilLink">The <c>id</c>s of the ability links by their index, with the map loaded.</param>
    /// <returns>A task that represents the write.</returns>
    Task WriteAbilLinksToMapSpecific(Map map, SortedDictionary<int, string> idsByAbilLink);
}
