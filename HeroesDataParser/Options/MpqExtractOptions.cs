namespace HeroesDataParser.Options;

public class MpqExtractOptions
{
    public string FilePath { get; set; } = string.Empty;

    public HashSet<string> IncludeFilters { get; set; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    public HashSet<string> ExcludeFilters { get; set; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    public bool Flatten { get; set; }

    public ExtractDuplicateHandling DuplicateHandling { get; set; } = ExtractDuplicateHandling.Error;

    public string OutputDirectory { get; set; } = ".";
}
