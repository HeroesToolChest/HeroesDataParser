using Heroes.Element;

namespace HeroesDataParser.Infrastructure.Commands.GameStringTextCommands;

public class GameStringTextFormatService : IGameStringTextUpdateService
{
    private const string GameStringTextPropertyName = "gameStringText";

    private readonly ILogger<GameStringTextFormatService> _logger;
    private readonly GameStringTextFormatOptions _options;
    private readonly IAnsiConsole _console;
    private readonly IJsonSerializerOptionService _jsonSerializerOptionService;

    private readonly JsonSerializerOptions _jsonSerializerOptions;

    public GameStringTextFormatService(
        ILogger<GameStringTextFormatService> logger,
        IOptions<GameStringTextFormatOptions> options,
        IAnsiConsole console,
        IJsonSerializerOptionService jsonSerializerOptionService)
    {
        _logger = logger;
        _options = options.Value;
        _console = console;
        _jsonSerializerOptionService = jsonSerializerOptionService;
        _jsonSerializerOptions = new(_jsonSerializerOptionService.GeneralJsonSerializerOptions);
    }

    public async Task<bool> FormatGameStringText()
    {
        SetSerializationOptions();

        // the file is closed by now, so it can be overwritten
        using JsonDocument? jsonDocument = await ItemsJsonFile.LoadAny(_options.FilePath, _logger, _console);
        if (jsonDocument is null)
            return false;

        ItemsType itemsType = ItemsJsonFile.GetItemsType(jsonDocument);

        if (itemsType == ItemsType.Data && jsonDocument.IsAbilLinkData())
        {
            _logger.LogInformation("The provided data file is ability link data, which has no gamestrings");
            _console.MarkupLine("The provided data file is ability link data, no gamestrings to update");
            return true;
        }

        // the gamestrings are already extracted, so there is nothing to format
        if (itemsType == ItemsType.Data && !ValidateLocalizedText(jsonDocument))
            return true;

        if (!HasGameStringTextProperty(jsonDocument))
            return false;

        if (itemsType == ItemsType.Data)
        {
            RootJsonDataElement rootJsonDataElement = await UpdateDataFile(jsonDocument);

            using FileStream stream = GetNewFileStream();
            await JsonSerializer.SerializeAsync(stream, rootJsonDataElement, _jsonSerializerOptions);

            if (_options.IsNewFile)
            {
                _logger.LogInformation("New formatted data file created at {OutputFilePath}", _options.OutputFilePath);
                _console.MarkupInterpolated($"New formatted data file created at {_options.OutputFilePath}");
            }
            else
            {
                _logger.LogInformation("Updated formatted data file at {OutputFilePath}", _options.OutputFilePath);
                _console.MarkupInterpolated($"Updated formatted data file at {_options.OutputFilePath}");
            }
        }
        else if (itemsType == ItemsType.GameStrings)
        {
            RootJsonGameStringElement rootJsonGameStringElement = await UpdateGameStringsFile(jsonDocument);

            using FileStream stream = GetNewFileStream();
            await JsonSerializer.SerializeAsync(stream, rootJsonGameStringElement, _jsonSerializerOptions);

            if (_options.IsNewFile)
            {
                _logger.LogInformation("New formatted gamestring file created at {OutputFilePath}", _options.OutputFilePath);
                _console.MarkupInterpolated($"New formatted gamestring file created at {_options.OutputFilePath}");
            }
            else
            {
                _logger.LogInformation("Updated formatted gamestring file at {OutputFilePath}", _options.OutputFilePath);
                _console.MarkupInterpolated($"Updated formatted gamestring file at {_options.OutputFilePath}");
            }
        }
        else
        {
            _logger.LogError("Unsupported itemsType: {ItemsType}", itemsType);
            _console.MarkupLine($"[red]Unsupported itemsType: {itemsType}[/]");

            return false;
        }

        return true;
    }

    // the values can only change if the names are preserved, as otherwise there are no hlt-name attributes to remove
    private static void UpdateFontVars(FontVars fontVars, GameStringTextHltRemoveMode removeMode)
    {
        if (removeMode == GameStringTextHltRemoveMode.None || !fontVars.Preserved)
            return;

        fontVars.Preserved = false;

        if (removeMode == GameStringTextHltRemoveMode.RemoveAndUndo)
            fontVars.Replaced = false;
    }

