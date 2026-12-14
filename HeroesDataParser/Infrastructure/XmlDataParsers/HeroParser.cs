namespace HeroesDataParser.Infrastructure.XmlDataParsers;

public class HeroParser : LoadoutItemParserBase<Hero>
{
    private readonly IUnitParser _unitParser;
    private readonly ITalentParser _talentParser;

    private string? _roleGameStringText;

    public HeroParser(ILogger<HeroParser> logger, IOptions<RootOptions> options, IHeroesStormLoaderService heroesStormLoaderService, IUnitParser unitParser, ITalentParser talentParser, IGameStringTextService gameStringTextService)
        : base(logger, options, heroesStormLoaderService, gameStringTextService)
    {
        _unitParser = unitParser;
        _talentParser = talentParser;

        // set once here, not on every parse, since the heroes are parsed in parallel and this unit parser is shared by all of them.
        _unitParser.AllowHiddenAbilities = Options.Hidden.AllowHeroHiddenAbilities;
        _unitParser.AllowSpecialAbilities = Options.Hidden.AllowHeroSpecialAbilities;
    }

    public override string DataObjectType => "Hero";

    protected override void SetProperties(Hero elementObject, StormXmlElement stormElement)
    {
        if (stormElement.TryGetMemberValue("Unit", out StormXmlValue unitData))
            elementObject.UnitId = unitData.GetString();

        // first thing to do is to set the unit data
        SetUnitData(elementObject);

        // find additional (hero) units
        SetHeroUnits(elementObject, stormElement);

        base.SetProperties(elementObject, stormElement);

        SetSummonedUnitIds(elementObject);
    }

