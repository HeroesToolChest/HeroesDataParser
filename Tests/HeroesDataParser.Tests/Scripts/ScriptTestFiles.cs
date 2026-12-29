using System.Text.Json.Nodes;

namespace HeroesDataParser.Scripts.Tests;

// a small heroesdata directory and an HDP extraction for the scripts to use
internal sealed class ScriptTestFiles : IDisposable
{
    private static readonly string[] _defaultDataTypes = ["boostdata", "typedescriptiondata"];
    private static readonly string[] _defaultLocales = ["dede", "enus"];

    private readonly string _directory;
    private readonly List<string> _versions = [];

    // the full files of the last extracted version by their keys, which the next patch version is created from
    private Dictionary<FileKey, JsonNode> _latestFiles = [];
    private string _latestExtracted = string.Empty;
    private string _latestFull = string.Empty;

    public ScriptTestFiles(string prefix = "hdp-scripts-tests")
    {
        _directory = Directory.CreateTempSubdirectory(prefix).FullName;

        Directory.CreateDirectory(HeroesDataDirectory);
        Directory.CreateDirectory(HeroesImagesDirectory);
    }

    // the output directory argument of hdp_auto.cs
    public string OutputDirectory => Path.Join(_directory, "output");

    // the files that HDP extracted
    public string ExtractionDirectory => Path.Join(_directory, "extraction");

    public string HeroesDataDirectory => Path.Join(_directory, "heroesdata");

    public string HeroesImagesDirectory => Path.Join(_directory, "heroesimages");

    public string HdpDataDirectory => Path.Join(_directory, "hdp");

    public void Dispose() => Directory.Delete(_directory, true);

    public string GetVersionDirectory(string version) => Path.Join(HeroesDataDirectory, version);

    public JsonNode ReadHdpJson(string version) => ReadJson(Path.Join(GetVersionDirectory(version), ".hdp.json"));

    public JsonNode ReadVersionJson() => ReadJson(Path.Join(HeroesDataDirectory, ".version.json"));

    public void AddFullVersion(string version, string? hdpVersion = null)
    {
        Dictionary<FileKey, JsonNode> files = CreateFiles(version, _defaultDataTypes, _defaultLocales);

        foreach ((FileKey key, JsonNode file) in files)
            WriteJson(Path.Join(GetVersionDirectory(version), key.Directory, GetFileName(key, version)), file);

        _latestFull = version;
        AddExtractedVersion(version, "full", string.Empty, string.Empty, files, hdpVersion);
    }

    public void AddPatchVersion(string version, string[]? locales = null)
    {
        Dictionary<FileKey, JsonNode> files = CreateFiles(version, _defaultDataTypes, locales ?? _defaultLocales);

        foreach ((FileKey key, JsonNode file) in files)
        {
            JsonPatch patch = _latestFiles[key].CreatePatch(file);
            WriteJson(Path.Join(GetVersionDirectory(version), key.Directory, GetFileName(key, version, true)), JsonSerializer.SerializeToNode(patch)!);
        }

        AddExtractedVersion(version, "patch", _latestExtracted, _latestFull, files, null);
    }

    // a version that has no files, only the .hdp.json
    public void AddSkippedVersion(string version)
    {
        WriteHdpJson(version, string.Empty, string.Empty, string.Empty, false, [], string.Empty);
        AddVersion(version);
    }