    private async Task<RootJsonDataElement> UpdateDataFile(JsonDocument jsonDocument)
    {
        MetaDataProperties metaDataProperties = jsonDocument.RootElement.GetProperty(ElementConstants.RootMetaPropertyName).Deserialize<MetaDataProperties>(_jsonSerializerOptions)!;
        metaDataProperties.GameStringTextProperties!.GameStringTextType = _options.GameStringTextType;

        // otherwise it stays the same, since formatting can't add the level expressions
        if (_options.RemoveLevelExpressions)
            metaDataProperties.GameStringTextProperties.HasLevelExpressions = false;

        UpdateFontVars(metaDataProperties.GameStringTextProperties.ConstantVars, _options.GameStringTextHltConstantRemoveMode);
        UpdateFontVars(metaDataProperties.GameStringTextProperties.StyleVars, _options.GameStringTextHltStyleRemoveMode);

        SortedDictionary<string, object> itemObjects = new(StringComparer.Ordinal);
        Type elementType = DataDocument.Load(jsonDocument).ElementType;

        foreach (JsonProperty property in jsonDocument.RootElement.GetProperty(ElementConstants.ItemsPropertyName).EnumerateObject())
        {
            object? @object = property.Value.Deserialize(elementType, _jsonSerializerOptions);
            if (@object is null)
                continue;

            ((IElementObjectSetter)@object).SetId(property.Name);

            itemObjects.Add(property.Name, @object);
        }

        return new RootJsonDataElement()
        {
            MetaDataProperties = metaDataProperties,
            Items = itemObjects,
        };
    }

    private async Task<RootJsonGameStringElement> UpdateGameStringsFile(JsonDocument jsonDocument)
    {
        RootJsonGameStringElement rootJsonGameStringElement = jsonDocument.RootElement.Deserialize<RootJsonGameStringElement>(_jsonSerializerOptions)!;

        rootJsonGameStringElement.MetaGameStringProperties.GameStringTextProperties!.GameStringTextType = _options.GameStringTextType;

        // otherwise it stays the same, since formatting can't add the level expressions
        if (_options.RemoveLevelExpressions)
            rootJsonGameStringElement.MetaGameStringProperties.GameStringTextProperties.HasLevelExpressions = false;

        UpdateFontVars(rootJsonGameStringElement.MetaGameStringProperties.GameStringTextProperties.ConstantVars, _options.GameStringTextHltConstantRemoveMode);
        UpdateFontVars(rootJsonGameStringElement.MetaGameStringProperties.GameStringTextProperties.StyleVars, _options.GameStringTextHltStyleRemoveMode);

        return rootJsonGameStringElement;
    }

    private bool HasGameStringTextProperty(JsonDocument jsonDocument)
    {
        if (jsonDocument.RootElement.GetProperty(ElementConstants.RootMetaPropertyName).TryGetProperty(GameStringTextPropertyName, out JsonElement element) && element.ValueKind == JsonValueKind.Object)
            return true;

        _logger.LogError("Missing '{PropertyName}' property in '{MetaPropertyName}'", GameStringTextPropertyName, ElementConstants.RootMetaPropertyName);
        _console.MarkupLine($"[red]Missing '{GameStringTextPropertyName}' property in '{ElementConstants.RootMetaPropertyName}'[/]");
        return false;
    }

    private bool ValidateLocalizedText(JsonDocument jsonDocument)
    {
        MetaDataProperties metaDataProperties = jsonDocument.RootElement.GetProperty(ElementConstants.RootMetaPropertyName).Deserialize<MetaDataProperties>(_jsonSerializerOptions)!;

        if (metaDataProperties.LocalizedText == LocalizedText.Extracted)
        {
            _logger.LogInformation("'{PropertyName}' value in JSON is '{LocalizedTextOption}'", ElementConstants.LocalizedTextPropertyName, LocalizedTextOption.Extract);
            _console.MarkupLine($"'{ElementConstants.LocalizedTextPropertyName}' value in JSON is '{LocalizedTextOption.Extract}', no gamestrings to update");
            return false;
        }

        return true;
    }

    private void SetSerializationOptions()
    {
        _jsonSerializerOptions.WriteIndented = _options.JsonIndent;
        _jsonSerializerOptions.Converters.Add(new LevelExpressionGameStringTextConverter(
            new GameStringTextConverterOptions()
            {
                GameStringTextType = _options.GameStringTextType,
                RemoveHltForConstantTags = _options.GameStringTextHltConstantRemoveMode,
                RemoveHltForStyleTags = _options.GameStringTextHltStyleRemoveMode,
            },
            _options.RemoveLevelExpressions));
        _jsonSerializerOptions.Converters.Add(new GameStringItemDictionaryConverter());

        _jsonSerializerOptions.TypeInfoResolver = new HeroesElementResolver()
        {
            Modifiers =
            {
                typeInfo => JsonTypeInfoModifiers.SerializationModifiers(typeInfo, LocalizedTextOption.None, []),
            },
        };
    }

    private FileStream GetNewFileStream()
    {
        Directory.CreateDirectory(_options.OutputDirectory);

        return File.Create(_options.OutputFilePath);
    }
}