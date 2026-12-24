namespace HeroesDataParser.Infrastructure.JsonFileWriters;

public class JsonDataFileWriterService : JsonFileWriterBase, IJsonDataFileWriterService
{
    public JsonDataFileWriterService(
        ILogger<JsonDataFileWriterService> logger,
        IOptions<RootOptions> options,
        IAnsiConsole console,
        ISerializedDataStoreService serializedElementsService,
        IJsonSerializerOptionService jsonSerializerOptionService,
        IResultSummaryService resultSummaryService)
        : base(logger, options, console, serializedElementsService, jsonSerializerOptionService, resultSummaryService)
    {
    }

    public async Task Write<TElement>(SortedDictionary<string, TElement> elementsById)
        where TElement : IElementObject
    {
        if (!IsSerializationRequired(elementsById.Count))
            return;

        await WriteTo(elementsById, Constants.JsonDataDirectory);
    }

    // write to the maps sub directory
    public async Task WriteToMapSpecific<TElement>(Map map, SortedDictionary<string, TElement> elementsById)
        where TElement : IElementObject
    {
        if (Options.MapSpecificWriterJsonOutputType == MapSpecificWriterJsonOutputType.None)
        {
            Logger.LogInformation($"{nameof(MapSpecificWriterJsonOutputType)} is set to None, skipping writing json data for maps");
            return;
        }

        if (!IsSerializationRequired(elementsById.Count))
            return;

        await WriteTo(elementsById, Path.Join(Constants.JsonDataDirectory, Constants.MapDirectory, map.NormalizedId), map.Id);
    }

    public async Task WriteAbilLinks(SortedDictionary<int, string> idsByAbilLink)
    {
        if (!IsSerializationRequired(idsByAbilLink.Count))
            return;

        await WriteAbilLinksTo(idsByAbilLink, Constants.JsonDataDirectory);
    }

    // write to the maps sub directory
    public async Task WriteAbilLinksToMapSpecific(Map map, SortedDictionary<int, string> idsByAbilLink)
    {
        if (Options.MapSpecificWriterJsonOutputType == MapSpecificWriterJsonOutputType.None)
        {
            Logger.LogInformation($"{nameof(MapSpecificWriterJsonOutputType)} is set to None, skipping writing json data for maps");
            return;
        }

        if (!IsSerializationRequired(idsByAbilLink.Count))
            return;

        await WriteAbilLinksTo(idsByAbilLink, Path.Join(Constants.JsonDataDirectory, Constants.MapDirectory, map.NormalizedId), map.Id);
    }

    protected override void IncrementFilesTotal()
    {
        ResultSummaryService.JsonDataFilesTotal++;
    }

    protected override void IncrementFilesWritten()
    {
        ResultSummaryService.JsonDataFilesWritten++;
    }

    private bool IsSerializationRequired(int count)
    {
        if (count > 0)
        {
            Logger.LogInformation("{Count} items to serialize", count);
            return true;
        }
        else
        {
            Logger.LogInformation("No items to serialize");
            return false;
        }
    }

    private async Task WriteTo<TElement>(SortedDictionary<string, TElement> elementsById, string innerDirectory, string? mapName = null)
        where TElement : IElementObject
    {
        bool isMap = !string.IsNullOrWhiteSpace(mapName);

        string dataName = $"{typeof(TElement).Name}{Constants.ElementDataSuffix}".ToLowerInvariant();

        if (!Enum.TryParse(dataName, true, out DataType dataType))
        {
            Logger.LogWarning("Unable to parse data type from data name {DataName}, defaulting to Unknown", dataName);
            dataType = DataType.Unknown;
        }

        RootDataElement<TElement> rootDataElement = new()
        {
            Meta = new()
            {
                ItemsType = ItemsType.Data,
                DataType = dataType,
                MapName = mapName,
                LocalizedText = Options.LocalizedText == LocalizedTextOption.Extract ? LocalizedText.Extracted : LocalizedText.None,
                HeroesVersion = Options.HeroesVersion.GetAsHeroesDataVersion(),
                HdpVersion = Options.AppVersion,
                GameStringTextProperties = Options.LocalizedText == LocalizedTextOption.Extract ? null : new()
                {
                    Locale = Options.CurrentLocale,
                    GameStringTextType = Options.GameStringText.Type,
                    HasLevelExpressions = !Options.GameStringText.RemoveLevelExpressions,
                    ConstantVars =
                    {
                        Replaced = Options.GameStringText.ReplaceFontConstantVars,
                        Preserved = Options.GameStringText.PreserveFontConstantVars,
                    },
                    StyleVars =
                    {
                        Replaced = Options.GameStringText.ReplaceFontStylesVars,
                        Preserved = Options.GameStringText.PreserveFontStyleVars,
                    },
                },
                TotalItems = elementsById.Count,
            },
            Items = elementsById,
        };

        // serializing triggers the custom TypeInfoResolver which handles the saving of the gamestrings
        // when the file is not written, the serialization is still needed for the gamestrings, but the json itself is not kept
        if (!ShouldWrite())
        {
            JsonSerializer.Serialize(Stream.Null, rootDataElement, JsonSerializerOptionService.JsonSerializerDataOptions);

            // the gamestrings file still needs to list the data type
            if (!isMap)
                SerializedDataStoreService.AddDataType(dataType);

            return;
        }

        byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(rootDataElement, JsonSerializerOptionService.JsonSerializerDataOptions);

        if (isMap)
            await WriteSubMapJsonFile(innerDirectory, mapName!, dataType, bytes, false);
        else
            await WriteBaseJsonFile(innerDirectory, dataType, bytes, false);
    }

    // the ability links have no text, so the meta has no gamestring text properties
    private async Task WriteAbilLinksTo(SortedDictionary<int, string> idsByAbilLink, string innerDirectory, string? mapName = null)
    {
        bool isMap = !string.IsNullOrWhiteSpace(mapName);

        RootAbilLinkDataElement rootAbilLinkDataElement = new()
        {
            Meta = new()
            {
                ItemsType = ItemsType.Data,
                DataType = DataType.AbilLinkData,
                MapName = mapName,
                LocalizedText = LocalizedText.None,
                HeroesVersion = Options.HeroesVersion.GetAsHeroesDataVersion(),
                HdpVersion = Options.AppVersion,
                TotalItems = idsByAbilLink.Count,
            },
            Items = idsByAbilLink,
        };

        byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(rootAbilLinkDataElement, JsonSerializerOptionService.JsonSerializerDataOptions);

        if (isMap)
            await WriteSubMapJsonFile(innerDirectory, mapName!, DataType.AbilLinkData, bytes, false);
        else
            await WriteBaseJsonFile(innerDirectory, DataType.AbilLinkData, bytes, false);
    }

    private bool ShouldWrite()
    {
        return Options.LocalizedText != LocalizedTextOption.Extract || Options.IsLocalizedExtractFirstRun;
    }
}
