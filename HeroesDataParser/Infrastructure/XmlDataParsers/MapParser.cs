using Serilog.Context;

namespace HeroesDataParser.Infrastructure.XmlDataParsers;

public class MapParser : DataParser<Map>
{
    private readonly ILogger<MapParser> _logger;

    public MapParser(ILogger<MapParser> logger, IOptions<RootOptions> options, IHeroesStormLoaderService heroesStormLoaderService, IGameStringTextService gameStringTextService)
        : base(logger, options, heroesStormLoaderService, gameStringTextService)
    {
        _logger = logger;
    }

    public override string DataObjectType => "Map";

    // id is mapTitle
    public override Map? Parse(string id)
    {
        _logger.LogTrace("Parsing map title {MapTitle}", id);

        if (!HeroesLoader.TryGetStormMap(id, out StormMap? stormMap))
        {
            _logger.LogWarning("Could not find s2m data for map title {MapTitle}", id);
            return null;
        }

        using (LogContext.PushProperty("s2ma", stormMap.S2MAFilePath))
        using (LogContext.PushProperty("s2mv", stormMap.S2MVFilePath))
        {
            Map map = new(id)
            {
                MapId = stormMap.MapId,
                MapLink = stormMap.MapLink,
                MapSize = new MapSize(stormMap.MapSize.X, stormMap.MapSize.Y),
            };

            if (!StormCatalog.TryGetElement(DataObjectType, stormMap.MapLink, out StormXmlElement? stormElement))
                _logger.LogWarning("No storm element found for map link {MapLink} of map title {MapTitle}", stormMap.MapLink, id);
            else
                SetDataFromXmlFiles(stormElement, map, stormMap);

            SetMapName(map, stormMap);
            SetPreviewImage(map, stormMap);
            SetMinimapImages(map, stormMap);

            XElement? loadingScreenElement = GetLoadingScreenElement(stormMap);
            if (loadingScreenElement is not null)
            {
                SetLoadingScreenImage(map, loadingScreenElement);
                SetMapObjectives(map, loadingScreenElement);
            }

            _logger.LogTrace("Parsing map title {MapTitle} complete", id);

            return map;
        }
    }

    protected override void SetProperties(Map elementObject, StormXmlElement stormElement)
    {
        // Parse method was overridden, so this method is not needed
        return;
    }

    private static bool IsHidden(XElement frameElement)
    {
        return bool.TryParse(frameElement.Element("Visible")?.Attribute("val")?.Value, out bool visibleResult) && !visibleResult;
    }

    private static string GetImagePath(string path)
    {
        return Path.ChangeExtension(Path.GetFileName(path), StaticImageFileExtension);
    }

    private static string GetImagePathWithAppender(string path, string appender)
    {
        return $"{Path.GetFileNameWithoutExtension(path)}_{new string([.. appender.ToLowerInvariant().Where(static x => !char.IsWhiteSpace(x) && !char.IsPunctuation(x))])}.{StaticImageFileExtension}";
    }

    private void SetMapName(Map map, StormMap stormMap)
    {
        if (stormMap.NameByLocale.TryGetValue(Options.CurrentLocale, out string? name))
            map.Name = new GameStringText(name, Options.CurrentLocale);
    }

    private void SetDataFromXmlFiles(StormXmlElement stormElement, Map map, StormMap stormMap)
    {
        if (stormElement.TryGetMemberValue("DraftIntroImage", out StormXmlValue draftIntroImageData))
        {
            string imagePath = draftIntroImageData.GetString();

            if (imagePath.StartsWith("assets", StringComparison.OrdinalIgnoreCase))
            {
                if (StormCatalog.TryGetAssetFile(imagePath, out StormFile? stormAssetFile))
                {
                    map.LoadingScreenImage = GetImagePath(stormAssetFile.RelativePath);
                    map.LoadingScreenImagePath = CreateImagePath(stormAssetFile);
                }
            }
            else
            {
                // mpq file
                map.LoadingScreenImage = GetImagePath(imagePath);
                map.LoadingScreenImagePath = new ImagePath()
                {
                    FilePath = stormMap.S2MAFilePath,
                    MpqEntryPath = imagePath,
                };
            }
        }
    }

    private void SetPreviewImage(Map map, StormMap stormMap)
    {
        ImageFileNamePath? imageFilePath = GetMapImageFilePath(map, stormMap, stormMap.ReplayPreviewImagePath);
        if (imageFilePath is null)
            return;

        map.ReplayPreviewImage = imageFilePath.Image;
        map.ReplayPreviewImagePath = imageFilePath.FilePath;
    }

