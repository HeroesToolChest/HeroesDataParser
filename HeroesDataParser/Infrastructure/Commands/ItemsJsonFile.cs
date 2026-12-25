namespace HeroesDataParser.Infrastructure.Commands;

/// <summary>
/// Loads the data and gamestrings JSON files that are provided to a command.
/// </summary>
internal static class ItemsJsonFile
{
    /// <summary>
    /// Loads a JSON file. An error is logged and displayed if the file is not valid JSON or is not of the expected type.
    /// </summary>
    /// <param name="filePath">The path of the file.</param>
    /// <param name="itemsType">The expected type of the file, either <see cref="ItemsType.Data"/> or <see cref="ItemsType.GameStrings"/>.</param>
    /// <param name="logger">The logger.</param>
    /// <param name="console">The console.</param>
    /// <returns>The document, or <see langword="null"/> if the file can't be used. The file is closed.</returns>
    public static async Task<JsonDocument?> Load(string filePath, ItemsType itemsType, ILogger logger, IAnsiConsole console)
    {
        JsonDocument jsonDocument;

        try
        {
            using FileStream fileStream = File.OpenRead(filePath);
            jsonDocument = await JsonDocument.ParseAsync(fileStream);
        }
        catch (JsonException ex)
        {
            logger.LogError(ex, "Failed to parse JSON file from {FilePath}", filePath);
            console.MarkupLineInterpolated($"[red]Failed to parse JSON file from {filePath}[/]");

            return null;
        }

        if (IsItemsType(jsonDocument.RootElement, itemsType))
            return jsonDocument;

        string typeName = itemsType == ItemsType.Data ? "data" : "gamestrings";

        logger.LogError("Not a {TypeName} file: {FilePath}", typeName, filePath);
        console.MarkupLineInterpolated($"[red]Not a {typeName} file: {filePath}[/]");

        // a JSON patch file is an array of operations
        if (jsonDocument.RootElement.ValueKind == JsonValueKind.Array)
            console.MarkupLine("[red]If it is a JSON patch file, create the full file first with the json-patch apply command[/]");

        jsonDocument.Dispose();

        return null;
    }

    private static bool IsItemsType(JsonElement rootElement, ItemsType itemsType)
    {
        return rootElement.ValueKind == JsonValueKind.Object &&
            rootElement.TryGetProperty(ElementConstants.RootMetaPropertyName, out JsonElement metaElement) &&
            metaElement.ValueKind == JsonValueKind.Object &&
            metaElement.TryGetProperty(ElementConstants.ItemsTypePropertyName, out JsonElement itemsTypeElement) &&
            itemsTypeElement.ValueKind == JsonValueKind.String &&
            string.Equals(itemsTypeElement.GetString(), itemsType.ToString(), StringComparison.OrdinalIgnoreCase);
    }
}
