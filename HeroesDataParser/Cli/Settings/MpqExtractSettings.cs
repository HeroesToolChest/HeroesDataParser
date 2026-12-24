using System.ComponentModel;

namespace HeroesDataParser.Cli.Settings;

public class MpqExtractSettings : CommandSettings
{
    private static readonly string[] _fileExtensions = [".s2ma", ".StormReplay"];

    [CommandArgument(0, "<file-path>")]
    [Description("Path to the MPQ file (.s2ma or .StormReplay)")]
    public FileInfo FilePath { get; init; } = null!;

    [CommandOption("-i|--include-filter <PATTERN>")]
    [Description("Glob pattern to include file paths for extraction (can be specified multiple times)")]
    [DefaultValue(new[] { CASCExtractSettings.AllIncludePattern })]
    public string[] IncludeFilters { get; init; } = [];

    [CommandOption("-e|--exclude-filter <PATTERN>")]
    [Description("Glob pattern to exclude file paths from extraction (can be specified multiple times)")]
    public string[] ExcludeFilters { get; init; } = [];

    [CommandOption("--flatten")]
    [Description("Extract all files into a single directory instead of preserving the directory structure")]
    [DefaultValue(false)]
    public bool Flatten { get; init; }

    [CommandOption("--duplicates <MODE>")]
    [Description("How to handle duplicate file names (--flatten option only, defaults to error)")]
    public ExtractDuplicateHandling? DuplicateHandling { get; init; }

    [CommandOption("-o|--output-path <PATH>")]
    [Description("Output directory for extracted files (defaults to a directory with the name of the MPQ file in the current directory)")]
    public DirectoryInfo? OutputDirectory { get; init; }

    public override ValidationResult Validate()
    {
        if (!FilePath.Exists)
            return ValidationResult.Error("The provided <file-path> does not exist");

        if (!_fileExtensions.Contains(FilePath.Extension, StringComparer.OrdinalIgnoreCase))
            return ValidationResult.Error($"The provided <file-path> must be a {string.Join(" or ", _fileExtensions)} file");

        if (DuplicateHandling is not null && !Flatten)
            return ValidationResult.Error("--duplicates is only valid when --flatten is specified");

        if (OutputDirectory is not null && File.Exists(OutputDirectory.FullName))
            return ValidationResult.Error("The provided --output-path is an existing file and not a directory");

        return ValidationResult.Success();
    }
}
