using Heroes.Element;

namespace HeroesDataParser.Infrastructure.Commands.JsonFilePatchCommands;

public class JsonApplyService : IJsonApplyService
{
    private readonly ILogger<JsonApplyService> _logger;
    private readonly JsonApplyOptions _options;
    private readonly IAnsiConsole _console;
    private readonly IJsonSerializerOptionService _jsonSerializerOptionService;

    private readonly JsonSerializerOptions _jsonSerializerOptions;
    private readonly JsonSerializerOptions _dataOnlyJsonSerializerOptions;

    public JsonApplyService(
        ILogger<JsonApplyService> logger,
        IOptions<JsonApplyOptions> options,
        IAnsiConsole console,
        IJsonSerializerOptionService jsonSerializerOptionService)
    {
        _logger = logger;
        _options = options.Value;
        _console = console;
        _jsonSerializerOptionService = jsonSerializerOptionService;
        _jsonSerializerOptions = new(_jsonSerializerOptionService.GeneralJsonSerializerOptions);
        _dataOnlyJsonSerializerOptions = new(_jsonSerializerOptionService.GeneralJsonSerializerOptions);
    }

    public async Task<bool> ApplyJsonPatch()
    {
        SetSerializationOptions();

        _logger.LogInformation("Applying JSON patch from {PatchFilePath} to {JsonFilePath}", _options.JsonPatchFilePath, _options.JsonFilePath);

        JsonPatch? patch = await GetPatchFile();
        if (patch is null)
            return false;

        JsonDocument? originalDocument = await GetOriginalAsJsonDocument();
        if (originalDocument is null)
            return false;

        ItemsType? itemsType = GetItemsType(originalDocument);
        if (itemsType is null)
            return false;

        if (itemsType == ItemsType.Data)
        {
            LocalizedTextOption localizedTextOption = GetLocalizedTextOption(originalDocument);
            SetDataOnlySerializationOptions(localizedTextOption);
        }

        JsonDocument? patchedDocument;

        try
        {
            patchedDocument = patch.Apply(originalDocument);
        }
        catch (InvalidOperationException ex)
        {
            // e.g. the patch changes an item that the file does not have
            _logger.LogError(ex, "The patch {PatchFilePath} does not fit the JSON file {JsonFilePath}", _options.JsonPatchFilePath, _options.JsonFilePath);
            _console.MarkupLineInterpolated($"[red]The patch does not fit the JSON file: {ex.Message}[/]");
            _console.MarkupLine("[red]Use the JSON file that the patch was created from[/]");
            return false;
        }

        if (patchedDocument is null)
        {
            _logger.LogError("Failed to apply JSON patch, result is null");
            _console.MarkupLine("[red]Failed to apply JSON patch, result is null[/]");
            return false;
        }

        if (!await ProcessPatchResult(itemsType.Value, patchedDocument))
            return false;

        return DeletePatchFile();
    }

    private async Task CreateReserializedData(JsonDocument jsonDocument)
    {
        MetaDataProperties metaDataProperties = jsonDocument.RootElement.GetProperty(ElementConstants.RootMetaPropertyName).Deserialize<MetaDataProperties>(_dataOnlyJsonSerializerOptions)!;

        if (metaDataProperties.DataType == DataType.AbilLinkData)
        {
            await CreateReserializedAbilLinkData(jsonDocument);

            return;
        }

        SortedDictionary<string, object> itemObjects = new(StringComparer.Ordinal);
        Type elementType = DataDocument.Load(jsonDocument).ElementType;

        foreach (JsonProperty property in jsonDocument.RootElement.GetProperty(ElementConstants.ItemsPropertyName).EnumerateObject())
        {
            object? @object = property.Value.Deserialize(elementType, _dataOnlyJsonSerializerOptions);
            if (@object is null)
                continue;

            ((IElementObjectSetter)@object).SetId(property.Name);

            itemObjects.Add(property.Name, @object);
        }

        RootJsonDataElement rootJsonElement = new()
        {
            MetaDataProperties = metaDataProperties,
            Items = itemObjects,
        };

        CreateDirectory();

        await using FileStream stream = File.Create(_options.OutputFilePath);
        await JsonSerializer.SerializeAsync(stream, rootJsonElement, _dataOnlyJsonSerializerOptions);

        DisplaySuccess();
    }

