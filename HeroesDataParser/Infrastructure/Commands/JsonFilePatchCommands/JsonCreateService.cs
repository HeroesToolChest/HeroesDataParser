namespace HeroesDataParser.Infrastructure.Commands.JsonFilePatchCommands;

public class JsonCreateService : IJsonCreateService
{
    private readonly ILogger<JsonCreateService> _logger;
    private readonly JsonCreateOptions _options;
    private readonly IAnsiConsole _console;

    private readonly JsonSerializerOptions _jsonSerializerOptions;

    public JsonCreateService(
        ILogger<JsonCreateService> logger,
        IOptions<JsonCreateOptions> options,
        IAnsiConsole console)
    {
        _logger = logger;
        _options = options.Value;
        _console = console;

        _jsonSerializerOptions = new();
    }

    public async Task<bool> CreateJsonPatch()
    {
        SetSerializationOptions();

        _logger.LogInformation("Creating JSON patch from {OldJsonFilePath} to {NewJsonFilePath}", _options.OldJsonFilePath, _options.NewJsonFilePath);

        JsonNode? start;
        JsonNode? target;

        try
        {
            start = await ParseFile(_options.OldJsonFilePath);
            target = await ParseFile(_options.NewJsonFilePath);
        }
        catch (JsonException)
        {
            return false;
        }

        if (start is null || target is null)
        {
            _logger.LogError("Either JSON file is the 'null' json value");
            _console.MarkupLine("[red]Either JSON file is the 'null' json value[/]");
            return false;
        }

        // create patch here
        JsonPatch patch = start.CreatePatch(target);

        if (patch.Operations.Count == 0)
        {
            _logger.LogInformation("No differences found between the old and new JSON files. No patch file will be created.");
            _console.MarkupLine("No differences found between the old and new JSON files. No patch file will be created.");
            return true;
        }

        CreateDirectory();

        using FileStream fileStream = File.Create(_options.OutputFilePath);
        await JsonSerializer.SerializeAsync(fileStream, patch, _jsonSerializerOptions);

        _logger.LogInformation("JSON patch created successfully at {OutputFilePath}", _options.OutputFilePath);
        _console.MarkupLineInterpolated($"JSON patch created successfully at {_options.OutputFilePath}");

        return true;
    }

    // the exception is only logged and displayed here, as null is a valid result
    private async Task<JsonNode?> ParseFile(string filePath)
    {
        using FileStream fileStream = File.OpenRead(filePath);

        try
        {
            return await JsonNode.ParseAsync(fileStream);
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Failed to parse JSON file from {JsonFilePath}", filePath);
            _console.MarkupLineInterpolated($"[red]Failed to parse JSON file from {filePath}[/]");

            throw;
        }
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
        _jsonSerializerOptions.NewLine = "\n";
        _jsonSerializerOptions.Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping;
    }
}
