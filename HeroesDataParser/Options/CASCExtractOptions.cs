namespace HeroesDataParser.Options;

public class CASCExtractOptions
{
    public StorageLoadOptions StorageLoad { get; set; } = new();

    public HashSet<string> IncludeFilters { get; set; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    public HashSet<string> ExcludeFilters { get; set; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    public bool Flatten { get; set; }

    public CascExtractDuplicateHandling DuplicateHandling { get; set; } = CascExtractDuplicateHandling.Error;

    public int Concurrency { get; set; }

    public string OutputDirectory { get; set; } = ".";
}