    protected override void SetAdditionalProperties(Hero collectionObject, StormXmlElement stormElement)
    {
        if (stormElement.TryGetMemberValue("Difficulty", out StormXmlValue difficultyData))
            collectionObject.Difficulty = GameStringTextService.GetGameStringTextFromId(GameStringConstants.DifficultyGameString.Replace(GameStringConstants.IdPlaceHolder, difficultyData.GetString()));

        if (stormElement.TryGetMemberValue("Title", out StormXmlValue titleData))
            collectionObject.Title = GameStringTextService.GetGameStringTextFromId(titleData.GetString());

        if (stormElement.TryGetMemberValue("Melee", out StormXmlValue meleeData) && meleeData.TryGetInt32(out int meleeValue) && meleeValue == 1)
            collectionObject.IsMelee = true;

        SetAlternateSearchText(collectionObject, stormElement);

        if (stormElement.TryGetMemberValue("Role", out StormXmlValue roleData))
        {
            GameStringText? roleTooltipDescription = GameStringTextService.GetGameStringTextFromId(GameStringConstants.HeroRoleGameString.Replace(GameStringConstants.IdPlaceHolder, roleData.GetString()));
            if (roleTooltipDescription is not null)
                collectionObject.Roles.Add(roleTooltipDescription);
        }

        foreach ((_, StormXmlMember roleItem) in stormElement.GetArrayItems("RolesMultiClass"))
        {
            GameStringText? roleTooltipDescription = GameStringTextService.GetGameStringTextFromId(GameStringConstants.HeroRoleGameString.Replace(GameStringConstants.IdPlaceHolder, roleItem.Value.GetString()));
            if (roleTooltipDescription is not null)
                collectionObject.Roles.Add(roleTooltipDescription);
        }

        if (stormElement.TryGetMemberValue("ExpandedRole", out StormXmlValue expandedRoleData))
            collectionObject.ExpandedRole = GameStringTextService.GetGameStringTextFromId((_roleGameStringText ??= GetRoleText()).Replace(GameStringConstants.IdPlaceHolder, expandedRoleData.GetString()));

        if (stormElement.TryGetMember("Ratings", out StormXmlArray? ratingsData))
        {
            if (ratingsData.TryGetMemberValue("Damage", out StormXmlValue damageData))
                collectionObject.Ratings.Damage = damageData.GetDouble();
            if (ratingsData.TryGetMemberValue("Utility", out StormXmlValue utilityData))
                collectionObject.Ratings.Utility = utilityData.GetDouble();
            if (ratingsData.TryGetMemberValue("Survivability", out StormXmlValue survivabilityData))
                collectionObject.Ratings.Survivability = survivabilityData.GetDouble();
            if (ratingsData.TryGetMemberValue("Complexity", out StormXmlValue complexityData))
                collectionObject.Ratings.Complexity = complexityData.GetDouble();
        }

        if (stormElement.TryGetMemberValue("SelectScreenButtonImage", out StormXmlValue selectScreenButtonImageData))
        {
            ImageFileNamePath? imageFilePath = GetImageFilePath(selectScreenButtonImageData);
            if (imageFilePath is not null)
            {
                collectionObject.HeroPortraits.HeroSelectPortrait = imageFilePath.Image;
                collectionObject.HeroPortraits.HeroSelectPortraitPath = imageFilePath.FilePath;
            }
        }

        if (stormElement.TryGetMemberValue("ScoreScreenImage", out StormXmlValue scoreScreenImageData))
        {
            ImageFileNamePath? imageFilePath = GetImageFilePath(scoreScreenImageData);
            if (imageFilePath is not null)
            {
                collectionObject.HeroPortraits.LeaderboardPortrait = imageFilePath.Image;
                collectionObject.HeroPortraits.LeaderboardPortraitPath = imageFilePath.FilePath;
            }
        }

        if (stormElement.TryGetMemberValue("LoadingScreenImage", out StormXmlValue loadingScreenImageData))
        {
            ImageFileNamePath? imageFilePath = GetImageFilePath(loadingScreenImageData);
            if (imageFilePath is not null)
            {
                collectionObject.HeroPortraits.LoadingScreenPortrait = imageFilePath.Image;
                collectionObject.HeroPortraits.LoadingScreenPortraitPath = imageFilePath.FilePath;
            }
        }

        if (stormElement.TryGetMemberValue("PartyPanelButtonImage", out StormXmlValue partyPanelImageData))
        {
            ImageFileNamePath? imageFilePath = GetImageFilePath(partyPanelImageData);
            if (imageFilePath is not null)
            {
                collectionObject.HeroPortraits.PartyPanelPortrait = imageFilePath.Image;
                collectionObject.HeroPortraits.PartyPanelPortraitPath = imageFilePath.FilePath;
            }
        }

        if (stormElement.TryGetMemberValue("Portrait", out StormXmlValue portraitData))
        {
            ImageFileNamePath? imageFilePath = GetImageFilePath(portraitData);
            if (imageFilePath is not null)
            {
                collectionObject.HeroPortraits.TargetPortrait = imageFilePath.Image;
                collectionObject.HeroPortraits.TargetPortraitPath = imageFilePath.FilePath;
            }
        }

        if (stormElement.TryGetMemberValue("DraftScreenPortrait", out StormXmlValue draftScreenPortraitData))
        {
            ImageFileNamePath? imageFilePath = GetImageFilePath(draftScreenPortraitData);
            if (imageFilePath is not null)
            {
                collectionObject.HeroPortraits.DraftScreen = imageFilePath.Image;
                collectionObject.HeroPortraits.DraftScreenPath = imageFilePath.FilePath;
            }
        }

        if (stormElement.TryGetMemberValue("PartyFrameImage", out StormXmlValue partyFrameData))
        {
            ImageFileNamePath? imageFilePath = GetImageFilePath(partyFrameData);
            if (imageFilePath is not null)
            {
                collectionObject.HeroPortraits.PartyFrames.Add(imageFilePath.Image);
                collectionObject.HeroPortraits.PartyFramePaths.Add(imageFilePath.FilePath);
            }
        }

        foreach ((_, StormXmlMember partyFrameItem) in stormElement.GetArrayItems("hdp-PartyFrameImageArray"))
        {
            ImageFileNamePath? imageFilePath = GetImageFilePath(partyFrameItem.Value);
            if (imageFilePath is not null)
            {
                collectionObject.HeroPortraits.PartyFrames.Add(imageFilePath.Image);
                collectionObject.HeroPortraits.PartyFramePaths.Add(imageFilePath.FilePath);
            }
        }

        foreach ((_, StormXmlMember skinItem) in stormElement.GetArrayItems("SkinArray"))
        {
            string value = skinItem.Value.GetString();

            if (StormCatalog.ElementExists("Skin", value))
                collectionObject.SkinIds.Add(value);
        }

        foreach ((_, StormXmlMember variationItem) in stormElement.GetArrayItems("VariationArray"))
        {
            string value = variationItem.Value.GetString();

            if (StormCatalog.ElementExists("Skin", value))
                collectionObject.VariationSkinIds.Add(value);
        }

        foreach ((_, StormXmlMember voiceLineItem) in stormElement.GetArrayItems("VoiceLineArray"))
        {
            string value = voiceLineItem.Value.GetString();

            if (StormCatalog.ElementExists("VoiceLine", value))
                collectionObject.VoiceLineIds.Add(value);
        }

        foreach ((_, StormXmlMember allowedMountCategoryItem) in stormElement.GetArrayItems("AllowedMountCategoryArray"))
        {
            collectionObject.MountCategoryIds.Add(allowedMountCategoryItem.Value.GetString());
        }

        if (stormElement.TryGetMemberValue("DefaultMount", out StormXmlValue defaultMountData))
            collectionObject.DefaultMountId = defaultMountData.GetString();

        if (stormElement.TryGetMemberValue("Gender", out StormXmlValue genderData))
        {
            string genderValue = genderData.GetString();

            if (Enum.TryParse(genderValue, out Gender genderResult))
                collectionObject.Gender = genderResult;
            else
                Logger.LogWarning("Unknown gender {Gender}", genderValue);
        }

        // must be at end
        SetTalentData(collectionObject, stormElement);
        SetSubAbilities(collectionObject);
        SetTalentUpgradeLinkIds(collectionObject);
    }