    private void SetMinimapImages(Map map, StormMap stormMap)
    {
        ImageFileNamePath? customMinimapFilePath = GetMapImageFilePath(map, stormMap, stormMap.CustomMinimapImagePath);
        if (customMinimapFilePath is not null)
        {
            map.CustomMinimapImage = customMinimapFilePath.Image;
            map.CustomMinimapImagePath = customMinimapFilePath.FilePath;
        }

        ImageFileNamePath? minimapHoverFilePath = GetMapImageFilePath(map, stormMap, stormMap.MinimapHoverImagePath);
        if (minimapHoverFilePath is not null)
        {
            map.MinimapHoverImage = minimapHoverFilePath.Image;
            map.MinimapHoverImagePath = minimapHoverFilePath.FilePath;
        }
    }

    // the image is either an asset file or a file in the map's mpq file
    private ImageFileNamePath? GetMapImageFilePath(Map map, StormMap stormMap, string imagePath)
    {
        if (string.IsNullOrWhiteSpace(imagePath))
            return null;

        if (imagePath.StartsWith("assets", StringComparison.OrdinalIgnoreCase))
        {
            if (!StormCatalog.TryGetAssetFile(imagePath, out StormFile? stormAssetFile))
                return null;

            return new ImageFileNamePath(GetImagePath(stormAssetFile.RelativePath), CreateImagePath(stormAssetFile));
        }

        string? mpqEntryPath = GetMpqEntryPath(stormMap.S2MAFilePath, imagePath);
        if (mpqEntryPath is null)
        {
            _logger.LogWarning("Could not find map image {ImagePath} in mpq {S2MAFilePath}", imagePath, stormMap.S2MAFilePath);
            return null;
        }

        // the maps use the same file names, so the map id is added to make them unique
        return new ImageFileNamePath(GetImagePathWithAppender(imagePath, map.Id), new ImagePath()
        {
            FilePath = stormMap.S2MAFilePath,
            MpqEntryPath = mpqEntryPath,
        });
    }

    // the path set for the map is not always where the image is: it can be in one of the base directories or have the other image extension
    private string? GetMpqEntryPath(string s2maFilePath, string imagePath)
    {
        return FindMpqEntryPath(imagePath) ?? Path.GetExtension(imagePath).ToLowerInvariant() switch
        {
            ".dds" => FindMpqEntryPath(Path.ChangeExtension(imagePath, ".tga")),
            ".tga" => FindMpqEntryPath(Path.ChangeExtension(imagePath, ".dds")),
            _ => null,
        };

        string? FindMpqEntryPath(string path)
        {
            string fileName = Path.GetFileName(path);

            string[] mpqEntryPaths =
            [
                path,
                $@"base.stormassets\{fileName}",
                $@"base.stormdata\{fileName}",
            ];

            return mpqEntryPaths.FirstOrDefault(x => HeroesLoader.FileExists(s2maFilePath, x));
        }
    }

    private XElement? GetLoadingScreenElement(StormMap stormMap)
    {
        if (!StormCatalog.TryGetStormLayoutFile(stormMap.LayoutFilePath, out StormFile? layoutStormFile))
        {
            _logger.LogWarning("No StormFile found for {LayoutFilePath}", stormMap.LayoutFilePath);

            return null;
        }

        if (!HeroesLoader.FileExists(layoutStormFile))
        {
            _logger.LogWarning("No layout file found for {@LayoutStormFile}", layoutStormFile);

            return null;
        }

        XDocument document = GetLayoutDocument(layoutStormFile);

        XElement? frameElement = document.Root?.Element("Frame");
        if (frameElement is null)
        {
            _logger.LogWarning("Could not find the Frame element for {@LayoutStormFile}", layoutStormFile);
            return null;
        }

        if (frameElement.Attribute("name")?.Value.Equals(Path.GetFileNameWithoutExtension(stormMap.LayoutLoadingScreenFrame), StringComparison.OrdinalIgnoreCase) is not true)
        {
            _logger.LogWarning("No element found for Frame {LayoutLoadingScreenFrame}", stormMap.LayoutLoadingScreenFrame);
            return null;
        }

        return frameElement;
    }

    // the background set in the layout is used instead of the draft image, which stays if there is none or it could not be found
    private void SetLoadingScreenImage(Map map, XElement loadingScreenElement)
    {
        XElement? backgroundElement = loadingScreenElement.Elements("Frame")
            .FirstOrDefault(x => x.Attribute("name")?.Value.Equals("BackgroundImage", StringComparison.OrdinalIgnoreCase) is true);

        string? texturePath = GetResolvedTexturePath(backgroundElement?.Element("Texture")?.Attribute("val")?.Value);
        if (string.IsNullOrEmpty(texturePath) || !StormCatalog.TryGetAssetFile(texturePath, out StormFile? stormAssetFile))
            return;

        map.LoadingScreenImage = GetImagePath(stormAssetFile.RelativePath);
        map.LoadingScreenImagePath = CreateImagePath(stormAssetFile);
    }