    // the ability links are keyed by their index, so they are sorted as numbers, the same as when the file is created
    private async Task CreateReserializedAbilLinkData(JsonDocument jsonDocument)
    {
        RootAbilLinkDataElement rootAbilLinkDataElement = jsonDocument.RootElement.Deserialize<RootAbilLinkDataElement>(_dataOnlyJsonSerializerOptions)!;

        CreateDirectory();

        await using FileStream stream = File.Create(_options.OutputFilePath);
        await JsonSerializer.SerializeAsync(stream, rootAbilLinkDataElement, _dataOnlyJsonSerializerOptions);

        DisplaySuccess();
    }

    private async Task CreateReserializedGameString(JsonDocument jsonDocument)
    {
        RootJsonGameStringElement? rootJsonGameStringElement = jsonDocument.RootElement.Deserialize<RootJsonGameStringElement>(_jsonSerializerOptions);

        CreateDirectory();

        await using FileStream stream = File.Create(_options.OutputFilePath);
        await JsonSerializer.SerializeAsync(stream, rootJsonGameStringElement, _jsonSerializerOptions);

        DisplaySuccess();
    }

    private async Task<JsonPatch?> GetPatchFile()
    {
        JsonPatch? jsonPatch;

        using FileStream jsonPatchFileStream = File.OpenRead(_options.JsonPatchFilePath);

        try
        {
            jsonPatch = await JsonSerializer.DeserializeAsync<JsonPatch>(jsonPatchFileStream);

            if (jsonPatch is null)
            {
                _logger.LogError("Deserialize JSON patch from {PatchFilePath} to null", _options.JsonPatchFilePath);
                DisplayJsonFailed();
                return null;
            }
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Failed to deserialize JSON patch from {PatchFilePath}", _options.JsonPatchFilePath);
            DisplayJsonFailed();
            return null;
        }

        return jsonPatch;
    }

    private async Task<JsonDocument?> GetOriginalAsJsonDocument()
    {
        using FileStream jsonFileStream = File.OpenRead(_options.JsonFilePath);
        try
        {
            return await JsonDocument.ParseAsync(jsonFileStream);
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Failed to parse JSON file from {JsonFilePath}", _options.JsonFilePath);
            _console.MarkupLineInterpolated($"[red]Failed to parse JSON file from {_options.JsonFilePath}[/]");
            return null;
        }
    }

    private ItemsType? GetItemsType(JsonDocument jsonDocument)
    {
        if (!jsonDocument.RootElement.TryGetProperty(ElementConstants.RootMetaPropertyName, out JsonElement metaJsonElement))
        {
            _logger.LogError("Missing '{PropertyName}' property in JSON", ElementConstants.RootMetaPropertyName);
            _console.MarkupLine($"[red]Missing '{ElementConstants.RootMetaPropertyName}' property in JSON[/]");
            return null;
        }

        MetaProperties metaProperties = metaJsonElement.Deserialize<MetaProperties>(_jsonSerializerOptions)!;

        if (metaProperties.ItemsType != ItemsType.Data && metaProperties.ItemsType != ItemsType.GameStrings)
        {
            _logger.LogError("Not a valid '{PropertyName}' value in JSON: {ItemsType}", ElementConstants.ItemsTypePropertyName, metaProperties.ItemsType);
            _console.MarkupInterpolated($"[red]Not a valid '{ElementConstants.ItemsTypePropertyName}' value in JSON: {metaProperties.ItemsType}[/]");
            return null;
        }

        return metaProperties.ItemsType;
    }

