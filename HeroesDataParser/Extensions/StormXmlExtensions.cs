using System.Diagnostics.CodeAnalysis;

namespace HeroesDataParser.Extensions;

/// <summary>
/// Helpers for reading the members of the <see cref="StormXmlElement"/>s. Member names are case-sensitive.
/// </summary>
public static class StormXmlExtensions
{
    extension(StormXmlMember member)
    {
        /// <summary>
        /// Gets the value of a member (an attribute or a single element's <c>value</c> attribute), if it has one.
        /// </summary>
        /// <param name="name">The name of the member. Is case-sensitive.</param>
        /// <param name="value">The value of the member.</param>
        /// <returns><see langword="true"/> if the member exists and has a value.</returns>
        public bool TryGetMemberValue(string name, out StormXmlValue value)
        {
            if (member.TryGetMember(name, out StormXmlArray? stormXmlArray) && stormXmlArray.Value.HasValue)
            {
                value = stormXmlArray.Value;
                return true;
            }

            value = default;
            return false;
        }

        /// <summary>
        /// Gets the items of an array member, in order, along with their indexes.
        /// </summary>
        /// <param name="name">The name of the member. Is case-sensitive.</param>
        /// <returns>The items of the array, or an empty collection if the member does not exist or is not an array.</returns>
        public IEnumerable<(string Index, StormXmlMember Item)> GetArrayItems(string name)
        {
            if (!member.TryGetMember(name, out StormXmlArray? stormXmlArray))
                return [];

            return stormXmlArray.GetItems();
        }
    }

    extension(StormXmlElement element)
    {
        /// <summary>
        /// Gets the value of a top level member (an attribute or a single element's <c>value</c> attribute), if it has one.
        /// </summary>
        /// <param name="name">The name of the member. Is case-sensitive.</param>
        /// <param name="value">The value of the member.</param>
        /// <returns><see langword="true"/> if the member exists and has a value.</returns>
        public bool TryGetMemberValue(string name, out StormXmlValue value) => element.Members.TryGetMemberValue(name, out value);

        /// <summary>
        /// Gets a top level member.
        /// </summary>
        /// <param name="name">The name of the member. Is case-sensitive.</param>
        /// <param name="stormXmlArray">The member.</param>
        /// <returns><see langword="true"/> if the member exists.</returns>
        public bool TryGetMember(string name, [NotNullWhen(true)] out StormXmlArray? stormXmlArray) => element.Members.TryGetMember(name, out stormXmlArray);

        /// <summary>
        /// Gets the items of a top level array member, in order, along with their indexes.
        /// </summary>
        /// <param name="name">The name of the member. Is case-sensitive.</param>
        /// <returns>The items of the array, or an empty collection if the member does not exist or is not an array.</returns>
        public IEnumerable<(string Index, StormXmlMember Item)> GetArrayItems(string name) => element.Members.GetArrayItems(name);

        /// <summary>
        /// Gets a value indicating whether the element is the given class element (e.g. <c>CUnit</c>).
        /// </summary>
        /// <param name="elementName">The element name, with its type letter (e.g. <c>CUnit</c>).</param>
        /// <returns><see langword="true"/> if the element is <paramref name="elementName"/>.</returns>
        public bool IsElement(string elementName) => element.ElementNameWithDeclaration.Equals(elementName, StringComparison.Ordinal);
    }

    extension(StormXmlArray stormXmlArray)
    {
        /// <summary>
        /// Gets the items of the array, in order, along with their indexes.
        /// </summary>
        /// <returns>The items of the array, or an empty collection if it is not an array.</returns>
        public IEnumerable<(string Index, StormXmlMember Item)> GetItems()
        {
            foreach (string index in stormXmlArray.GetIndexes())
            {
                if (stormXmlArray.TryGetByIndex(index, out StormXmlMember? item))
                    yield return (index, item);
            }
        }

        /// <summary>
        /// Gets the values of the items of the array that have a value, in order.
        /// </summary>
        /// <returns>The values of the items.</returns>
        public IEnumerable<StormXmlValue> GetItemValues()
        {
            foreach ((_, StormXmlMember item) in stormXmlArray.GetItems())
            {
                if (item.Value.HasValue)
                    yield return item.Value;
            }
        }

        /// <summary>
        /// Gets the value of a member of the single underlying member, if it has one.
        /// </summary>
        /// <param name="name">The name of the member. Is case-sensitive.</param>
        /// <param name="value">The value of the member.</param>
        /// <returns><see langword="true"/> if the member exists and has a value.</returns>
        public bool TryGetMemberValue(string name, out StormXmlValue value)
        {
            if (stormXmlArray.TryGetMember(name, out StormXmlArray? member) && member.Value.HasValue)
            {
                value = member.Value;
                return true;
            }

            value = default;
            return false;
        }

        /// <summary>
        /// Gets a member whether this is a single member or an array, in which case the last item that has the member is used.
        /// For elements that can be written both with and without an <c>index</c> attribute.
        /// </summary>
        /// <param name="name">The name of the member. Is case-sensitive.</param>
        /// <param name="member">The member.</param>
        /// <returns><see langword="true"/> if the member was found.</returns>
        public bool TryGetMemberOfAny(string name, [NotNullWhen(true)] out StormXmlArray? member)
        {
            if (!stormXmlArray.IsArray)
                return stormXmlArray.TryGetMember(name, out member);

            foreach ((_, StormXmlMember item) in stormXmlArray.GetItems().Reverse())
            {
                if (item.TryGetMember(name, out member))
                    return true;
            }

            member = null;
            return false;
        }

        /// <summary>
        /// Gets the value of this member. If it has none of its own, the value of its only item (if it is an array with one item)
        /// or the value of its <c>Value</c> child element is used instead.
        /// </summary>
        /// <param name="value">The value.</param>
        /// <returns><see langword="true"/> if a value was found.</returns>
        public bool TryGetResolvedValue(out StormXmlValue value)
        {
            if (stormXmlArray.Value.HasValue)
            {
                value = stormXmlArray.Value;
                return true;
            }

            if (stormXmlArray.IsArray)
            {
                IReadOnlyList<string> indexes = stormXmlArray.GetIndexes();

                if (indexes.Count == 1 && stormXmlArray.TryGetIndexValue(indexes[0], out value))
                    return true;
            }
            else if (stormXmlArray.TryGetMemberValue("Value", out value))
            {
                return true;
            }

            value = default;
            return false;
        }

        /// <summary>
        /// Gets the item at an index and its value, if it has one.
        /// </summary>
        /// <param name="index">The index.</param>
        /// <param name="value">The value of the item.</param>
        /// <returns><see langword="true"/> if the item exists and has a value.</returns>
        public bool TryGetIndexValue(string index, out StormXmlValue value)
        {
            if (stormXmlArray.TryGetByIndex(index, out StormXmlMember? item) && item.Value.HasValue)
            {
                value = item.Value;
                return true;
            }

            value = default;
            return false;
        }
    }
}
