using System.Text.Json.Schema;

namespace HeroesDataParser.Infrastructure.Commands.JsonSchemaCommands;

public class JsonSchemaExporterService : IJsonSchemaExporterService
{
    private readonly ILogger<JsonSchemaExporterService> _logger;
    private readonly JsonSchemaExportOptions _options;
    private readonly IAnsiConsole _console;
    private readonly IJsonSerializerOptionService _jsonSerializerOptionService;

    private readonly JsonSerializerOptions _jsonSerializerOptions;
    private readonly JsonSchemaExporterOptions _jsonSchemaExporterOptions;

    public JsonSchemaExporterService(
        ILogger<JsonSchemaExporterService> logger,
        IOptions<JsonSchemaExportOptions> options,
        IAnsiConsole console,
        IJsonSerializerOptionService jsonSerializerOptionService)
    {
        _logger = logger;
        _options = options.Value;
        _console = console;
        _jsonSerializerOptionService = jsonSerializerOptionService;
        _jsonSerializerOptions = new(_jsonSerializerOptionService.GeneralJsonSerializerOptions)
        {
            TypeInfoResolver = new HeroesElementResolver()
            {
                Modifiers =
                {
                    typeInfo => JsonTypeInfoModifiers.SerializationModifiers(typeInfo, LocalizedTextOption.None, []),
                },
            },
            NumberHandling = JsonNumberHandling.Strict,
        };
        _jsonSerializerOptions.Converters.Add(new GameStringTextConverter(new GameStringTextConverterOptions() { GameStringTextType = GameStringTextType.RawText }));

        _jsonSchemaExporterOptions = GetJsonSchemaExporterOptions();
    }

    public async Task<bool> ExportDataSchema()
    {
        bool isAllExported = true;

        if (_options.ExtractDataOptions.HasFlag(ExtractDataOptions.Hero))
            isAllExported &= CreateDataSchemaFile<Hero>();
        if (_options.ExtractDataOptions.HasFlag(ExtractDataOptions.Unit))
            isAllExported &= CreateDataSchemaFile<Unit>();
        if (_options.ExtractDataOptions.HasFlag(ExtractDataOptions.MatchAward))
            isAllExported &= CreateDataSchemaFile<MatchAward>();
        if (_options.ExtractDataOptions.HasFlag(ExtractDataOptions.Skin))
            isAllExported &= CreateDataSchemaFile<Skin>();
        if (_options.ExtractDataOptions.HasFlag(ExtractDataOptions.Mount))
            isAllExported &= CreateDataSchemaFile<Mount>();
        if (_options.ExtractDataOptions.HasFlag(ExtractDataOptions.Banner))
            isAllExported &= CreateDataSchemaFile<Banner>();
        if (_options.ExtractDataOptions.HasFlag(ExtractDataOptions.Spray))
            isAllExported &= CreateDataSchemaFile<Spray>();
        if (_options.ExtractDataOptions.HasFlag(ExtractDataOptions.AnnouncerPack))
            isAllExported &= CreateDataSchemaFile<AnnouncerPack>();
        if (_options.ExtractDataOptions.HasFlag(ExtractDataOptions.VoiceLine))
            isAllExported &= CreateDataSchemaFile<VoiceLine>();
        if (_options.ExtractDataOptions.HasFlag(ExtractDataOptions.PortraitPack))
            isAllExported &= CreateDataSchemaFile<PortraitPack>();
        if (_options.ExtractDataOptions.HasFlag(ExtractDataOptions.RewardPortrait))
            isAllExported &= CreateDataSchemaFile<RewardPortrait>();
        if (_options.ExtractDataOptions.HasFlag(ExtractDataOptions.Emoticon))
            isAllExported &= CreateDataSchemaFile<Emoticon>();
        if (_options.ExtractDataOptions.HasFlag(ExtractDataOptions.EmoticonPack))
            isAllExported &= CreateDataSchemaFile<EmoticonPack>();
        if (_options.ExtractDataOptions.HasFlag(ExtractDataOptions.Veterancy))
            isAllExported &= CreateDataSchemaFile<Veterancy>();
        if (_options.ExtractDataOptions.HasFlag(ExtractDataOptions.Bundle))
            isAllExported &= CreateDataSchemaFile<Bundle>();
        if (_options.ExtractDataOptions.HasFlag(ExtractDataOptions.Boost))
            isAllExported &= CreateDataSchemaFile<Boost>();
        if (_options.ExtractDataOptions.HasFlag(ExtractDataOptions.LootChest))
            isAllExported &= CreateDataSchemaFile<LootChest>();
        if (_options.ExtractDataOptions.HasFlag(ExtractDataOptions.TypeDescription))
            isAllExported &= CreateDataSchemaFile<TypeDescription>();
        if (_options.ExtractDataOptions.HasFlag(ExtractDataOptions.Map))
            isAllExported &= CreateDataSchemaFile<Map>();
        if (_options.ExtractDataOptions.HasFlag(ExtractDataOptions.RewardLicense))
            isAllExported &= CreateDataSchemaFile<RewardLicense>();
        if (_options.ExtractDataOptions.HasFlag(ExtractDataOptions.AbilLink))
            isAllExported &= CreateAbilLinkDataSchemaFile();

        return isAllExported;
    }

