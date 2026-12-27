namespace HeroesDataParser.Infrastructure.XmlDataParsers;

public class RewardPortraitParser : StoreItemParserBase<RewardPortrait>
{
    public RewardPortraitParser(ILogger<RewardPortraitParser> logger, IOptions<RootOptions> options, IHeroesStormLoaderService heroesStormLoaderService, IGameStringTextService gameStringTextService)
        : base(logger, options, heroesStormLoaderService, gameStringTextService)
    {
    }

    public override string DataObjectType => "Reward";

    protected override string[] AllowedElementTypes => ["CRewardPortrait"];

    protected override void SetAdditionalProperties(RewardPortrait collectionObject, StormXmlElement stormElement)
    {
        if (stormElement.TryGetMemberValue("DescriptionUnearned", out StormXmlValue descriptionUnearnedData))
            collectionObject.DescriptionUnearned = GameStringTextService.GetGameStringTextFromId(descriptionUnearnedData.GetString());

        if (stormElement.TryGetMemberValue("PortraitPack", out StormXmlValue portraitPackIdData))
        {
            string portraitPackId = portraitPackIdData.GetString();

            if (StormCatalog.ElementExists("PortraitPack", portraitPackId))
                collectionObject.PortraitPackId = portraitPackId;
        }

        if (stormElement.TryGetMemberValue("Hero", out StormXmlValue heroIdData))
            collectionObject.HeroId = heroIdData.GetString();

        if (stormElement.TryGetMemberValue("IconSlot", out StormXmlValue iconSlotData))
            collectionObject.IconSlot = iconSlotData.GetInt32();

        if (stormElement.TryGetMemberValue("IconFile", out StormXmlValue iconFileData))
        {
            string filePath = iconFileData.GetString();

            collectionObject.TextureSheet.ImagePath = filePath;
            collectionObject.TextureSheet.Image = Path.ChangeExtension(filePath, StaticImageFileExtension);
        }

        if (stormElement.TryGetMemberValue("IconCols", out StormXmlValue iconColsData))
            collectionObject.TextureSheet.Columns = iconColsData.GetInt32();

        if (stormElement.TryGetMemberValue("IconRows", out StormXmlValue iconRowsData))
            collectionObject.TextureSheet.Rows = iconRowsData.GetInt32();

        collectionObject.Image = $"storm_portrait_{collectionObject.Id.ToLowerInvariant()}.{StaticImageFileExtension}";

        // this is a reward element already so just its id to the property
        if (stormElement.Members.ContainsMember("License"))
            collectionObject.RewardLicenseIds.Add(collectionObject.Id);
    }
}
