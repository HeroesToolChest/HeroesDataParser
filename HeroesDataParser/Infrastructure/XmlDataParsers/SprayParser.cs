namespace HeroesDataParser.Infrastructure.XmlDataParsers;

public class SprayParser : LoadoutItemParserBase<Spray>
{
    public SprayParser(ILogger<SprayParser> logger, IOptions<RootOptions> options, IHeroesStormLoaderService heroesStormLoaderService, IGameStringTextService gameStringTextService)
    : base(logger, options, heroesStormLoaderService, gameStringTextService)
    {
    }

    public override string DataObjectType => "Spray";

    protected override void SetAdditionalProperties(Spray collectionObject, StormXmlElement stormElement)
    {
        int animCount = 0;
        int animDuration = 0;

        string? texture = null;

        if (stormElement.TryGetMemberValue("AnimCount", out StormXmlValue animCountData))
            animCount = animCountData.GetInt32();

        if (stormElement.TryGetMemberValue("AnimDuration", out StormXmlValue animDurationData))
            animDuration = animDurationData.GetInt32();

        if (stormElement.TryGetMemberValue("Texture", out StormXmlValue textureData))
            texture = textureData.GetString();

        if (animCount > 0 && animDuration > 0)
        {
            collectionObject.Animation = new SprayAnimation
            {
                Texture = GetStaticImageOutputFileName(texture),
                Frames = animCount,
                Duration = animDuration,
            };
        }

        ImageFileNamePath? imageFilePath;

        if (collectionObject.Animation is not null)
            imageFilePath = GetAnimatedImageFilePath(texture);
        else
            imageFilePath = GetStaticImageFilePath(texture);

        if (imageFilePath is not null)
        {
            collectionObject.Image = imageFilePath.Image;
            if (collectionObject is IImagePath imagePathObject)
                imagePathObject.ImagePath = imageFilePath.FilePath;
        }
        else if (!string.IsNullOrWhiteSpace(texture))
        {
            if (Logger.IsEnabled(LogLevel.Warning))
                Logger.LogWarning("Could not get storm asset file from {texture}", texture);
        }
    }
}