    public async Task<bool> ExportGameStringSchema()
    {
        return CreateGameStringSchemaFile();
    }

    private static (Type KeyType, Type ValueType)? GetDictionaryTypes(Type type)
    {
        foreach (Type candidate in type.GetInterfaces().Prepend(type))
        {
            if (candidate.IsGenericType && candidate.GetGenericTypeDefinition() == typeof(IDictionary<,>))
            {
                Type[] args = candidate.GetGenericArguments();
                return (args[0], args[1]);
            }
        }

        return null;
    }

    private static JsonObject? GetPrimitiveSchemaType(Type type) => type switch
    {
        _ when type == typeof(double) || type == typeof(float) || type == typeof(decimal) => new JsonObject { ["type"] = "number" },
        _ when type == typeof(int) || type == typeof(long) || type == typeof(short) || type == typeof(byte) => new JsonObject { ["type"] = "integer" },
        _ when type == typeof(string) => new JsonObject { ["type"] = "string" },
        _ when type == typeof(bool) => new JsonObject { ["type"] = "boolean" },
        _ => null,
    };

    private static JsonSchemaExporterOptions GetJsonSchemaExporterOptions()
    {
        return new JsonSchemaExporterOptions()
        {
            TransformSchemaNode = (context, schema) =>
            {
                Type resolvedType = Nullable.GetUnderlyingType(context.TypeInfo.Type) ?? context.TypeInfo.Type;

                if (resolvedType == typeof(GameStringText) || resolvedType.IsAssignableTo(typeof(LinkId)))
                {
                    bool isNullable = context.PropertyInfo?.IsGetNullable ?? false;

                    if (isNullable)
                    {
                        return new JsonObject
                        {
                            ["type"] = new JsonArray(
                                JsonValue.Create("string"),
                                JsonValue.Create("null")),
                        };
                    }

                    return new JsonObject
                    {
                        ["type"] = "string",
                    };
                }
                else if (resolvedType.IsAssignableTo(typeof(IEnumerable<GameStringText>)) || resolvedType.IsAssignableTo(typeof(IEnumerable<AbilityLinkId>)) || resolvedType.IsAssignableTo(typeof(IEnumerable<TalentLinkId>)))
                {
                    bool isNullable = context.PropertyInfo?.IsGetNullable ?? false;

                    if (isNullable)
                    {
                        return new JsonObject
                        {
                            ["type"] = new JsonArray(
                                JsonValue.Create("array"),
                                JsonValue.Create("null")),
                            ["items"] = new JsonObject
                            {
                                ["type"] = "string",
                            },
                        };
                    }

                    return new JsonObject
                    {
                        ["type"] = "array",
                        ["items"] = new JsonObject
                        {
                            ["type"] = "string",
                        },
                    };
                }
                else if (resolvedType == typeof(GameStringFilePropertyId))
                {
                    // the converter of the gamestrings file writes the ids directly, each with either a text or an array of texts
                    return new JsonObject
                    {
                        ["type"] = "object",
                        ["additionalProperties"] = new JsonObject
                        {
                            ["type"] = new JsonArray(
                                JsonValue.Create("string"),
                                JsonValue.Create("array")),
                            ["items"] = new JsonObject
                            {
                                ["type"] = "string",
                            },
                        },
                    };
                }
                else if (resolvedType == typeof(HeroesDataVersion))
                {
                    bool isNullable = context.PropertyInfo?.IsGetNullable ?? false;

                    if (isNullable)
                    {
                        return new JsonObject
                        {
                            ["type"] = new JsonArray(
                                JsonValue.Create("string"),
                                JsonValue.Create("null")),
                        };
                    }

                    return new JsonObject
                    {
                        ["type"] = "string",
                    };
                }
                else if (resolvedType == typeof(int))
                {
                    bool isNullable = context.PropertyInfo?.IsGetNullable ?? false;

                    if (isNullable)
                    {
                        return new JsonObject
                        {
                            ["type"] = new JsonArray(
                                JsonValue.Create("integer"),
                                JsonValue.Create("null")),
                        };
                    }

                    return new JsonObject
                    {
                        ["type"] = "integer",
                    };
                }
                else if (resolvedType == typeof(double))
                {
                    bool isNullable = context.PropertyInfo?.IsGetNullable ?? false;

                    if (isNullable)
                    {
                        return new JsonObject
                        {
                            ["type"] = new JsonArray(
                                JsonValue.Create("number"),
                                JsonValue.Create("null")),
                        };
                    }

                    return new JsonObject
                    {
                        ["type"] = "number",
                    };
                }
                else if (resolvedType == typeof(string))
                {
                    bool isNullable = context.PropertyInfo?.IsGetNullable ?? false;

                    if (isNullable)
                    {
                        return new JsonObject
                        {
                            ["type"] = new JsonArray(
                                JsonValue.Create("string"),
                                JsonValue.Create("null")),
                        };
                    }

                    return new JsonObject
                    {
                        ["type"] = "string",
                    };
                }
                else if (GetDictionaryTypes(resolvedType) is (Type dictKeyType, Type dictValueType))
                {
                    if (schema is JsonObject dictSchema)
                    {
                        // Add propertyNames for enum keys and whole number keys (e.g. the index of an ability link), keeping it before additionalProperties
                        JsonObject? propertyNames = null;

                        if (dictKeyType.IsEnum)
                        {
                            propertyNames = new JsonObject
                            {
                                ["enum"] = new JsonArray([.. Enum.GetNames(dictKeyType).Select(x => JsonValue.Create(x))]),
                            };
                        }
                        else if (dictKeyType == typeof(int))
                        {
                            propertyNames = new JsonObject
                            {
                                ["pattern"] = "^(0|[1-9][0-9]*)$",
                            };
                        }

                        if (propertyNames is not null)
                        {
                            if (dictSchema.Remove("additionalProperties", out JsonNode? existingAdditionalProps))
                            {
                                dictSchema["propertyNames"] = propertyNames;
                                dictSchema["additionalProperties"] = existingAdditionalProps;
                            }
                            else
                            {
                                dictSchema["propertyNames"] = propertyNames;
                            }
                        }

                        // Add additionalProperties for the value type if missing
                        if (!dictSchema.ContainsKey("additionalProperties") && GetPrimitiveSchemaType(dictValueType) is JsonObject valueSchema)
                        {
                            dictSchema["additionalProperties"] = valueSchema;
                        }
                    }
                }

                // Strip "null" from type arrays when the context indicates non-nullable
                bool isContextNullable = context.PropertyInfo?.IsGetNullable ?? false;
                if (!isContextNullable && schema is JsonObject schemaObject && schemaObject.TryGetPropertyValue("type", out JsonNode? typeNode) && typeNode is JsonArray typeArray)
                {
                    for (int i = typeArray.Count - 1; i >= 0; i--)
                    {
                        if (typeArray[i]?.GetValue<string>() == "null")
                            typeArray.RemoveAt(i);
                    }

                    if (typeArray.Count == 1)
                        schemaObject["type"] = typeArray[0]!.GetValue<string>();
                }

                return schema;
            },
        };
    }

