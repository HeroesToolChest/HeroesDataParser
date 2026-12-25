using System.ComponentModel;

namespace HeroesDataParser.Cli.Settings.JsonSchemaSettings;

public class JsonSchemaExportDataSettings : JsonSchemaExportSettings
{
    [CommandOption("-e|--extractor <EXTRACTOR>")]
    [Description("Extractor types for the JSON schema export (can be specified multiple times)")]
    public string[] Extractors { get; init; } = [];

    [CommandOption("-o|--output-path <PATH>")]
    [Description("Output directory for the created files (defaults to a schema directory in the current directory)")]
    public DirectoryInfo? OutputDirectory { get; init; }

    [CommandOption("--overwrite")]
    [Description("Allow created files to overwrite existing files")]
    [DefaultValue(false)]
    public bool Overwrite { get; init; }

    [CommandOption("--no-indent")]
    [Description("Disable indentation in output JSON files")]
    [DefaultValue(false)]
    public bool DisableJsonIndent { get; init; }

    public override ValidationResult Validate()
    {
        if (Extractors.Length == 0)
            return ValidationResult.Error("At least one --extractor must be specified");

        foreach (string extractor in Extractors)
        {
            // checked by name, since parsing it as an enum also accepts numbers and comma-separated names
            if (!Enum.GetNames<ExtractDataOptions>().Contains(extractor, StringComparer.OrdinalIgnoreCase))
            {
                string hint = extractor.Contains(',') ? ", specify the option multiple times to select multiple extractors" : string.Empty;

                return ValidationResult.Error($"--extractor has an invalid extractor '{extractor}'{hint}");
            }
        }

        if (OutputDirectory is not null && File.Exists(OutputDirectory.FullName))
            return ValidationResult.Error("The provided --output-path is an existing file and not a directory");

        return ValidationResult.Success();
    }
}
