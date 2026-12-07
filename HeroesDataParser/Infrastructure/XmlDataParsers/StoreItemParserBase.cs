namespace HeroesDataParser.Infrastructure.XmlDataParsers;

public abstract class StoreItemParserBase<T> : DataParser<T>
    where T : ElementObject, IElementObject, IStoreItem
{
    // https://en.wikipedia.org/wiki/Heroes_of_the_Storm
    // https://web.archive.org/web/20140525185554/http://www.heroesofthestorm.com/en-us/news/13290651/the-heroes-of-the-storm-technical-alpha-is-now-live
    private readonly DateOnly _technicalAlphaReleaseDate = new(2014, 3, 13);

    public StoreItemParserBase(ILogger logger, IOptions<RootOptions> options, IHeroesStormLoaderService heroesStormLoaderService, IGameStringTextService gameStringTextService)
        : base(logger, options, heroesStormLoaderService, gameStringTextService)
    {
    }

    public abstract override string DataObjectType { get; }

    protected override void SetProperties(T elementObject, StormXmlElement stormElement)
    {
        SetCommonProperties(elementObject, stormElement);
        SetAdditionalProperties(elementObject, stormElement);
        SetValidatedProperties(elementObject);
    }

    protected virtual void SetCommonProperties(T collectionObject, StormXmlElement stormElement)
    {
        SetNameProperty(collectionObject, stormElement);
        SetHyperlinkIdProperty(collectionObject, stormElement);
        SetFranchiseProperty(collectionObject, stormElement);
        SetRarityProperty(collectionObject, stormElement);
        SetEventNameProperty(collectionObject, stormElement);
        SetDescriptionProperty(collectionObject, stormElement);
        SetInfoTextProperty(collectionObject, stormElement);
        SetImageProperty(collectionObject, stormElement);
        SetRewardLicenseIdsProperty(collectionObject, stormElement);
        SetFreePlayProperty(collectionObject, stormElement);

        if (stormElement.TryGetMemberValue("SortName", out StormXmlValue sortNameValue))
            collectionObject.SortName = GameStringTextService.GetGameStringTextFromId(sortNameValue.GetString());

        if (stormElement.TryGetMember("ReleaseDate", out StormXmlArray? releasetDateData))
        {
            int year = 2014;
            int month = 1;
            int day = 1;

            // can be the child elements (<Year value="2014"/>) or the attributes (Year="2014")
            if (releasetDateData.TryGetMemberValue("Year", out StormXmlValue yearData) && yearData.TryGetInt32(out int yearValue))
                year = yearValue;

            if (releasetDateData.TryGetMemberValue("Month", out StormXmlValue monthData) && monthData.TryGetInt32(out int monthValue))
                month = monthValue;

            if (releasetDateData.TryGetMemberValue("Day", out StormXmlValue dayData) && dayData.TryGetInt32(out int dayValue))
                day = dayValue;

            collectionObject.ReleaseDate = new DateOnly(year, month, day);
        }

        if (stormElement.TryGetMemberValue("CollectionCategory", out StormXmlValue collectionCategoryValue))
            collectionObject.Category = collectionCategoryValue.GetString();

        if (stormElement.TryGetMemberValue("AdditionalSearchText", out StormXmlValue additionalSearchTextData))
        {
            if (collectionObject.SearchText is not null && !string.IsNullOrWhiteSpace(collectionObject.SearchText.RawText))
            {
                string currentSearchText = collectionObject.SearchText.RawText;

                if (currentSearchText[^1] != ' ')
                    currentSearchText += ' ';

                currentSearchText += GameStringTextService.GetStormGameString(additionalSearchTextData.GetString());

                collectionObject.SearchText = GameStringTextService.GetGameStringTextFromGameString(currentSearchText);
            }
            else
            {
                collectionObject.SearchText = GameStringTextService.GetGameStringTextFromId(additionalSearchTextData.GetString());
            }
        }
    }

    protected abstract void SetAdditionalProperties(T collectionObject, StormXmlElement stormElement);

    protected virtual void SetValidatedProperties(T collectionObject)
    {
        if (string.IsNullOrEmpty(collectionObject.HyperlinkId))
            collectionObject.HyperlinkId = collectionObject.Id;

        if (collectionObject.ReleaseDate < _technicalAlphaReleaseDate)
            collectionObject.ReleaseDate = _technicalAlphaReleaseDate;
    }

    private static void SetFranchiseProperty(IFranchise franchiseObject, StormXmlElement stormElement)
    {
        if (!stormElement.TryGetMemberValue("Universe", out StormXmlValue universeData))
            return;

        string universe = universeData.GetString();

        if (universe.Equals("retro", StringComparison.OrdinalIgnoreCase))
            franchiseObject.Franchise = Franchise.Classic;
        else if (universe.Equals("starcraft", StringComparison.OrdinalIgnoreCase))
            franchiseObject.Franchise = Franchise.Starcraft;
        else if (universe.Equals("warcraft", StringComparison.OrdinalIgnoreCase))
            franchiseObject.Franchise = Franchise.Warcraft;
        else if (universe.Equals("diablo", StringComparison.OrdinalIgnoreCase))
            franchiseObject.Franchise = Franchise.Diablo;
        else if (universe.Equals("overwatch", StringComparison.OrdinalIgnoreCase))
            franchiseObject.Franchise = Franchise.Overwatch;
        else if (universe.Equals("heroes", StringComparison.OrdinalIgnoreCase) || universe.Equals("nexus", StringComparison.OrdinalIgnoreCase))
            franchiseObject.Franchise = Franchise.Nexus;
        else
            franchiseObject.Franchise = Franchise.Unknown;
    }

    private static void SetFreePlayProperty(T elementObject, StormXmlElement stormElement)
    {
        if (elementObject is not IFreePlay freePlayObject)
            return;

        if (stormElement.TryGetMember("Flags", out StormXmlArray? flagsData) && flagsData.TryGetIndexValue("FreePlay", out StormXmlValue freePlayData) && freePlayData.TryGetInt32(out int freePlayValue))
            freePlayObject.IsFreePlay = freePlayValue == 1;
    }

    private void SetRewardLicenseIdsProperty(T elementObject, StormXmlElement stormElement)
    {
        if (elementObject is not IRewardLicenseIds rewardLicenseIdsObject)
            return;

        if (!stormElement.TryGetMember("RequiredRewardArray", out StormXmlArray? requiredRewardArrayData))
            return;

        foreach (StormXmlValue rewardValue in requiredRewardArrayData.GetItemValues())
        {
            string rewardId = rewardValue.GetString();
            if (!StormCatalog.ElementExists("Reward", rewardId))
                continue;

            rewardLicenseIdsObject.RewardLicenseIds.Add(rewardId);
        }
    }
}