    public void AddExtraction(string version, string[]? dataTypes = null, string[]? locales = null, bool hasMaps = true, bool hasGameStrings = true, bool hasImages = true)
    {
        foreach ((FileKey key, JsonNode file) in CreateFiles(version, dataTypes ?? _defaultDataTypes, locales ?? _defaultLocales))
        {
            if (hasGameStrings || key.Directory != "gamestrings")
                WriteJson(Path.Join(ExtractionDirectory, key.Directory, GetFileName(key, version)), file);
        }

        if (hasMaps)
        {
            JsonNode mapPatch = JsonNode.Parse("""[{ "op": "add", "path": "/meta/mapName", "value": "Alterac Pass" }]""")!;

            WriteJson(Path.Join(ExtractionDirectory, "data", "maps", "alterac_pass", GetFileName(new FileKey("data", "boostdata"), version, true)), mapPatch);

            if (hasGameStrings)
                WriteJson(Path.Join(ExtractionDirectory, "gamestrings", "maps", "alterac_pass", GetFileName(new FileKey("gamestrings", "enus"), version, true)), mapPatch);
        }

        if (hasImages)
        {
            Directory.CreateDirectory(Path.Join(ExtractionDirectory, "images", "heroportraits"));
            File.WriteAllText(Path.Join(ExtractionDirectory, "images", "heroportraits", "abathur.png"), "image");
        }
    }

    // Checks that the published files give the extracted files, using only the .hdp.json files and the JSON patches.
    // HDP is not used for it, since a patch has to be usable by any JSON patch library.
    public void VersionShouldRebuildExtraction(string version)
    {
        string[] files = [.. Directory.EnumerateFiles(Path.Join(ExtractionDirectory, "data")), .. Directory.EnumerateFiles(Path.Join(ExtractionDirectory, "gamestrings"))];
        files.Should().NotBeEmpty();

        foreach (string file in files)
        {
            string directory = Path.GetFileName(Path.GetDirectoryName(file)!);
            string[] parts = Path.GetFileNameWithoutExtension(file).Split('_');
            string name = directory == "data" ? parts[0] : parts.Length == 4 ? $"mapdata|{parts[3]}" : parts[2];

            JsonNode rebuilt = Rebuild(version, new FileKey(directory, name));

            JsonNode.DeepEquals(rebuilt, ReadJson(file)).Should().BeTrue($"{Path.GetFileName(file)} should be rebuilt, but was {rebuilt}");
        }
    }

    private static Dictionary<FileKey, JsonNode> CreateFiles(string version, string[] dataTypes, string[] locales)
    {
        Dictionary<FileKey, JsonNode> files = [];

        foreach (string dataType in dataTypes)
        {
            files[new FileKey("data", dataType)] = new JsonObject
            {
                ["meta"] = new JsonObject
                {
                    ["heroesVersion"] = version,
                    ["hdpVersion"] = AppVersion.GetAppVersion(),
                    ["itemsType"] = "Data",
                    ["dataType"] = Enum.Parse<DataType>(dataType, true).ToString(),
                    ["localizedText"] = "Extracted",
                    ["totalItems"] = 1,
                },
                ["items"] = CreateItems(version, dataType),
            };
        }

        foreach (string locale in locales)
        {
            files[new FileKey("gamestrings", locale)] = CreateGameStrings(version, locale, "HeroData", "hero");
            files[new FileKey("gamestrings", $"mapdata|{locale}")] = CreateGameStrings(version, locale, "MapData", "map");
        }

        return files;
    }

    // has all the properties that HDP writes for an item, since they are added when a patch is applied
    private static JsonObject CreateItems(string version, string dataType)
    {
        return dataType switch
        {
            "abillinkdata" => new JsonObject { ["17"] = "ReviveSelf" },
            "boostdata" => new JsonObject { ["Item"] = new JsonObject { ["hyperlinkId"] = $"Item{GetBuild(version)}", ["releaseDate"] = "2014-03-13" } },
            "typedescriptiondata" => new JsonObject { ["Item"] = new JsonObject { ["rewardIcon"] = $"icon_{GetBuild(version)}.png" } },
            _ => throw new ArgumentException($"No test items for '{dataType}'", nameof(dataType)),
        };
    }

