namespace HeroesDataParser.Infrastructure.XmlDataParsers;

public class TypeDescriptionParser : DataParser<TypeDescription>
{
    public TypeDescriptionParser(ILogger<TypeDescriptionParser> logger, IOptions<RootOptions> options, IHeroesStormLoaderService heroesStormLoaderService, IGameStringTextService gameStringTextService)
        : base(logger, options, heroesStormLoaderService, gameStringTextService)
    {
    }

    public override string DataObjectType => "TypeDescription";

    protected override void SetProperties(TypeDescription elementObject, StormXmlElement stormElement)
    {
        SetNameProperty(elementObject, stormElement);

        // the RewardIcon element can have an Index attribute, which makes it an array
        if (stormElement.TryGetMember("RewardIcon", out StormXmlArray? rewardIconData))
        {
            if (rewardIconData.TryGetMemberOfAny("Index", out StormXmlArray? indexAttribute))
                elementObject.IconSlot = indexAttribute.Value.GetInt32();

            if (rewardIconData.TryGetMemberOfAny("TextureSheet", out StormXmlArray? textureSheetData))
            {
                string texture = textureSheetData.Value.GetString();

                SetTextureSheetProperties(elementObject, texture);
                SetRewardIcon(elementObject, elementObject.TextureSheet.ImagePath);
            }
        }

        if (stormElement.TryGetMemberValue("LargeIcon", out StormXmlValue largeIconData))
        {
            string texture = largeIconData.GetString();
            ImageFileNamePath? imageFilePath = GetStaticImageFilePath(texture);

            if (imageFilePath is not null)
            {
                elementObject.LargeIcon = imageFilePath.Image;
                elementObject.LargeIconPath = imageFilePath.FilePath;
            }
            else if (!string.IsNullOrWhiteSpace(texture))
            {
                if (Logger.IsEnabled(LogLevel.Warning))
                    Logger.LogWarning("Could not get storm asset file from {texture}", texture);
            }
        }
    }

    private void SetRewardIcon(TypeDescription elementObject, string? texture)
    {
        ImageFileNamePath? imageFilePath = GetStaticImageFilePath(texture);

        if (imageFilePath is not null)
        {
            elementObject.RewardIcon = $"storm_ui_heroes_reward_icon_{elementObject.Id.ToLowerInvariant()}.{StaticImageFileExtension}";
            elementObject.RewardIconPath = imageFilePath.FilePath;
        }
        else if (!string.IsNullOrWhiteSpace(texture))
        {
            if (Logger.IsEnabled(LogLevel.Warning))
                Logger.LogWarning("Could not get storm asset file from {texture}", texture);
        }
    }

    private void SetTextureSheetProperties(TypeDescription elementObject, string textureSheetId)
    {
        if (!StormCatalog.TryGetElement("TextureSheet", textureSheetId, out StormXmlElement? textureSheetElement))
            return;

        if (textureSheetElement.TryGetMemberValue("Image", out StormXmlValue imageValue))
            elementObject.TextureSheet.ImagePath = imageValue.GetString();

        if (textureSheetElement.TryGetMemberValue("Rows", out StormXmlValue rowsValue))
            elementObject.TextureSheet.Rows = rowsValue.GetInt32();

        if (textureSheetElement.TryGetMemberValue("Columns", out StormXmlValue columnsValue))
            elementObject.TextureSheet.Columns = columnsValue.GetInt32();
    }
}
