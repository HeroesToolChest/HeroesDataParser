namespace HeroesDataParser.Infrastructure.XmlDataParsers;

public class MatchAwardParser : DataParser<MatchAward>
{
    public MatchAwardParser(ILogger<MatchAwardParser> logger, IOptions<RootOptions> options, IHeroesStormLoaderService heroesStormLoaderService, IGameStringTextService gameStringTextService)
        : base(logger, options, heroesStormLoaderService, gameStringTextService)
    {
    }

    public override string DataObjectType => "ScoreValue";

    protected override string[] AllowedElementTypes => ["CScoreValueCustom"];

    protected override void SetProperties(MatchAward elementObject, StormXmlElement stormElement)
    {
        // set gamelink to the original id before modifying it, the new id should be the id found in the replays
        elementObject.GameLink = elementObject.Id;

        if (stormElement.TryGetMemberValue("hdp-Id", out StormXmlValue hdpIdValue))
            elementObject.Id = hdpIdValue.GetString();
        else
            elementObject.Id = GetId(elementObject.Id);

        if (stormElement.TryGetMemberValue("UniqueTag", out StormXmlValue uniqueTagValue))
            elementObject.Tag = uniqueTagValue.GetString();

        if (stormElement.TryGetMemberValue("Name", out StormXmlValue nameValue))
            elementObject.ScoreScreenName = GameStringTextService.GetGameStringTextFromId(nameValue.GetString());

        if (stormElement.TryGetMemberValue("Tooltip", out StormXmlValue tooltipValue))
            elementObject.ScoreScreenDescription = GameStringTextService.GetGameStringTextFromId(tooltipValue.GetString());

        SetIcons(stormElement, elementObject);
        SetEndOfMatchProperties(elementObject);
    }

    private static string GetId(ReadOnlySpan<char> gamelink)
    {
        if (gamelink.StartsWith("EndOfMatchAward", StringComparison.OrdinalIgnoreCase))
            gamelink = gamelink["EndOfMatchAward".Length..];
        if (gamelink.EndsWith("Boolean", StringComparison.OrdinalIgnoreCase))
            gamelink = gamelink[..gamelink.IndexOf("Boolean", StringComparison.OrdinalIgnoreCase)];

        if (gamelink[0] == '0')
            return $"Zero{gamelink[1..]}";

        return gamelink.ToString();
    }

    private static string GetMVPScreenImageName(ReadOnlySpan<char> name) => $"storm_ui_mvp_{name}_%color%.png";

    private void SetIcons(StormXmlElement stormElement, MatchAward matchAward)
    {
        if (!stormElement.TryGetMemberValue("Icon", out StormXmlValue iconData))
            return;

        string iconPath = iconData.GetString();
        ImageFileNamePath? imageFileBluePath = GetStaticImageFilePath(iconPath.Replace("%team%", "blue"));
        ImageFileNamePath? imageFileRedPath = GetStaticImageFilePath(iconPath.Replace("%team%", "red"));

        matchAward.ScoreScreenImageBluePath = imageFileBluePath?.FilePath;
        matchAward.ScoreScreenImageRedPath = imageFileRedPath?.FilePath;
        matchAward.ScoreScreenImage = GetStaticImageOutputFileName(iconPath);

        // <hdp-MvpIcon><Value value="..." /><Name value="..." /></hdp-MvpIcon>
        if (stormElement.TryGetMember("hdp-MvpIcon", out StormXmlArray? hdpMvpIconData))
        {
            string mvpImagePath = hdpMvpIconData.TryGetMemberValue("Value", out StormXmlValue mvpImageValue) ? mvpImageValue.GetString() : hdpMvpIconData.Value.GetString();
            ImageFileNamePath? imageFilePath = GetStaticImageFilePath(mvpImagePath);

            if (imageFilePath is not null && hdpMvpIconData.TryGetMemberValue("Name", out StormXmlValue mvpNameValue))
            {
                matchAward.MVPScreenImage = GetMVPScreenImageName(mvpNameValue.GetString());
                matchAward.MVPScreenImagePath = imageFilePath.FilePath;
            }
        }
        else
        {
            SetMVPIcon(matchAward);
        }
    }

