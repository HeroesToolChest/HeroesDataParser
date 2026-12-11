namespace HeroesDataParser.Extensions;

/// <summary>
/// Helpers for the <see cref="JsonDocument"/> of a data file.
/// </summary>
public static class DataJsonDocumentExtensions
{
    extension(JsonDocument jsonDocument)
    {
        /// <summary>
        /// Gets whether the data file is ability link data (<see cref="DataType.AbilLinkData"/>), which has no text and whose items are not elements.
        /// </summary>
        /// <returns><see langword="true"/> if the <c>dataType</c> of the <c>meta</c> is <see cref="DataType.AbilLinkData"/>.</returns>
        public bool IsAbilLinkData()
        {
            return jsonDocument.RootElement.ValueKind == JsonValueKind.Object &&
                jsonDocument.RootElement.TryGetProperty(ElementConstants.RootMetaPropertyName, out JsonElement metaElement) &&
                metaElement.ValueKind == JsonValueKind.Object &&
                metaElement.TryGetProperty("dataType", out JsonElement dataTypeElement) &&
                dataTypeElement.ValueKind == JsonValueKind.String &&
                string.Equals(dataTypeElement.GetString(), nameof(DataType.AbilLinkData), StringComparison.OrdinalIgnoreCase);
        }
    }
}
