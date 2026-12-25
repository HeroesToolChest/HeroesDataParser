using Heroes.Element;

namespace HeroesDataParser.Infrastructure.Commands.LocalizedTextCommands;

public class LocalizedTextImportService : ILocalizedTextImportService
{
    private readonly ILogger<LocalizedTextImportService> _logger;
    private readonly LocalizedTextImportOptions _options;
    private readonly IAnsiConsole _console;
    private readonly IJsonSerializerOptionService _jsonSerializerOptionService;

    public LocalizedTextImportService(
        ILogger<LocalizedTextImportService> logger,
        IOptions<LocalizedTextImportOptions> options,
        IAnsiConsole console,
        IJsonSerializerOptionService jsonSerializerOptionService)
    {
        _logger = logger;
        _options = options.Value;
        _console = console;
        _jsonSerializerOptionService = jsonSerializerOptionService;
    }

    public async Task<bool> ImportGameStrings()
    {
        using JsonDocument? dataJsonDocument = await ItemsJsonFile.Load(_options.DataFilePath, ItemsType.Data, _logger, _console);
        if (dataJsonDocument is null)
            return false;

        if (dataJsonDocument.IsAbilLinkData())
        {
            _logger.LogInformation("The provided data file is ability link data, which has no gamestrings");
            _console.MarkupLine("The provided data file is ability link data, no gamestrings to import");

            return true;
        }

        RootJsonDataElement? rootJsonDataElement = await GetRootJsonDataElement(dataJsonDocument);

        if (rootJsonDataElement is null)
            return false;

        await CreateOutputFile(rootJsonDataElement);

        return true;
    }

    private static RootJsonDataElement GetRootJsonDataElement(IElementDocument elementDocument, GameStringsDocument gameStringsDocument)
    {
        SortedDictionary<string, object> itemObjects = new(StringComparer.Ordinal);

        IEnumerable<IElementObject> elementObjects = elementDocument.GetElementObjects();

        foreach (IElementObject elementObject in elementObjects)
        {
            itemObjects.Add(elementObject.Id, elementObject);
        }

        MetaDataProperties updatedMetaProperties = elementDocument.Meta;
        updatedMetaProperties.LocalizedText = LocalizedText.None;
        updatedMetaProperties.GameStringTextProperties = gameStringsDocument.Meta.GameStringTextProperties;

        return new RootJsonDataElement()
        {
            MetaDataProperties = updatedMetaProperties,
            Items = itemObjects,
        };
    }

    // returns null if the gamestrings file does not match the data file
    private async Task<RootJsonDataElement?> GetRootJsonDataElement(JsonDocument dataJsonDocument)
    {
        using JsonDocument? gameStringJsonDocument = await ItemsJsonFile.Load(_options.GameStringsFilePath, ItemsType.GameStrings, _logger, _console);
        if (gameStringJsonDocument is null)
            return null;

        using GameStringsDocument gameStringsDocument = GameStringsDocument.Load(gameStringJsonDocument);

        using IElementDocument elementDocument = DataDocument.Load(dataJsonDocument, gameStringsDocument);

        if (!ValidateMeta(elementDocument.Meta, gameStringsDocument.Meta))
            return null;

        return GetRootJsonDataElement(elementDocument, gameStringsDocument);
    }