    private static JsonObject CreateGameStrings(string version, string locale, string dataType, string item)
    {
        return new JsonObject
        {
            ["meta"] = new JsonObject
            {
                ["heroesVersion"] = version,
                ["hdpVersion"] = AppVersion.GetAppVersion(),
                ["itemsType"] = "GameStrings",
                ["dataTypes"] = new JsonArray(dataType),
                ["gameStringText"] = new JsonObject
                {
                    ["locale"] = locale.ToUpperInvariant(),
                    ["textType"] = "RawText",
                    ["hasLevelExpressions"] = true,
                    ["constantVars"] = new JsonObject { ["replaced"] = true, ["preserved"] = true },
                    ["styleVars"] = new JsonObject { ["replaced"] = true, ["preserved"] = true },
                },
            },
            ["items"] = new JsonObject
            {
                [item] = new JsonObject { ["name"] = new JsonObject { ["Item"] = $"Name {GetBuild(version)} {locale}" } },
            },
        };
    }

    private static string GetFileName(FileKey key, string version, bool isPatch = false)
    {
        string build = GetBuild(version);
        string extension = isPatch ? ".patch.json" : ".json";

        if (key.Directory == "data")
            return $"{key.Name}_{build}{extension}";

        return key.Name.StartsWith("mapdata|", StringComparison.Ordinal)
            ? $"gamestrings_mapdata_{build}_{key.Name["mapdata|".Length..]}{extension}"
            : $"gamestrings_{build}_{key.Name}{extension}";
    }

    private static string GetBuild(string version) => version.Split('.', '_')[3];

    private static JsonNode ReadJson(string filePath) => JsonNode.Parse(File.ReadAllText(filePath))!;

    private static void WriteJson(string filePath, JsonNode json)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
        File.WriteAllText(filePath, json.ToJsonString());
    }

    private JsonNode Rebuild(string version, FileKey key)
    {
        JsonNode hdpJson = ReadHdpJson(version);
        JsonNode file = ReadJson(Path.Join(GetVersionDirectory(version), key.Directory, hdpJson["files"]![$"[{key.Directory}]"]![key.Name]!.GetValue<string>()));

        if (hdpJson["json"]!.GetValue<string>() == "full")
            return file;

        PatchResult result = file.Deserialize<JsonPatch>()!.Apply(Rebuild(hdpJson["depends-on"]!.GetValue<string>(), key));
        result.IsSuccess.Should().BeTrue($"the patch of {key} in {version} should apply, but: {result.Error}");

        return result.Result!;
    }

    private void AddExtractedVersion(string version, string json, string dependsOn, string rootVersion, Dictionary<FileKey, JsonNode> files, string? hdpVersion)
    {
        _latestExtracted = version;
        _latestFiles = files;

        WriteHdpJson(version, json, dependsOn, rootVersion, true, files.Keys, hdpVersion ?? AppVersion.GetAppVersion());
        AddVersion(version);
    }

    private void WriteHdpJson(string version, string json, string dependsOn, string rootVersion, bool extracted, IEnumerable<FileKey> keys, string hdpVersion)
    {
        JsonObject data = [];
        JsonObject gameStrings = [];

        foreach (FileKey key in keys)
            (key.Directory == "data" ? data : gameStrings)[key.Name] = GetFileName(key, version, json == "patch");

        WriteJson(Path.Join(GetVersionDirectory(version), ".hdp.json"), new JsonObject
        {
            ["hdp"] = hdpVersion,
            ["json"] = json,
            ["depends-on"] = dependsOn,
            ["root-version"] = rootVersion,
            ["extracted"] = extracted,
            ["files"] = new JsonObject { ["[data]"] = data, ["[gamestrings]"] = gameStrings },
        });
    }

    private void AddVersion(string version)
    {
        _versions.Add(version);

        WriteJson(Path.Join(HeroesDataDirectory, ".version.json"), new JsonObject
        {
            ["latest"] = version,
            ["latest-full"] = _latestFull,
            ["date"] = "2026-01-01T00:00:00.0000000+00:00",
            ["versions"] = new JsonArray([.. _versions.Select(x => JsonValue.Create(x))]),
        });
    }

    // the name is the key in the .hdp.json file
    private sealed record FileKey(string Directory, string Name);
}
