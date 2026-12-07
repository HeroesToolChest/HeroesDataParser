using Serilog.Context;

namespace HeroesDataParser.Infrastructure.XmlDataParsers;

public abstract class DataParser<T> : ParserBase, IDataParser<T>
    where T : ElementObject, IElementObject
{
    public DataParser(ILogger logger, IOptions<RootOptions> options, IHeroesStormLoaderService heroesStormLoaderService, IGameStringTextService gameStringTextService)
        : base(logger, options, heroesStormLoaderService, gameStringTextService)
    {
    }

    public abstract string DataObjectType { get; }

    /// <summary>
    /// Gets the allowed element types for this parser. Leave empty to allow all types.
    /// </summary>
    protected virtual string[] AllowedElementTypes { get; } = [];

    public virtual T? Parse(string id)
    {
        if (string.IsNullOrEmpty(id))
        {
            Logger.LogTrace("Id is null or empty");
            return null;
        }

        Logger.LogTrace("Parsing id {Id}", id);

        if (!StormCatalog.TryGetElement(DataObjectType, id, out StormXmlElement? stormElement))
        {
            Logger.LogWarning("Could not find data for id {Id}", id);
            return null;
        }

        if (AllowedElementTypes.Length > 0 && !AllowedElementTypes.Contains(stormElement.ElementNameWithDeclaration))
        {
            Logger.LogTrace("Element type {ElementType} for id {Id} is not allowed", stormElement.ElementNameWithDeclaration, id);
            return null;
        }

        if (stormElement.IsDefault)
        {
            Logger.LogTrace("Element for id {Id} is a default element", id);
            return null;
        }

        T? elementObject = (T?)Activator.CreateInstance(typeof(T), id) ?? throw new InvalidOperationException($"Failed to create instance of type {typeof(T)} for id {id}");

        using (LogContext.PushProperty("XmlPaths", stormElement.StormFiles.Select(x => x.RelativePath)))
        {
            SetProperties(elementObject, stormElement);

            Logger.LogTrace("Parsing id {Id} complete", id);

            return elementObject;
        }
    }

    /// <summary>
    /// Sets the properties of the <paramref name="elementObject"/> from the <paramref name="stormElement"/>.
    /// </summary>
    /// <param name="elementObject">The type of the element.</param>
    /// <param name="stormElement">The source of data.</param>
    protected abstract void SetProperties(T elementObject, StormXmlElement stormElement);

    protected void SetNameProperty(T elementObject, StormXmlElement stormElement)
    {
        if (elementObject is not IName nameObject)
            return;

        if (stormElement.TryGetMemberValue("Name", out StormXmlValue nameValue))
            nameObject.Name = GameStringTextService.GetGameStringTextFromId(nameValue.GetString());
    }

    protected void SetHyperlinkIdProperty(T elementObject, StormXmlElement stormElement)
    {
        if (elementObject is not IHyperlinkId hyperlinkIdObject)
            return;

        if (stormElement.TryGetMemberValue("HyperlinkId", out StormXmlValue hyperlinkIdValue))
            hyperlinkIdObject.HyperlinkId = hyperlinkIdValue.GetString();
    }

    protected void SetRarityProperty(T elementObject, StormXmlElement stormElement)
    {
        if (elementObject is not IRarity rarityObject)
            return;

        if (stormElement.TryGetMemberValue("Rarity", out StormXmlValue rarityValue) && Enum.TryParse(rarityValue.GetString(), out Rarity rarity))
            rarityObject.Rarity = rarity;
    }

    protected void SetEventNameProperty(T elementObject, StormXmlElement stormElement)
    {
        if (elementObject is not IEventName eventNameObject)
            return;

        if (stormElement.TryGetMemberValue("EventName", out StormXmlValue eventNameValue))
            eventNameObject.Event = eventNameValue.GetString();
    }

    protected void SetDescriptionProperty(T elementObject, StormXmlElement stormElement)
    {
        if (elementObject is not IDescription descriptionObject)
            return;

        if (stormElement.TryGetMemberValue("Description", out StormXmlValue descriptionValue))
            descriptionObject.Description = GameStringTextService.GetGameStringTextFromId(descriptionValue.GetString());
    }

    protected void SetInfoTextProperty(T elementObject, StormXmlElement stormElement)
    {
        if (elementObject is not IInfoText infoTextObject)
            return;

        if (stormElement.TryGetMemberValue("InfoText", out StormXmlValue infoTextValue))
            infoTextObject.InfoText = GameStringTextService.GetGameStringTextFromId(infoTextValue.GetString());
    }

    protected void SetImageProperty(T elementObject, StormXmlElement stormElement)
    {
        if (elementObject is not IImage imageObject)
            return;

        if (stormElement.TryGetMemberValue("TileTexture", out StormXmlValue tileTextureValue))
        {
            ImageFileNamePath? imageFilePath = GetImageFilePath(tileTextureValue);
            if (imageFilePath is not null)
            {
                imageObject.Image = imageFilePath.Image;
                if (elementObject is IImagePath imagePathObject)
                    imagePathObject.ImagePath = imageFilePath.FilePath;
            }
            else
            {
                if (Logger.IsEnabled(LogLevel.Warning))
                    Logger.LogWarning("Could not get storm asset file from {TileTexturePath}", tileTextureValue.GetString());
            }
        }
    }
}
