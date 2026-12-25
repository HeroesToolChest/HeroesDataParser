namespace HeroesDataParser.Options;

public class StorageLoadOptions
{
    public StorageType Type { get; set; } = StorageType.Game;

    public string? Path { get; set; }

    public bool Ptr { get; set; } = false;

    // whether files that are missing from the Heroes of the Storm directory are downloaded; only for the 'game' storage type
    public bool DownloadMissing { get; set; } = false;
}