    private bool CreateGameStringSchemaFile()
    {
        JsonNode schema = _jsonSerializerOptions.GetJsonSchemaAsNode(typeof(RootJsonGameStringElement), _jsonSchemaExporterOptions);

        return CreateSchemaFile(schema, "gamestrings", "gamestrings");
    }

    private bool CreateDataSchemaFile<T>()
        where T : IElementObject
    {
        JsonNode schema = _jsonSerializerOptions.GetJsonSchemaAsNode(typeof(RootDataElement<T>), _jsonSchemaExporterOptions);
        string dataTypeName = typeof(T).Name.ToLowerInvariant();

        return CreateSchemaFile(schema, dataTypeName, $"{dataTypeName}data");
    }

    // the ability links are not elements, their items are the ids by the index
    private bool CreateAbilLinkDataSchemaFile()
    {
        JsonNode schema = _jsonSerializerOptions.GetJsonSchemaAsNode(typeof(RootAbilLinkDataElement), _jsonSchemaExporterOptions);
        string dataTypeName = nameof(ExtractDataOptions.AbilLink).ToLowerInvariant();

        return CreateSchemaFile(schema, dataTypeName, $"{dataTypeName}data");
    }

    // returns false if the file already exists and overwrite is not allowed
    private bool CreateSchemaFile(JsonNode schema, string dataTypeName, string fileNamePrefix)
    {
        string outputFilePath = Path.Combine(_options.OutputDirectory, $"{fileNamePrefix}_{_options.Version}.schema.json");

        if (File.Exists(outputFilePath) && !_options.AllowOverwrite)
        {
            _logger.LogError("Output file already exists and overwrite is not allowed: {OutputFilePath} for {DataTypeName}", outputFilePath, dataTypeName);
            _console.MarkupLineInterpolated($"[red]Could not export '{dataTypeName}' JSON schema, output file already exists: {outputFilePath}[/]");
            return false;
        }

        Directory.CreateDirectory(_options.OutputDirectory);

        using FileStream fileStream = new(outputFilePath, FileMode.Create, FileAccess.Write);
        using Utf8JsonWriter writer = new(fileStream, new JsonWriterOptions
        {
            Indented = _options.JsonIndent,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            NewLine = "\n",
        });

        schema.WriteTo(writer, _jsonSerializerOptions);

        _logger.LogInformation("Exported '{TypeName}' JSON schema to {OutputFilePath}", dataTypeName, outputFilePath);
        _console.MarkupLineInterpolated($"Exported '{dataTypeName}' JSON schema to {outputFilePath}");

        return true;
    }
}
