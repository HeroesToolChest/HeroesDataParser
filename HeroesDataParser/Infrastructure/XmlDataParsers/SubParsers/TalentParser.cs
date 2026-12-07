namespace HeroesDataParser.Infrastructure.XmlDataParsers.SubParsers;

public class TalentParser : AbilityTalentParserBase, ITalentParser
{
    private readonly IAbilityParser _abilityParser;

    public TalentParser(ILogger<TalentParser> logger, IOptions<RootOptions> options, IAbilityParser abilityParser, IHeroesStormLoaderService heroesStormLoaderService, IGameStringTextService gameStringTextService)
        : base(logger, options, heroesStormLoaderService, gameStringTextService)
    {
        _abilityParser = abilityParser;
    }

    // <TalentTreeArray Talent="SamuroWayOfIllusion" Tier="1" Column="1" />
    public Talent? GetTalent(Hero hero, StormXmlMember talentTreeMember)
    {
        string? talentValue = null;
        string? tierValue = null;
        string? columnValue = null;

        if (talentTreeMember.TryGetMemberValue("Talent", out StormXmlValue talentData))
            talentValue = talentData.GetString();
        if (string.IsNullOrEmpty(talentValue))
            return null;

        if (talentTreeMember.TryGetMemberValue("Tier", out StormXmlValue tierData))
            tierValue = tierData.GetString();
        if (string.IsNullOrEmpty(tierValue))
            return null;

        if (talentTreeMember.TryGetMemberValue("Column", out StormXmlValue columnData))
            columnValue = columnData.GetString();
        if (string.IsNullOrEmpty(columnValue))
            return null;

        Talent talent = new()
        {
            TalentElementId = talentValue,
            Column = int.Parse(columnValue),
            HasHotkey = true,
        };

        SetTalentTier(talent, tierValue);
        SetTalentData(hero, talent);

        foreach ((_, StormXmlMember prerequisiteTalentArrayData) in talentTreeMember.GetArrayItems("PrerequisiteTalentArray"))
        {
            string value = prerequisiteTalentArrayData.Value.GetString();
            if (!string.IsNullOrEmpty(value) && StormCatalog.ElementExists("Talent", value))
                talent.PrerequisiteTalentIds.Add(value);
        }

        if (talent.IsValid is false)
            return null;

        return talent;
    }

    public List<Ability> GetBehaviorAbilitiesFromTalent(Talent talent)
    {
        List<Ability> behaviorAbilities = [];

        if (!StormCatalog.TryGetElement("Talent", talent.TalentElementId, out StormXmlElement? talentElement))
            return behaviorAbilities;

        // find any behavior abilities (activable abilities granted from talents)
        AddBehaviorAbilities(talent, talentElement, behaviorAbilities);

        return behaviorAbilities;
    }

    private static void SetTalentTier(Talent talent, string tier)
    {
        if (tier == "1")
            talent.Tier = TalentTier.Level1;
        else if (tier == "2")
            talent.Tier = TalentTier.Level4;
        else if (tier == "3")
            talent.Tier = TalentTier.Level7;
        else if (tier == "4")
            talent.Tier = TalentTier.Level10;
        else if (tier == "5")
            talent.Tier = TalentTier.Level13;
        else if (tier == "6")
            talent.Tier = TalentTier.Level16;
        else if (tier == "7")
            talent.Tier = TalentTier.Level20;
        else
            talent.Tier = TalentTier.Unknown;
    }

    private static void SetAbilityUpgradeFlag(Talent talent, StormXmlArray abilityModificationData)
    {
        foreach ((_, StormXmlMember abilityModificationArray) in abilityModificationData.GetItems())
        {
            if (abilityModificationArray.ContainsMember("Modifications"))
            {
                talent.UpgradesAbilityType = true;
                break;
            }
        }
    }

    private void SetTalentData(Hero hero, Talent talent)
    {
        if (!StormCatalog.TryGetElement("Talent", talent.TalentElementId, out StormXmlElement? talentElement))
            return;

        StormXmlMember talentDataValues = talentElement.Members;

        bool isTraitElement = false;

        if (talentDataValues.TryGetMemberValue("Trait", out StormXmlValue traitData) && traitData.GetString() == "1")
        {
            isTraitElement = true;
            talent.UpgradesAbilityType = true;
        }

        if (talentDataValues.TryGetMember("QuestData", out StormXmlArray? questData) &&
            questData.TryGetMemberValue("StackBehavior", out StormXmlValue stackBehaviorData) &&
            !string.IsNullOrEmpty(stackBehaviorData.GetString()))
        {
            talent.IsQuest = true;
        }

        // set the IsActive, we do not know if it's an active abilityType yet
        if (talentDataValues.TryGetMemberValue("Active", out StormXmlValue activeData) && activeData.GetString() == "1")
            talent.IsActive = true;

        if (talentDataValues.TryGetMemberValue("Abil", out StormXmlValue abilityData))
            SetAbilElementData(hero, talent, abilityData);
        else
            talent.HasHotkey = false;

        // if NOT IsActive and UpgradesAbilityId then check for AbilityModificationArray
        if (!talent.IsActive && !talent.UpgradesAbilityType && talentDataValues.TryGetMember("AbilityModificationArray", out StormXmlArray? abilityModificationData))
            SetAbilityUpgradeFlag(talent, abilityModificationData);

        // only set if IsActive is false
        if (!talent.IsActive && talentDataValues.TryGetMember("RankArray", out StormXmlArray? rankArrayData))
            SetHeroicAbilityTypeFromRankArray(talent, rankArrayData);

        // the trait check should come after the ability data is set
        // hidden means that it was an ability that is in the AbilArray but not in the command array
        if (((talent.IsActive is true && (talent.AbilityType == AbilityType.Unknown)) ||
            (talent.IsActive is false && (talent.AbilityType == AbilityType.Unknown || talent.AbilityType == AbilityType.Hidden))) && isTraitElement)
        {
            talent.AbilityType = AbilityType.Trait;
            talent.UpgradesAbilityType = true;
        }

        // button data should come after ability data
        if (talentDataValues.TryGetMemberValue("Face", out StormXmlValue faceData))
        {
            talent.ButtonElementId = faceData.GetString();

            SetButtonData(talent);
        }

        // if not set, set to the passive abilityId
        if (string.IsNullOrEmpty(talent.AbilityElementId))
            talent.AbilityElementId = PassiveAbilityElementId;

        // if not set, set to the button element id to none
        if (string.IsNullOrEmpty(talent.ButtonElementId))
            talent.ButtonElementId = NoButtonElementId;

        // if it's NOT an IsActive and if the abilityType is still Unknown or Hidden, then set it to a Passive abilityType
        if (talent is { IsActive: false, AbilityType: AbilityType.Unknown or AbilityType.Hidden })
        {
            talent.AbilityType = AbilityType.Passive;
            talent.UpgradesAbilityType = false;
            talent.HasHotkey = false;
        }

        // if it's an IsActive and if the abilityType is still Unknown or Hidden, then set it to an Active abilityType
        if (talent is { IsActive: true, AbilityType: AbilityType.Unknown or AbilityType.Hidden })
            talent.AbilityType = AbilityType.Active;

        if (talent.IsQuest)
            talent.UpgradesAbilityType = false;

        if (talent.AbilityType == AbilityType.Active)
            talent.HasHotkey = false;
    }

