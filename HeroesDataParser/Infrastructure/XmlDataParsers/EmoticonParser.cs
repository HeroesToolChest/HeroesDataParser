using Heroes.Element.Comparers;

namespace HeroesDataParser.Infrastructure.XmlDataParsers;

public class EmoticonParser : DataParser<Emoticon>
{
    public EmoticonParser(ILogger<EmoticonParser> logger, IOptions<RootOptions> options, IHeroesStormLoaderService heroesStormLoaderService, IGameStringTextService gameStringTextService)
    : base(logger, options, heroesStormLoaderService, gameStringTextService)
    {
    }

    public override string DataObjectType => "Emoticon";

    protected override void SetProperties(Emoticon elementObject, StormXmlElement stormElement)
    {
        SetImageProperties(elementObject, stormElement);

        if (stormElement.TryGetMemberValue("Expression", out StormXmlValue expressionValue))
            elementObject.Expression = expressionValue.GetString();

        if (stormElement.TryGetMemberValue("Description", out StormXmlValue descriptionValue))
            elementObject.Description = GameStringTextService.GetGameStringTextFromId(descriptionValue.GetString());

        foreach ((_, StormXmlMember universalAlias) in stormElement.GetArrayItems("UniversalAliasArray"))
        {
            elementObject.UniversalAliases.Add(universalAlias.Value.GetString());
        }

        foreach ((_, StormXmlMember localizedAliasItem) in stormElement.GetArrayItems("LocalizedAliasArray"))
        {
            GameStringText? localizedAlias = GameStringTextService.GetGameStringTextFromId(localizedAliasItem.Value.GetString());
            if (localizedAlias is not null)
            {
                elementObject.LocalizedAliases.Add(localizedAlias);
            }
        }

        if (stormElement.TryGetMember("SearchTextArray", out StormXmlArray? searchTextArrayData))
        {
            HashSet<GameStringText> searchTexts = new(new GameStringTextEqualityComparer());

            foreach (StormXmlValue searchTextValue in searchTextArrayData.GetItemValues())
            {
                GameStringText? searchText = GameStringTextService.GetGameStringTextFromId(searchTextValue.GetString());
                if (searchText is not null && !string.IsNullOrWhiteSpace(searchText.RawText))
                {
                    searchTexts.Add(searchText);
                }
            }

            if (searchTexts.Count > 0)
            {
                elementObject.SearchText = GameStringTextService.GetGameStringText(string.Join(' ', searchTexts));
            }
        }

        if (stormElement.TryGetMember("Flags", out StormXmlArray? flagsData))
        {
            if (flagsData.TryGetIndexValue("CaseSensitive", out StormXmlValue caseSensitiveValue))
                elementObject.IsCaseSensitive = caseSensitiveValue.GetInt32() == 1;

            if (flagsData.TryGetIndexValue("Hidden", out StormXmlValue hiddenValue))
                elementObject.IsHidden = hiddenValue.GetInt32() == 1;
        }

        if (stormElement.TryGetMemberValue("Hero", out StormXmlValue heroValue))
            elementObject.HeroId = heroValue.GetString();

        if (stormElement.TryGetMemberValue("Skin", out StormXmlValue skinValue))
            elementObject.SkinId = skinValue.GetString();
    }

    private static string GetStaticImageOutputFileName(ImageFileNamePath imageFilePath, int index)
    {
        ReadOnlySpan<char> fileName = Path.GetFileNameWithoutExtension(imageFilePath.Image);
        ReadOnlySpan<char> extension = Path.GetExtension(imageFilePath.Image);

        return $"{fileName}_{index}{extension}";
    }

    private void SetImageProperties(Emoticon elementObject, StormXmlElement stormElement)
    {
        int index = 0;
        int count = 0;
        int durationPerFrame = 0;
        int width = 0;

        // the Image element can have an Index attribute, which makes it an array
        if (stormElement.TryGetMember("Image", out StormXmlArray? imageData))
        {
            if (imageData.TryGetMemberOfAny("TextureSheet", out StormXmlArray? textureSheetData))
            {
                SetTextureSheetProperties(elementObject, textureSheetData.Value.GetString());
            }

            if (imageData.TryGetMemberOfAny("Index", out StormXmlArray? indexData))
                index = indexData.Value.GetInt32();

            if (imageData.TryGetMemberOfAny("Width", out StormXmlArray? widthData))
                width = widthData.Value.GetInt32();

            if (imageData.TryGetMemberOfAny("Count", out StormXmlArray? countData))
                count = countData.Value.GetInt32();

            if (imageData.TryGetMemberOfAny("DurationPerFrame", out StormXmlArray? durationPerFrameData))
                durationPerFrame = durationPerFrameData.Value.GetInt32();

            if (count > 0 && durationPerFrame > 0)
            {
                elementObject.Animation = new()
                {
                    Texture = GetStaticImageOutputFileName(elementObject.TextureSheet.ImagePath),
                    Frames = count,
                    Duration = durationPerFrame,
                    Columns = elementObject.TextureSheet.Columns,
                    Rows = elementObject.TextureSheet.Rows,
                    Width = width,
                };
            }
            else
            {
                elementObject.Index = index;
                elementObject.Width = width;
            }

            SetImageFilePath(elementObject, elementObject.TextureSheet.ImagePath);
        }
    }

    private void SetTextureSheetProperties(Emoticon elementObject, string textureSheetId)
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

    private void SetImageFilePath(Emoticon elementObject, string? texture)
    {
        ImageFileNamePath? imageFilePath;

        if (elementObject.Animation is not null)
            imageFilePath = GetAnimatedImageFilePath(texture);
        else
            imageFilePath = GetStaticImageFilePath(texture);

        if (imageFilePath is not null)
        {
            if (elementObject.Animation is null)
                elementObject.Image = GetStaticImageOutputFileName(imageFilePath, elementObject.Index);
            else
                elementObject.Image = imageFilePath.Image;

            if (elementObject is IImagePath imagePathObject)
                imagePathObject.ImagePath = imageFilePath.FilePath;
        }
        else if (!string.IsNullOrWhiteSpace(texture))
        {
            if (Logger.IsEnabled(LogLevel.Warning))
                Logger.LogWarning("Could not get storm asset file from {texture}", texture);
        }
    }
}