    protected override void SetValidatedProperties(Hero collectionObject)
    {
        base.SetValidatedProperties(collectionObject);

        collectionObject.Difficulty ??= GameStringTextService.GetGameStringTextFromId(GameStringConstants.DifficultyGameString.Replace(GameStringConstants.IdPlaceHolder, "Easy"));
    }

    private static void SetTalentUpgradeLinkIds(Hero collectionObject)
    {
        foreach (Talent talent in collectionObject.Talents.Values.SelectMany(x => x))
        {
            List<AbilityLinkId> abilityLinkIds = collectionObject.GetTooltipAbilityLinkIdsByTalentElementId(talent.TalentElementId);

            // also search the hero units
            foreach (Unit heroUnit in collectionObject.HeroUnits.Values)
            {
                abilityLinkIds.AddRange(heroUnit.GetTooltipAbilityLinkIdsByTalentElementId(talent.TalentElementId));
            }

            // for each ability link id, add it to the talent
            foreach (AbilityLinkId abilityLinkId in abilityLinkIds)
            {
                talent.TooltipAbilityLinkIds.Add(abilityLinkId);
            }
        }
    }

    private static void AddAbilityByTooltipTalentElementIds(Hero collectionObject, Ability ability)
    {
        foreach (string talentElementId in ability.TooltipAppendersTalentElementIds)
        {
            collectionObject.AddAbilityByTooltipTalentElementId(talentElementId, ability);
        }
    }

    private static void SetSummonedUnitIds(Hero collectionObject)
    {
        collectionObject.SummonedUnitIds = new SortedSet<string>(
            collectionObject.SummonedUnitIds
                .Concat(collectionObject.Talents
                    .SelectMany(x => x.Value
                        .SelectMany(y => y.SummonedUnitIds))),
            StringComparer.Ordinal);
    }

    private void SetAlternateSearchText(Hero collectionObject, StormXmlElement stormElement)
    {
        if (!stormElement.TryGetMemberValue("AlternateNameSearchText", out StormXmlValue alternateNameSearchTextData))
            return;

        GameStringText? alternateNameSearchText = GameStringTextService.GetGameStringTextFromId(alternateNameSearchTextData.GetString());
        if (alternateNameSearchText is null)
            return;

        if (collectionObject.SearchText is not null && !string.IsNullOrWhiteSpace(collectionObject.SearchText.RawText))
        {
            collectionObject.SearchText = GameStringTextService.GetGameStringTextFromGameString($"{alternateNameSearchText.RawText} {collectionObject.SearchText.RawText}");
        }
        else
        {
            collectionObject.SearchText = alternateNameSearchText;
        }
    }