    // compared here instead of with the element document, since it has no gamestrings document if its data type has no gamestrings (e.g. veterancy)
    private bool ValidateMeta(MetaDataProperties dataMeta, MetaGameStringProperties gameStringsMeta)
    {
        if (!string.Equals(dataMeta.HdpVersion, gameStringsMeta.HdpVersion, StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogError("The HDP version of the data file does not match the version in the gamestrings file. Data file HDP version: {DataFileHdpVersion}, Gamestrings file HDP version: {GameStringsFileHdpVersion}", dataMeta.HdpVersion, gameStringsMeta.HdpVersion);
            _console.MarkupLineInterpolated($"[red]The HDP version of the data file does not match the version in the gamestrings file. Data file HDP version: {dataMeta.HdpVersion}, Gamestrings file HDP version: {gameStringsMeta.HdpVersion}[/]");

            return false;
        }

        if (dataMeta.HeroesVersion != gameStringsMeta.HeroesVersion)
        {
            _logger.LogError("The Heroes of the Storm version of the data file does not match the version in the gamestrings file. Data file Heroes version: {DataFileHeroesVersion}, Gamestrings file Heroes version: {GameStringsFileHeroesVersion}", dataMeta.HeroesVersion, gameStringsMeta.HeroesVersion);
            _console.MarkupLineInterpolated($"[red]The Heroes of the Storm version of the data file does not match the version in the gamestrings file. Data file Heroes version: {dataMeta.HeroesVersion}, Gamestrings file Heroes version: {gameStringsMeta.HeroesVersion}[/]");

            return false;
        }

        if (!gameStringsMeta.DataTypes.Contains(dataMeta.DataType))
        {
            _logger.LogError("The data types in the gamestrings file does not contain the data type of the data file. Data file data type: {DataFileDataType}, Gamestrings file data types: {@GameStringsFileDataTypes}", dataMeta.DataType, gameStringsMeta.DataTypes);
            _console.MarkupLineInterpolated($"[red]The data types in the gamestrings file does not contain the data type of the data file. Data file data type: {dataMeta.DataType}, Gamestrings file data types: {string.Join(", ", gameStringsMeta.DataTypes)}[/]");

            return false;
        }

        if (!string.Equals(dataMeta.MapName, gameStringsMeta.MapName, StringComparison.Ordinal))
        {
            _logger.LogError("The map name of the data file does not match the map name in the gamestrings file. Data file map name: {DataFileMapName}, Gamestrings file map name: {GameStringsFileMapName}", dataMeta.MapName, gameStringsMeta.MapName);
            _console.MarkupLineInterpolated($"[red]The map name of the data file does not match the map name in the gamestrings file. Data file map name: {dataMeta.MapName ?? "null"}, Gamestrings file map name: {gameStringsMeta.MapName ?? "null"}[/]");

            return false;
        }

        return true;
    }

    private async Task CreateOutputFile(RootJsonDataElement rootJsonDataElement)
    {
        Directory.CreateDirectory(_options.OutputDirectory);
        using FileStream stream = File.Create(_options.OutputFilePath);

        await JsonSerializer.SerializeAsync(stream, rootJsonDataElement, GetJsonSerializerOptions());

        if (_options.IsNewFile)
        {
            _logger.LogInformation("New data file created at {OutputFilePath}", _options.OutputFilePath);
            _console.MarkupInterpolated($"New data file created at {_options.OutputFilePath}");
        }
        else
        {
            _logger.LogInformation("Updated data file at {OutputFilePath}", _options.OutputFilePath);
            _console.MarkupInterpolated($"Updated data file at {_options.OutputFilePath}");
        }
    }

    private JsonSerializerOptions GetJsonSerializerOptions()
    {
        JsonSerializerOptions jsonSerializerOptions = new(_jsonSerializerOptionService.GeneralJsonSerializerOptions)
        {
            WriteIndented = _options.JsonIndent,
        };

        jsonSerializerOptions.Converters.Add(new GameStringTextConverter(new GameStringTextConverterOptions()
        {
            GameStringTextType = GameStringTextType.RawText,
            RemoveHltForConstantTags = GameStringTextHltRemoveMode.None,
            RemoveHltForStyleTags = GameStringTextHltRemoveMode.None,
        }));

        jsonSerializerOptions.Converters.Add(new GameStringItemDictionaryConverter());
        jsonSerializerOptions.TypeInfoResolver = new HeroesElementResolver()
        {
            Modifiers =
            {
                typeInfo => JsonTypeInfoModifiers.SerializationModifiers(typeInfo, LocalizedTextOption.None, []),
            },
        };

        return jsonSerializerOptions;
    }
}