    private void SetMapObjectives(Map map, XElement loadingScreenElement)
    {
        // some loading screens hide the objectives, which have no data
        IEnumerable<XElement> mapObjectiveFrames = loadingScreenElement.Elements("Frame")
            .Where(e => e.Attribute("name")?.Value.StartsWith("MapObjective", StringComparison.OrdinalIgnoreCase) is true && !IsHidden(e));

        foreach (XElement mapObjectiveElement in mapObjectiveFrames)
        {
            MapObjective mapObjective = new();

            foreach (MapObjectiveIcon mapObjectiveIcon in GetMapObjectiveIcons(mapObjectiveElement))
                mapObjective.Icons.Add(mapObjectiveIcon);

            mapObjective.Title = GetTitleText(mapObjectiveElement);
            mapObjective.Description = GetDescriptionText(mapObjectiveElement);

            map.MapObjectives.Add(mapObjective);
        }
    }

    private XDocument GetLayoutDocument(StormFile layoutStormFile)
    {
        using Stream layoutFileStream = HeroesLoader.GetFile(layoutStormFile);
        return XDocument.Load(layoutFileStream);
    }

    private IEnumerable<MapObjectiveIcon> GetMapObjectiveIcons(XElement mapObjectiveElement)
    {
        IEnumerable<XElement> mapIconElements = mapObjectiveElement.Elements("Frame")
            .Where(x => x.Attribute("name")?.Value.StartsWith("Icon", StringComparison.OrdinalIgnoreCase) is true);

        foreach (XElement mapIconElement in mapIconElements)
        {
            MapObjectiveIcon mapIcon = new();

            string? texturePath = mapIconElement.Element("Texture")?.Attribute("val")?.Value;
            string? resolvedTexturePath = GetResolvedTexturePath(texturePath);

            if (!string.IsNullOrEmpty(resolvedTexturePath))
            {
                if (StormCatalog.TryGetAssetFile(resolvedTexturePath, out StormFile? stormAssetFile))
                {
                    mapIcon.Image = Path.ChangeExtension(Path.GetFileName(stormAssetFile.RelativePath), StaticImageFileExtension);
                    mapIcon.ImagePath = CreateImagePath(stormAssetFile);
                }
                else
                {
                    _logger.LogWarning("Could not get storm asset file from {TexturePath}", resolvedTexturePath);
                }
            }

            if (int.TryParse(mapIconElement.Element("Height")?.Attribute("val")?.Value, out int heightResult))
                mapIcon.Height = heightResult;

            if (bool.TryParse(mapIconElement.Element("ScaleWidthToTexture")?.Attribute("val")?.Value, out bool scaleResult))
                mapIcon.ScaleWidth = scaleResult;

            yield return mapIcon;
        }
    }

    private GameStringText? GetTitleText(XElement mapObjectiveElement)
    {
        XElement? objectiveTitleElement = mapObjectiveElement.Elements("Frame")
            .Where(x => x.Attribute("name")?.Value.Equals("ObjectiveTitle", StringComparison.OrdinalIgnoreCase) is true)
            .FirstOrDefault();

        string? titleValue = objectiveTitleElement?.Element("Text")?.Attribute("val")?.Value;

        return GetResolvedTextPath(titleValue);
    }

    private GameStringText? GetDescriptionText(XElement mapObjectiveElement)
    {
        XElement? objectiveDescriptionElement = mapObjectiveElement.Elements("Frame")
            .Where(x => x.Attribute("name")?.Value.Equals("ObjectiveDescription", StringComparison.OrdinalIgnoreCase) is true)
            .FirstOrDefault();

        string? descriptionValue = objectiveDescriptionElement?.Element("Text")?.Attribute("val")?.Value;

        return GetResolvedTextPath(descriptionValue);
    }

    private string? GetResolvedTexturePath(string? assetPath)
    {
        if (string.IsNullOrEmpty(assetPath))
            return null;

        if (assetPath.StartsWith('@'))
        {
            return StormCatalog.TryGetAssetString(assetPath.AsSpan()[1..], out string? assetString) ? assetString : null;
        }

        return assetPath;
    }

    private GameStringText? GetResolvedTextPath(string? assetPath)
    {
        if (string.IsNullOrEmpty(assetPath))
            return null;

        if (assetPath.StartsWith('@'))
        {
            ReadOnlySpan<char> assetPathLookup = assetPath.AsSpan()[1..];

            if (!StormCatalog.AssetStringExists(assetPathLookup))
                return GameStringTextService.GetGameStringTextFromId(assetPathLookup.ToString());
        }

        return new GameStringText(assetPath);
    }
}