    private void SetUnitData(Hero collectionObject)
    {
        if (string.IsNullOrEmpty(collectionObject.UnitId))
        {
            Logger.LogWarning("There is no unit id for hero {Id}", collectionObject.Id);
            return;
        }

        // when calling the unitparser, we need to use the unitId for the object's id
        string heroId = collectionObject.Id;
        collectionObject.Id = collectionObject.UnitId;

        _unitParser.Parse(collectionObject);

        // then set it back to the heroId
        collectionObject.Id = heroId;

        // copy over the unit portraits
        collectionObject.HeroPortraits.MiniMapIcon = collectionObject.UnitPortraits.MiniMapIcon ?? string.Empty;
        collectionObject.HeroPortraits.MiniMapIconPath = collectionObject.UnitPortraits.MiniMapIconPath;
        collectionObject.HeroPortraits.TargetInfoPanel = collectionObject.UnitPortraits.TargetInfoPanel ?? string.Empty;
        collectionObject.HeroPortraits.TargetInfoPanelPath = collectionObject.UnitPortraits.TargetInfoPanelPath;
    }

    private void SetHeroUnits(Hero collectionObject, StormXmlElement stormElement)
    {
        foreach ((_, StormXmlMember alternateUnitItem) in stormElement.GetArrayItems("AlternateUnitArray"))
        {
            string value = alternateUnitItem.Value.GetString();
            Unit? unit = _unitParser.Parse(value);

            if (unit is not null)
                collectionObject.HeroUnits.Add(unit.Id, unit);
        }
    }

    private void SetTalentData(Hero collectionObject, StormXmlElement stormElement)
    {
        foreach ((_, StormXmlMember talentTreeArrayData) in stormElement.GetArrayItems("TalentTreeArray"))
        {
            Talent? talent = _talentParser.GetTalent(collectionObject, talentTreeArrayData);

            if (talent is not null)
            {
                AddTalent(collectionObject, talent);
            }
        }
    }

    private void AddTalent(Hero collectionObject, Talent talent)
    {
        collectionObject.AddTalent(talent);

        List<Ability> behaviorAbilities = _talentParser.GetBehaviorAbilitiesFromTalent(talent);

        foreach (Ability behaviorAbility in behaviorAbilities)
        {
            if (behaviorAbility.ParentTalentElementIds.Count > 0 && behaviorAbility.ParentTalentElementIds.Any(x => x.Equals(talent.LinkId.ElementId, StringComparison.Ordinal)))
                collectionObject.AssignLayoutSubAbilityToLink(behaviorAbility, talent.LinkId);
            else if (behaviorAbility.ParentTalentLinkIds.Count > 0 && behaviorAbility.ParentTalentLinkIds.Any(x => x.Equals(talent.LinkId)))
                collectionObject.AssignLayoutSubAbilityToLink(behaviorAbility, talent.LinkId);
            else
                collectionObject.AddAsUnknownSubAbility(behaviorAbility);

            AddAbilityByTooltipTalentElementIds(collectionObject, behaviorAbility);
        }
    }

    private void SetSubAbilities(Hero collectionObject)
    {
        IEnumerable<Ability> unknownSubAbilities = collectionObject.UnknownSubAbilities.SelectMany(x => x.Value);

        foreach (Ability unknownSubAbility in unknownSubAbilities)
        {
            bool result = false;
            result |= collectionObject.AddAsSubAbilityToTalent(unknownSubAbility);
            result |= collectionObject.AddAsSubAbilityToSubAbility(unknownSubAbility);

            if (!result)
            {
                if (Logger.IsEnabled(LogLevel.Warning))
                    Logger.LogWarning("Could not add unknown sub ability {AbilityId} for hero {HeroId}", unknownSubAbility.LinkId.ToString(), collectionObject.Id);

                unknownSubAbility.Tier = AbilityTier.Unknown;
                collectionObject.AddAbility(unknownSubAbility);
            }
        }
    }

    private string GetRoleText()
    {
        if (StormCatalog.TryGetDefaultElement("CHeroRole", out StormXmlElement? stormElement) && stormElement.TryGetMemberValue("Name", out StormXmlValue nameData))
        {
            return nameData.GetString();
        }

        Logger.LogWarning("Could not get role game string text from CHeroRole");
        return string.Empty;
    }
}
