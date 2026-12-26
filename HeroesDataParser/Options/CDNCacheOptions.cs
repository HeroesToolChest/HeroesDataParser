namespace HeroesDataParser.Options;

// limits for the cdn-cache directory, which keeps the files downloaded by an online storage, or missing from a local one; it is pruned when the storage is disposed
public class CDNCacheOptions
{
    public const long DefaultMaxSizeMB = 1024;

    public const int DefaultMaxUnusedDays = 30;

    private const long BytesPerMB = 1024 * 1024;

    // if false, downloads every file again each run and keeps nothing; the cdn-cache directory is then left as it is, not pruned
    public bool Enabled { get; set; } = true;

    // the least recently used files are deleted until the cache is under this; zero or less is no limit
    public long MaxSizeMB { get; set; } = DefaultMaxSizeMB;

    // files not used for this many days are deleted; zero or less is no limit
    public int MaxUnusedDays { get; set; } = DefaultMaxUnusedDays;

    // a limit too large to convert is no limit, instead of overflowing to a small one, which would delete the cache
    public long? MaxSizeBytes => MaxSizeMB > 0 && MaxSizeMB <= long.MaxValue / BytesPerMB ? MaxSizeMB * BytesPerMB : null;

    public TimeSpan? MaxUnusedAge => MaxUnusedDays > 0 && MaxUnusedDays <= TimeSpan.MaxValue.Days ? TimeSpan.FromDays(MaxUnusedDays) : null;
}
