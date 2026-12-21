namespace HeroesDataParser.Infrastructure;

public class JsonSerializerOptionService : IJsonSerializerOptionService
{
    private readonly RootOptions _options;
    private readonly IGameStringSerializerService _gameStringSerializerService;

    private JsonSerializerOptions? _jsonSerializerDataOptions;
    private JsonSerializerOptions? _jsonSerializerGameStringOptions;

    public JsonSerializerOptionService(IOptions<RootOptions> options, IGameStringSerializerService gameStringSerializerService)
    {
        _options = options.Value;
        _gameStringSerializerService = gameStringSerializerService;

        GeneralJsonSerializerOptions = JsonGeneralSerializerOptions.GetGeneralJsonSerializerOptions();
    }

    // general use, not option dependent
    public JsonSerializerOptions GeneralJsonSerializerOptions { get; }

    // uses root options
    public JsonSerializerOptions JsonSerializerDataOptions => GetJsonSerializerDataOptions();

    // uses root options
    public JsonSerializerOptions JsonSerializerGameStringOptions => GetJsonSerializerGameStringOptions();

    private JsonSerializerOptions GetJsonSerializerDataOptions()
    {
        if (_jsonSerializerDataOptions is not null)
            return _jsonSerializerDataOptions;

        _jsonSerializerDataOptions = new(GeneralJsonSerializerOptions)
        {
            WriteIndented = _options.JsonIndent,
        };
        _jsonSerializerDataOptions.Converters.Add(new LevelExpressionGameStringTextConverter(new GameStringTextConverterOptions() { GameStringTextType = _options.GameStringText.Type }, _options.GameStringText.RemoveLevelExpressions));
        _jsonSerializerDataOptions.TypeInfoResolver = new HeroesElementResolver()
        {
            Modifiers =
            {
                typeInfo => JsonTypeInfoModifiers.SerializationModifiers(typeInfo, _options.LocalizedText, _gameStringSerializerService.DataGameStringItemDictionary),
            },
        };

        return _jsonSerializerDataOptions;
    }

    private JsonSerializerOptions GetJsonSerializerGameStringOptions()
    {
        if (_jsonSerializerGameStringOptions is not null)
            return _jsonSerializerGameStringOptions;

        _jsonSerializerGameStringOptions = new JsonSerializerOptions()
        {
            WriteIndented = _options.JsonIndent,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            NewLine = "\n",
            Converters =
            {
                new JsonStringEnumConverter(),
                new LevelExpressionGameStringTextConverter(new GameStringTextConverterOptions() { GameStringTextType = _options.GameStringText.Type }, _options.GameStringText.RemoveLevelExpressions),
                new HeroesDataVersionConverter(),
                new GameStringItemDictionaryConverter(),
            },
        };

        return _jsonSerializerGameStringOptions;
    }
}