    private async Task<bool> ProcessPatchResult(ItemsType itemsType, JsonDocument jsonDocument)
    {
        if (itemsType == ItemsType.Data)
        {
            await CreateReserializedData(jsonDocument);
        }
        else if (itemsType == ItemsType.GameStrings)
        {
            await CreateReserializedGameString(jsonDocument);
        }
        else
        {
            _logger.LogError("Unsupported itemsType: {ItemsType}", itemsType);
            _console.MarkupLine($"[red]Unsupported itemsType: {itemsType}[/]");

            return false;
        }

        return true;
    }

    // returns false if the patch file was selected to be deleted and could not be
    private bool DeletePatchFile()
    {
        if (_options.DeletePatchFile)
        {
            try
            {
                File.Delete(_options.JsonPatchFilePath);
                _logger.LogInformation("Deleted JSON patch file at {PatchFilePath}", _options.JsonPatchFilePath);
                _console.MarkupLineInterpolated($"Deleted JSON patch file at {_options.JsonPatchFilePath}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to delete JSON patch file at {PatchFilePath}", _options.JsonPatchFilePath);
                _console.MarkupLineInterpolated($"[red]Failed to delete JSON patch file at {_options.JsonPatchFilePath}[/]");

                return false;
            }
        }

        return true;
    }

    private void DisplayJsonFailed()
    {
        _console.MarkupLine("[red]Not a valid JSON patch[/]");
    }

    private void DisplaySuccess()
    {
        _logger.LogInformation("JSON patch applied successfully. Output saved to {OutputFilePath}", _options.OutputFilePath);
        _console.MarkupLineInterpolated($"JSON patch applied successfully. Output saved to {_options.OutputFilePath}");
    }

    private void CreateDirectory()
    {
        string? directoryName = Path.GetDirectoryName(_options.OutputFilePath);
        if (!string.IsNullOrEmpty(directoryName))
            Directory.CreateDirectory(directoryName);
    }

    private void SetSerializationOptions()
    {
        _jsonSerializerOptions.WriteIndented = _options.JsonIndent;
        _jsonSerializerOptions.Converters.Add(new GameStringTextConverter(new GameStringTextConverterOptions() { GameStringTextType = GameStringTextType.RawText }));
        _jsonSerializerOptions.Converters.Add(new GameStringItemDictionaryConverter());
        _jsonSerializerOptions.TypeInfoResolver = new HeroesElementResolver()
        {
            Modifiers =
            {
                typeInfo => JsonTypeInfoModifiers.SerializationModifiers(typeInfo, LocalizedTextOption.None, []),
            },
        };
    }

    private LocalizedTextOption GetLocalizedTextOption(JsonDocument jsonDocument)
    {
        MetaDataProperties metaDataProperties = jsonDocument.RootElement.GetProperty(ElementConstants.RootMetaPropertyName).Deserialize<MetaDataProperties>(_jsonSerializerOptions)!;

        return metaDataProperties.LocalizedText == LocalizedText.None ? LocalizedTextOption.None : LocalizedTextOption.Extract;
    }

    private void SetDataOnlySerializationOptions(LocalizedTextOption localizedTextOption)
    {
        _dataOnlyJsonSerializerOptions.WriteIndented = _options.JsonIndent;
        _dataOnlyJsonSerializerOptions.Converters.Add(new GameStringTextConverter(new GameStringTextConverterOptions() { GameStringTextType = GameStringTextType.RawText }));
        _dataOnlyJsonSerializerOptions.Converters.Add(new GameStringItemDictionaryConverter());
        _dataOnlyJsonSerializerOptions.TypeInfoResolver = new HeroesElementResolver()
        {
            Modifiers =
            {
                typeInfo => JsonTypeInfoModifiers.SerializationModifiers(typeInfo, localizedTextOption, []),
            },
        };
    }
}