    private void SetAbilElementData(Hero hero, Talent talent, StormXmlValue abilityData)
    {
        talent.AbilityElementId = abilityData.GetString();

        if (!StormCatalog.ElementExists("Abil", talent.AbilityElementId))
            return;

        // find the (first) matching ability we have for the hero
        if (hero.GetAbilityTypeByNameId(talent.AbilityElementId, out AbilityType abilityType))
        {
            talent.AbilityType = abilityType;
        }
        else
        {
            // search through all hero units
            foreach (Unit heroUnit in hero.HeroUnits.Values)
            {
                if (heroUnit.GetAbilityTypeByNameId(talent.AbilityElementId, out abilityType))
                {
                    talent.AbilityType = abilityType;
                }
            }
        }

        if (talent.AbilityType == AbilityType.Unknown)
            talent.HasHotkey = false;

        if (talent.IsActive)
            SetAbilityData(talent.AbilityElementId, talent);
        else
            talent.UpgradesAbilityType = true;
    }

    private void SetAbilityData(string abilityId, AbilityTalentBase abilityTalent)
    {
        if (!StormCatalog.TryGetElement("Abil", abilityId, out StormXmlElement? abilityElement))
            return;

        SetAbilityData(abilityElement, abilityTalent, abilCmdIndex: null);

        // for talents, don't set the charges
        abilityTalent.Charges = null;
    }

    private void AddBehaviorAbilities(Talent talent, StormXmlElement talentElement, List<Ability> behaviorAbilities)
    {
        // <RankArray><BehaviorArray value="..." /></RankArray>, the first rank
        if (talentElement.TryGetMember("RankArray", out StormXmlArray? rankArrayData) &&
            rankArrayData.TryGetByIndex(0, out StormXmlMember? rankArray0Data))
        {
            foreach ((_, StormXmlMember behaviorItem) in rankArray0Data.GetArrayItems("BehaviorArray"))
            {
                string behaviorArrayValue = behaviorItem.Value.GetString();

                if (!StormCatalog.TryGetElement("Behavior", behaviorArrayValue, out StormXmlElement? behaviorElement) || !behaviorElement.IsElement("CBehaviorAbility"))
                    continue;

                if (behaviorElement.TryGetMember("Buttons", out StormXmlArray? buttonsData))
                    AddBehaviorAbilitiesFromButtons(talent, buttonsData, behaviorAbilities);
            }
        }
    }

    private void AddBehaviorAbilitiesFromButtons(Talent talent, StormXmlArray buttonsData, List<Ability> behaviorAbilities)
    {
        foreach ((_, StormXmlMember buttonItem) in buttonsData.GetItems())
        {
            Ability? ability = _abilityParser.GetBehaviorAbility(buttonItem);

            if (ability is null)
                continue;

            ability.AbilityType = talent.AbilityType;

            if (ability.ParentAbilityElementIds.Count < 1 && ability.ParentAbilityLinkIds.Count < 1 && ability.ParentTalentElementIds.Count < 1 && ability.ParentTalentLinkIds.Count < 1)
                ability.ParentTalentLinkIds.Add(new TalentLinkId(talent.TalentElementId, talent.ButtonElementId, talent.AbilityType, talent.Tier));

            behaviorAbilities.Add(ability);
        }
    }

    private void SetHeroicAbilityTypeFromRankArray(Talent talent, StormXmlArray rankArrayData)
    {
        foreach ((_, StormXmlMember rankArray) in rankArrayData.GetItems())
        {
            foreach ((_, StormXmlMember behaviorItem) in rankArray.GetArrayItems("BehaviorArray"))
            {
                string value = behaviorItem.Value.GetString();

                if ((value == "Ultimate1Unlocked" || value == "Ultimate2Unlocked" || value == "Ultimate3Unlocked") && StormCatalog.ElementExists("Behavior", value))
                {
                    talent.AbilityType = AbilityType.Heroic;
                    break;
                }
            }
        }
    }
}
