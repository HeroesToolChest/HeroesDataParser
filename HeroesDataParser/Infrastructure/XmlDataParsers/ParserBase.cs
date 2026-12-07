namespace HeroesDataParser.Infrastructure.XmlDataParsers;

public abstract class ParserBase
{
    public const string StaticImageFileExtension = "png";
    public const string GifImageFileExtension = "gif";
    public const string APngImageFileExtension = "apng";

    private readonly ILogger _logger;
    private readonly RootOptions _options;
    private readonly IHeroesStormLoaderService _heroesStormLoaderService;
    private readonly IGameStringTextService _gameStringTextService;

    protected ParserBase(ILogger logger, IOptions<RootOptions> options, IHeroesStormLoaderService heroesStormLoaderService, IGameStringTextService gameStringTextService)
    {
        _logger = logger;
        _options = options.Value;
        _heroesStormLoaderService = heroesStormLoaderService;
        _gameStringTextService = gameStringTextService;
    }

    protected ILogger Logger => _logger;

    protected RootOptions Options => _options;

    protected HeroesLoader HeroesLoader => _heroesStormLoaderService.HeroesLoader;

    protected StormCatalog StormCatalog => _heroesStormLoaderService.HeroesLoader.StormCatalog;

    protected IGameStringTextService GameStringTextService => _gameStringTextService;

    /// <summary>
    /// Gets the image output file name for the given file path.
    /// </summary>
    /// <param name="filePath">Path should (probably) start with Assets\Textures\.</param>
    /// <returns>The filename in lowercase and as a .png.</returns>
    protected string GetStaticImageOutputFileName(string? filePath)
    {
        return GetImageOutputFileName(filePath, StaticImageFileExtension);
    }

    /// <summary>
    /// Gets the static image file path for the given assets texture path.
    /// </summary>
    /// <param name="assetsTexturePath">Path should start with Assets\Textures\.</param>
    /// <returns>An <see cref="ImageFileNamePath"/> if the texture exists; otherwise, <see langword="null"/>.</returns>
    protected ImageFileNamePath? GetStaticImageFilePath(string? assetsTexturePath)
    {
        return GetImageFilePath(assetsTexturePath, StaticImageFileExtension);
    }

    /// <summary>
    /// Gets the animated image file path for the given assets texture path.
    /// </summary>
    /// <param name="assetsTexturePath">Path should start with Assets\Textures\.</param>
    /// <returns>An <see cref="ImageFileNamePath"/> if the texture exists; otherwise, <see langword="null"/>.</returns>
    protected ImageFileNamePath? GetAnimatedImageFilePath(string? assetsTexturePath)
    {
        return Options.Hidden.AnimatedImageType switch
        {
            AnimatedImageType.APNG => GetImageFilePath(assetsTexturePath, APngImageFileExtension),
            AnimatedImageType.GIF => GetImageFilePath(assetsTexturePath, GifImageFileExtension),
            _ => GetImageFilePath(assetsTexturePath, APngImageFileExtension),
        };
    }

    protected ImageFileNamePath? GetImageFilePath(StormXmlValue value)
    {
        return GetStaticImageFilePath(value.GetString());
    }

    /// <summary>
    /// Gets the per level scaling of a field of an element, both as written (<see cref="StormNumber.Value"/>, e.g. 0.04)
    /// and as the game stores it (<see cref="StormNumber.FixedValue"/>, e.g. 0.0400390625).
    /// </summary>
    /// <param name="element">The element.</param>
    /// <param name="field">The field (e.g. <c>LifeMax</c> or <c>Cost[0].Vital[Energy]</c>).</param>
    /// <param name="scaling">The scaling, if there is one.</param>
    /// <returns><see langword="true"/> if the field has a scaling.</returns>
    protected bool TryGetScaling(StormXmlElement element, string? field, out StormNumber scaling)
    {
        return TryGetScaling(element.ElementNameWithDeclaration, element.Id, field, out scaling);
    }

    /// <summary>
    /// Gets the per level scaling of a field of an element, both as written (<see cref="StormNumber.Value"/>, e.g. 0.04)
    /// and as the game stores it (<see cref="StormNumber.FixedValue"/>, e.g. 0.0400390625).
    /// </summary>
    /// <param name="elementName">The element name with its type letter (e.g. <c>CUnit</c>).</param>
    /// <param name="id">The id of the element.</param>
    /// <param name="field">The field (e.g. <c>LifeMax</c> or <c>Cost[0].Vital[Energy]</c>).</param>
    /// <param name="scaling">The scaling, if there is one.</param>
    /// <returns><see langword="true"/> if the field has a scaling.</returns>
    protected bool TryGetScaling(string elementName, string? id, string? field, out StormNumber scaling)
    {
        scaling = default;

        if (!StormCatalog.TryGetCatalogName(elementName, out string? catalogName))
        {
            Logger.LogWarning("Could not get catalog name for element {ElementName}", elementName);
            return false;
        }

        if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(field))
        {
            Logger.LogWarning("Id {Id} or field {Field} is empty or null", id, field);
            return false;
        }

        return StormCatalog.TryGetScaling(catalogName, id, field, out scaling);
    }

    /// <summary>
    /// Creates an <see cref="ImagePath"/> to read the file of a <see cref="StormFile"/>.
    /// The path is relative to the mods directory, which <see cref="HeroesLoader.GetFile(string, string?)"/> reads from for any source.
    /// </summary>
    /// <param name="stormFile">The file.</param>
    /// <returns>An <see cref="ImagePath"/>.</returns>
    private protected static ImagePath CreateImagePath(StormFile stormFile)
    {
        return stormFile.IsInMpqArchive
            ? new() { FilePath = stormFile.MpqFilePath, MpqEntryPath = stormFile.MpqEntryPath }
            : new() { FilePath = stormFile.RelativePath };
    }

    private ImageFileNamePath? GetImageFilePath(string? assetsTexturePath, string fileExtension)
    {
        if (string.IsNullOrWhiteSpace(assetsTexturePath) || !StormCatalog.TryGetAssetFile(assetsTexturePath, out StormFile? stormAssetFile))
            return null;

        string image = GetImageOutputFileName(stormAssetFile.RelativePath, fileExtension);

        return new ImageFileNamePath(image, CreateImagePath(stormAssetFile));
    }

    private string GetImageOutputFileName(ReadOnlySpan<char> filePath, string fileExtension)
    {
        if (filePath.IsEmpty)
            return string.Empty;

        string normalizedPath = Heroes.StormData.Paths.PathNormalizer.NormalizePath(filePath);

        return Path.ChangeExtension(Path.GetFileName(normalizedPath), fileExtension);
    }
}