    private void SetMVPIcon(MatchAward matchAward)
    {
        int index = 0;
        ReadOnlySpan<char> scoreScreenImageSpan = matchAward.ScoreScreenImage;

        foreach (Range imageNameSegment in scoreScreenImageSpan.Split('_'))
        {
            if (index < 4)
            {
                index++;
                continue;
            }

            ReadOnlySpan<char> nameSegment = scoreScreenImageSpan[imageNameSegment];

            string imagePath = $"Assets\\Textures\\storm_ui_mvp_icons_rewards_{nameSegment}.dds";

            ImageFileNamePath? imageFilePath = GetStaticImageFilePath(imagePath);
            if (imageFilePath is null)
                return;

            matchAward.MVPScreenImage = GetMVPScreenImageName(nameSegment); // custom set for json output
            matchAward.MVPScreenImagePath = imageFilePath.FilePath;

            return;
        }
    }

    private void SetEndOfMatchProperties(MatchAward elementObject)
    {
        if (string.IsNullOrEmpty(elementObject.GameLink))
            return;

        ProcessEndOfMatchAward(elementObject, "EndOfMatchGeneralAward");
        ProcessEndOfMatchAward(elementObject, "EndOfMatchMapSpecificAward");
    }

    private void ProcessEndOfMatchAward(MatchAward elementObject, string elementUserId)
    {
        if (!StormCatalog.TryGetElement("User", elementUserId, out StormXmlElement? userStormElement))
            return;

        // <Instances Id="..."><GameLink GameLink="..."></GameLink></Instances>
        foreach ((_, StormXmlMember currentInstanceData) in userStormElement.GetArrayItems("Instances"))
        {
            if (!currentInstanceData.TryGetMember("GameLink", out StormXmlArray? gamelinkData) || !gamelinkData.TryGetMemberOfAny("GameLink", out StormXmlArray? innerGamelinkData))
                continue;

            string gamelink = innerGamelinkData.Value.GetString();

            // check for the correct gamelink
            if (string.IsNullOrEmpty(gamelink) || !elementObject.GameLink!.Equals(gamelink, StringComparison.Ordinal))
                continue;

            SetTextFieldProperties(elementObject, currentInstanceData);
        }
    }

    // <Text Text="..."><Field Id="..." /></Text>, Text is an array in a CUser element
    private void SetTextFieldProperties(MatchAward elementObject, StormXmlMember currentInstanceData)
    {
        foreach ((_, StormXmlMember currentTextData) in currentInstanceData.GetArrayItems("Text"))
        {
            if (currentTextData.TryGetMember("Field", out StormXmlArray? fieldData))
            {
                if (fieldData.TryGetMemberValue("Id", out StormXmlValue idData))
                {
                    string idValue = idData.GetString();
                    if (idValue.Equals("Award Name", StringComparison.Ordinal))
                    {
                        if (currentTextData.TryGetMemberValue("Text", out StormXmlValue innerTextData))
                        {
                            elementObject.EndOfMatchName = GameStringTextService.GetGameStringTextFromId(innerTextData.GetString());
                        }
                    }
                    else if (idValue.Equals("Description", StringComparison.Ordinal))
                    {
                        if (currentTextData.TryGetMemberValue("Text", out StormXmlValue innerTextData))
                        {
                            elementObject.EndOfMatchDescription = GameStringTextService.GetGameStringTextFromId(innerTextData.GetString());
                        }
                    }
                    else if (idValue.Equals("Tooltip Text", StringComparison.Ordinal))
                    {
                        if (currentTextData.TryGetMemberValue("Text", out StormXmlValue innerTextData))
                        {
                            elementObject.EndOfMatchTooltipText = GameStringTextService.GetGameStringTextFromId(innerTextData.GetString());
                        }
                    }
                }
            }
        }
    }
}
