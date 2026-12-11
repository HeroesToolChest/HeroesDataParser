namespace HeroesDataParser.Core;

public interface IAbilLinkParser
{
    /// <summary>
    /// Gets the data object type (AbilLink).
    /// </summary>
    string DataObjectType { get; }

    /// <summary>
    /// Gets the <c>id</c>s of the ability links by their index, from the loaded base and map <c>stormmods</c>, not the custom ones.
    /// An index that has no <c>id</c> (the default element of each ability class) is left out.
    /// </summary>
    /// <returns>The <c>id</c>s of the ability links by their index, sorted by the index.</returns>
    SortedDictionary<int, string> Parse();
}
