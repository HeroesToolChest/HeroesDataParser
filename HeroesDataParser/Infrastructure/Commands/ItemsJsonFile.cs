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
    public static Task<JsonDocument?> Load(string filePath, ItemsType itemsType, ILogger logger, IAnsiConsole console)
    {
        return Load(filePath, x => GetItemsType(x) == itemsType, itemsType == ItemsType.Data ? "data" : "gamestrings", logger, console);
    }

    /// <summary>
    /// Loads a JSON data file that has a specific type of data. An error is logged and displayed if the file is not valid JSON or does not have the type of data.
    /// </summary>
    /// <param name="filePath">The path of the file.</param>
    /// <param name="dataType">The expected type of the data.</param>
    /// <param name="logger">The logger.</param>
    /// <param name="console">The console.</param>
    /// <returns>The document, or <see langword="null"/> if the file can't be used. The file is closed.</returns>
    public static Task<JsonDocument?> LoadData(string filePath, DataType dataType, ILogger logger, IAnsiConsole console)
    {
        return Load(filePath, x => GetItemsType(x) == ItemsType.Data && HasDataType(x, dataType), dataType.ToString(), logger, console);
    }

    /// <summary>
    /// Loads a JSON file that is either a data or a gamestrings file. An error is logged and displayed if the file is not valid JSON or is neither of them.
    /// </summary>
    /// <param name="filePath">The path of the file.</param>
    /// <param name="logger">The logger.</param>
    /// <param name="console">The console.</param>
    /// <returns>The document, or <see langword="null"/> if the file can't be used. The file is closed.</returns>
    public static Task<JsonDocument?> LoadAny(string filePath, ILogger logger, IAnsiConsole console)
    {
        return Load(filePath, x => GetItemsType(x) is ItemsType.Data or ItemsType.GameStrings, "data or gamestrings", logger, console);
    }

    /// <summary>
    /// Gets the type of the file.
    /// </summary>
    /// <param name="jsonDocument">The document of the file.</param>
    /// <returns>The type, or <see cref="ItemsType.Other"/> if it is not a data or a gamestrings file.</returns>
    public static ItemsType GetItemsType(JsonDocument jsonDocument)
    {
        if (jsonDocument.RootElement.ValueKind != JsonValueKind.Object ||
            !jsonDocument.RootElement.TryGetProperty(ElementConstants.RootMetaPropertyName, out JsonElement metaElement) ||
            metaElement.ValueKind != JsonValueKind.Object ||
            !metaElement.TryGetProperty(ElementConstants.ItemsTypePropertyName, out JsonElement itemsTypeElement) ||
            itemsTypeElement.ValueKind != JsonValueKind.String)
        {
            return ItemsType.Other;
        }

        string? itemsType = itemsTypeElement.GetString();

        if (string.Equals(itemsType, nameof(ItemsType.Data), StringComparison.OrdinalIgnoreCase))
            return ItemsType.Data;

        if (string.Equals(itemsType, nameof(ItemsType.GameStrings), StringComparison.OrdinalIgnoreCase))
            return ItemsType.GameStrings;

        return ItemsType.Other;
    }

    // the document must be a data file
    private static bool HasDataType(JsonDocument jsonDocument, DataType dataType)
    {
        return jsonDocument.RootElement.GetProperty(ElementConstants.RootMetaPropertyName).TryGetProperty("dataType", out JsonElement dataTypeElement) &&
            dataTypeElement.ValueKind == JsonValueKind.String &&
            string.Equals(dataTypeElement.GetString(), dataType.ToString(), StringComparison.OrdinalIgnoreCase);
    }

    private static async Task<JsonDocument?> Load(string filePath, Func<JsonDocument, bool> isExpected, string typeName, ILogger logger, IAnsiConsole console)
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

        if (isExpected(jsonDocument))
            return jsonDocument;

        logger.LogError("Not a {TypeName} file: {FilePath}", typeName, filePath);
        console.MarkupLineInterpolated($"[red]Not a {typeName} file: {filePath}[/]");

        // a JSON patch file is an array of operations
        if (jsonDocument.RootElement.ValueKind == JsonValueKind.Array)
            console.MarkupLine("[red]If it is a JSON patch file, create the full file first with the json-patch apply command[/]");

        jsonDocument.Dispose();

        return null;
    }
}
