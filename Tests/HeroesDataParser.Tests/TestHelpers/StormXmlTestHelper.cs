namespace HeroesDataParser.Tests.TestHelpers;

public static class StormXmlTestHelper
{
    /// <summary>
    /// Determines if a member is the array item at a field of an element (e.g. <c>CardLayouts[0].LayoutButtons[24]</c>).
    /// The merged elements are cached, so the same member instance is what the parsers are given.
    /// </summary>
    /// <param name="member">The member to check.</param>
    /// <param name="heroesLoader">The loader the element is from.</param>
    /// <param name="catalogName">The catalog name of the element (e.g. <c>Unit</c>).</param>
    /// <param name="id">The id of the element.</param>
    /// <param name="field">The field of the array item, each part with an index (e.g. <c>CardLayouts[0].LayoutButtons[24]</c>).</param>
    /// <returns><see langword="true"/> if <paramref name="member"/> is the array item at <paramref name="field"/>.</returns>
    public static bool IsMemberAt(StormXmlMember? member, HeroesLoader heroesLoader, string catalogName, string id, string field)
    {
        return member is not null && ReferenceEquals(member, GetMember(heroesLoader, catalogName, id, field));
    }

    /// <summary>
    /// Gets the array item at a field of an element (e.g. <c>CardLayouts[0].LayoutButtons[24]</c>).
    /// </summary>
    /// <param name="heroesLoader">The loader the element is from.</param>
    /// <param name="catalogName">The catalog name of the element (e.g. <c>Unit</c>).</param>
    /// <param name="id">The id of the element.</param>
    /// <param name="field">The field of the array item, each part with an index (e.g. <c>CardLayouts[0].LayoutButtons[24]</c>).</param>
    /// <returns>The array item.</returns>
    public static StormXmlMember GetMember(HeroesLoader heroesLoader, string catalogName, string id, string field)
    {
        StormXmlMember member = heroesLoader.StormCatalog.GetElement(catalogName, id).Members;

        foreach (string part in field.Split('.'))
        {
            int indexStart = part.IndexOf('[');
            string name = part[..indexStart];
            string index = part[(indexStart + 1)..^1];

            member = member.GetMember(name).GetByIndex(index);
        }

        return member;
    }
}
