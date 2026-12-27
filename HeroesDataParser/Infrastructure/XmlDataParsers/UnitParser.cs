using Serilog.Context;

namespace HeroesDataParser.Infrastructure.XmlDataParsers;

public class UnitParser : DataParser<Unit>, IUnitParser
{
    private const string ActorDataObjectType = "Actor";

    private readonly IAbilityParser _abilityParser;

    public UnitParser(ILogger<UnitParser> logger, IOptions<RootOptions> options, IHeroesStormLoaderService heroesStormLoaderService, IAbilityParser abilityParser, IGameStringTextService gameStringTextService)
        : base(logger, options, heroesStormLoaderService, gameStringTextService)
    {
        _abilityParser = abilityParser;
    }

    public override string DataObjectType => "Unit";

    public bool AllowHiddenAbilities { get; set; } = true;

    public bool AllowSpecialAbilities { get; set; } = true;

    public void Parse(Unit unit)
    {
        if (string.IsNullOrEmpty(unit.Id))
        {
            Logger.LogTrace("Id is null or empty");
            return;
        }

        Logger.LogTrace("Parsing unit for existing id {Id}", unit.Id);

        if (!StormCatalog.TryGetElement(DataObjectType, unit.Id, out StormXmlElement? stormElement))
        {
            Logger.LogWarning("Could not find data for id {Id}", unit.Id);
            return;
        }

        using (LogContext.PushProperty("XmlPaths", stormElement.StormFiles.Select(x => x.RelativePath)))
        {
            SetProperties(unit, stormElement);

            Logger.LogTrace("Parsing unit for existing id {Id} complete", unit.Id);
        }
    }

    protected override void SetProperties(Unit elementObject, StormXmlElement stormElement)
    {
        SetActorData(elementObject, out List<Ability> unitButtonAbilities);
        SetUnitData(elementObject, stormElement);
        SetArmorData(elementObject, stormElement);
        SetWeaponData(elementObject, stormElement);
        SetBehaviors(elementObject, stormElement, out List<StormXmlElement> behaviorAbilityStormElements);

        SetAbilityData(elementObject, stormElement, unitButtonAbilities, behaviorAbilityStormElements);

        SetSummonedUnitIds(elementObject);
    }

    private static void ProcessAbility(Unit elementObject, Ability ability, List<Ability> abilitiesWithParentIds, HashSet<LinkId> addedLinkIds)
    {
        // the same ability can be in the data more than once, e.g. Chen's CardLayouts has the HearthstoneBrew button at index 1 and again as an added button
        if (!addedLinkIds.Add(ability.LinkId))
            return;

        if (ability.ParentAbilityElementIds.Count > 0 || ability.ParentAbilityLinkIds.Count > 0)
            abilitiesWithParentIds.Add(ability);
        else if (ability.ParentTalentElementIds.Count > 0 || ability.ParentTalentLinkIds.Count > 0)
            elementObject.AddAsLayoutUnknownSubAbility(ability);
        else
            elementObject.AddLayoutAbility(ability);

        AddAbilityByTooltipTalentElementIds(elementObject, ability);
    }

    private static void AddAbilityByTooltipTalentElementIds(Unit elementObject, Ability ability)
    {
        foreach (string talentElementId in ability.TooltipAppendersTalentElementIds)
        {
            elementObject.AddAbilityByTooltipTalentElementId(talentElementId, ability);
        }
    }

    private static void SetSummonedUnitIds(Unit elementObject)
    {
        elementObject.SummonedUnitIds = new SortedSet<string>(
            elementObject.Abilities
                .SelectMany(x => x.Value)
                    .SelectMany(x => x.SummonedUnitIds)
                .Concat(elementObject.SubAbilities
                    .SelectMany(x => x.Value)
                        .SelectMany(y => y.Value)
                            .SelectMany(x => x.SummonedUnitIds)),
            StringComparer.Ordinal);
    }

    // Image is an array in GroupIcon, an image for each team or view (e.g. Heaven then Hell, or a clone's own icon then the hero's portrait),
    // and a map mod with no index adds its image after the inherited ones (e.g. the base Ravenscourt tower image, then Volskaya's),
    // so the last image that is set is used
    private static bool TryGetGroupIconImage(StormXmlArray groupImageData, out StormXmlValue groupImageValue)
    {
        // a single value (from a StormData without the GroupIcon array rule, when it is written with no index)
        if (!groupImageData.IsArray)
            return groupImageData.TryGetResolvedValue(out groupImageValue);

        IReadOnlyList<string> indexes = groupImageData.GetIndexes();

        for (int i = indexes.Count - 1; i >= 0; i--)
        {
            if (groupImageData.TryGetIndexValue(indexes[i], out groupImageValue) && !string.IsNullOrEmpty(groupImageValue.GetString()))
                return true;
        }

        groupImageValue = default;
        return false;
    }

    private void SetActorData(Unit elementObject, out List<Ability> unitButtonAbilities)
    {
        unitButtonAbilities = [];

        if (!StormCatalog.TryGetElementIdByUnitName(ActorDataObjectType, elementObject.Id, out string? actorId))
            actorId = elementObject.Id;

        if (!StormCatalog.TryGetElement(ActorDataObjectType, actorId, out StormXmlElement? actorElement))
        {
            Logger.LogTrace("Actor element not found for Unit {Id}", elementObject.Id);
            return;
        }

        // <VitalNames index="Life" value="UI/Life" />
        if (actorElement.TryGetMember("VitalNames", out StormXmlArray? vitalNamesData))
        {
            if (vitalNamesData.TryGetIndexValue("Life", out StormXmlValue lifeValue))
                elementObject.Life.LifeType = GameStringTextService.GetGameStringTextFromId(lifeValue.GetString());
            if (vitalNamesData.TryGetIndexValue("Shields", out StormXmlValue shieldsValue))
                elementObject.Shield.ShieldType = GameStringTextService.GetGameStringTextFromId(shieldsValue.GetString());
            if (vitalNamesData.TryGetIndexValue("Energy", out StormXmlValue energyValue))
                elementObject.Energy.EnergyType = GameStringTextService.GetGameStringTextFromId(energyValue.GetString());
        }

        if (actorElement.TryGetMember("GroupIcon", out StormXmlArray? groupIconData) &&
            groupIconData.TryGetMember("Image", out StormXmlArray? groupImageData) &&
            TryGetGroupIconImage(groupImageData, out StormXmlValue groupImageValue))
        {
            ImageFileNamePath? imageFilePath = GetImageFilePath(groupImageValue);
            if (imageFilePath is not null)
            {
                elementObject.UnitPortraits.TargetInfoPanel = imageFilePath.Image;
                elementObject.UnitPortraits.TargetInfoPanelPath = imageFilePath.FilePath;
            }
        }

        if (actorElement.TryGetMemberValue("MinimapIcon", out StormXmlValue miniMapIconValue))
        {
            ImageFileNamePath? imageFilePath = GetImageFilePath(miniMapIconValue);
            if (imageFilePath is not null)
            {
                elementObject.UnitPortraits.MiniMapIcon = imageFilePath.Image;
                elementObject.UnitPortraits.MiniMapIconPath = imageFilePath.FilePath;
            }
        }

        if (actorElement.TryGetMemberValue("UnitButton", out StormXmlValue unitButtonValue))
        {
            AddUnitButtonAbility(unitButtonAbilities, unitButtonValue);
        }

        if (actorElement.TryGetMemberValue("UnitButtonMultiple", out StormXmlValue unitButtonMultipleValue))
        {
            AddUnitButtonAbility(unitButtonAbilities, unitButtonMultipleValue);
        }
    }

    private void SetUnitData(Unit elementObject, StormXmlElement stormElement)
    {
        SetNameProperty(elementObject, stormElement);
        SetDescriptionProperty(elementObject, stormElement);

        if (stormElement.TryGetMemberValue("LifeMax", out StormXmlValue lifeMaxValue))
        {
            elementObject.Life.LifeMax = lifeMaxValue.GetDouble();

            if (TryGetScaling(stormElement, "LifeMax", out StormNumber lifeMaxScaling))
            {
                elementObject.Life.LifeMaxScaling = lifeMaxScaling.Value;
                elementObject.Life.LifeMaxFormula = LevelScalingFormula.GetFormula(elementObject.Life.LifeMax, lifeMaxScaling.FixedValue);
            }
        }

        if (stormElement.TryGetMemberValue("LifeRegenRate", out StormXmlValue lifeRegenRateValue))
        {
            elementObject.Life.LifeRegenerationRate = lifeRegenRateValue.GetDouble();

            if (TryGetScaling(stormElement, "LifeRegenRate", out StormNumber lifeRegenRateScaling))
            {
                elementObject.Life.LifeRegenerationRateScaling = lifeRegenRateScaling.Value;
                elementObject.Life.LifeRegenerationRateFormula = LevelScalingFormula.GetPerGameLoopFormula(elementObject.Life.LifeRegenerationRate, lifeRegenRateScaling.FixedValue);
            }
        }

        if (stormElement.TryGetMemberValue("ShieldsMax", out StormXmlValue shieldsMaxValue))
        {
            elementObject.Shield.ShieldMax = shieldsMaxValue.GetDouble();

            if (TryGetScaling(stormElement, "ShieldsMax", out StormNumber shieldsMaxScaling))
            {
                elementObject.Shield.ShieldMaxScaling = shieldsMaxScaling.Value;
                elementObject.Shield.ShieldMaxFormula = LevelScalingFormula.GetFormula(elementObject.Shield.ShieldMax, shieldsMaxScaling.FixedValue);
            }
        }

        if (stormElement.TryGetMemberValue("ShieldRegenDelay", out StormXmlValue shieldsRegenDelayValue))
            elementObject.Shield.ShieldRegenerationDelay = shieldsRegenDelayValue.GetDouble();

        if (stormElement.TryGetMemberValue("ShieldRegenRate", out StormXmlValue shieldRegenRateValue))
        {
            elementObject.Shield.ShieldRegenerationRate = shieldRegenRateValue.GetDouble();

            if (TryGetScaling(stormElement, "ShieldRegenRate", out StormNumber shieldRegenRateScaling))
            {
                elementObject.Shield.ShieldRegenerationRateScaling = shieldRegenRateScaling.Value;
                elementObject.Shield.ShieldRegenerationRateFormula = LevelScalingFormula.GetPerGameLoopFormula(elementObject.Shield.ShieldRegenerationRate, shieldRegenRateScaling.FixedValue);
            }
        }

        if (stormElement.TryGetMemberValue("EnergyMax", out StormXmlValue energyMaxValue))
            elementObject.Energy.EnergyMax = energyMaxValue.GetDouble();

        if (stormElement.TryGetMemberValue("EnergyRegenRate", out StormXmlValue energyRegenRateValue))
            elementObject.Energy.EnergyRegenerationRate = energyRegenRateValue.GetDouble();

        if (stormElement.TryGetMemberValue("InnerRadius", out StormXmlValue innerRadiusValue))
            elementObject.InnerRadius = innerRadiusValue.GetDouble();

        if (stormElement.TryGetMemberValue("Radius", out StormXmlValue radiusValue))
            elementObject.Radius = radiusValue.GetDouble();

        if (stormElement.TryGetMemberValue("Sight", out StormXmlValue sightValue))
            elementObject.Sight = sightValue.GetDouble();

        if (stormElement.TryGetMemberValue("Speed", out StormXmlValue speedValue))
            elementObject.Speed = speedValue.GetDouble();

        if (stormElement.TryGetMemberValue("UnitDamageType", out StormXmlValue unitDamageTypeData))
        {
            string unitDamageTypeValue = unitDamageTypeData.GetString();
            if (Enum.TryParse(unitDamageTypeValue, true, out ArmorSet armorSet))
            {
                elementObject.DamageType = armorSet;
            }
            else
            {
                elementObject.DamageType = ArmorSet.Unknown;
                Logger.LogWarning("Unknown armor set type {ArmorSet} for damage type", unitDamageTypeValue);
            }
        }

        if (stormElement.TryGetMemberValue("KillXP", out StormXmlValue killXpValue))
            elementObject.KillXP = killXpValue.GetInt32();

        // <HeroPlaystyleFlags index="Escaper" value="1" />
        foreach ((string flag, StormXmlMember flagItem) in stormElement.GetArrayItems("HeroPlaystyleFlags"))
        {
            if (!flagItem.Value.TryGetInt32(out int value))
                continue;

            if (value == 1)
                elementObject.HeroPlayStyles.Add(flag);
            else if (value == 0)
                elementObject.HeroPlayStyles.Remove(flag);
        }

        // <Attributes index="Heroic" value="1" />
        foreach ((string attribute, StormXmlMember attributeItem) in stormElement.GetArrayItems("Attributes"))
        {
            if (!attributeItem.Value.TryGetInt32(out int value))
                continue;

            if (value == 1)
                elementObject.Attributes.Add(attribute);
            else if (value == 0)
                elementObject.Attributes.Remove(attribute);
        }

        if (stormElement.TryGetMemberValue("Gender", out StormXmlValue genderData))
        {
            string genderValue = genderData.GetString();

            if (Enum.TryParse(genderValue, out Gender genderResult))
                elementObject.Gender = genderResult;
            else
                Logger.LogWarning("Unknown gender {Gender}", genderValue);
        }
    }

    private void SetBehaviors(Unit elementObject, StormXmlElement stormElement, out List<StormXmlElement> behaviorAbilityElements)
    {
        behaviorAbilityElements = [];

        // <BehaviorArray Link="..." />
        foreach ((_, StormXmlMember behaviorItem) in stormElement.GetArrayItems("BehaviorArray"))
        {
            if (!behaviorItem.TryGetMemberValue("Link", out StormXmlValue linkValue))
                continue;

            string linkId = linkValue.GetString();

            if (!StormCatalog.TryGetElement("Behavior", linkId, out StormXmlElement? behaviorStormElement))
                continue;

            if (behaviorStormElement.IsElement("CBehaviorVeterancy"))
                elementObject.ScalingLinkIds.Add(linkId);
            else if (behaviorStormElement.IsElement("CBehaviorAbility"))
                behaviorAbilityElements.Add(behaviorStormElement);
        }
    }

    private void SetArmorData(Unit elementObject, StormXmlElement stormElement)
    {
        if (!stormElement.TryGetMemberValue("ArmorLink", out StormXmlValue armorLinkValue))
            return;

        if (!StormCatalog.TryGetElement("Armor", armorLinkValue.GetString(), out StormXmlElement? armorStormElement))
            return;

        // <ArmorSet index="Hero">
        foreach ((string type, StormXmlMember typeData) in armorStormElement.GetArrayItems("ArmorSet"))
        {
            UnitArmor? unitArmor = null;

            // <ArmorMitigationTable index="Ability" value="15" />
            foreach ((string damageType, StormXmlMember damageTypeItem) in typeData.GetArrayItems("ArmorMitigationTable"))
            {
                if (!damageTypeItem.Value.HasValue)
                    continue;

                // one for the armor set, which can have an item for each damage type
                unitArmor ??= new UnitArmor();

                double armorValue = damageTypeItem.Value.GetDouble();

                if (damageType.Equals("basic", StringComparison.OrdinalIgnoreCase))
                    unitArmor.BasicArmor = armorValue;
                else if (damageType.Equals("ability", StringComparison.OrdinalIgnoreCase))
                    unitArmor.AbilityArmor = armorValue;
                else if (damageType.Equals("splash", StringComparison.OrdinalIgnoreCase))
                    unitArmor.SplashArmor = armorValue;
            }

            if (unitArmor is null)
                continue;

            if (Enum.TryParse(type, true, out ArmorSet armorSet))
            {
                elementObject.Armor[armorSet] = unitArmor;
            }
            else
            {
                Logger.LogWarning("Unknown armor set type {ArmorSet}", type);
                elementObject.Armor[ArmorSet.Unknown] = unitArmor;
            }
        }
    }

    private void SetWeaponData(Unit elementObject, StormXmlElement stormElement)
    {
        // <WeaponArray Link="..." />
        foreach ((_, StormXmlMember weaponItem) in stormElement.GetArrayItems("WeaponArray"))
        {
            if (!weaponItem.TryGetMemberValue("Link", out StormXmlValue linkValue))
                continue;

            string linkId = linkValue.GetString();

            if (!StormCatalog.TryGetElement("Weapon", linkId, out StormXmlElement? weaponStormElement))
                continue;

            UnitWeapon unitWeapon = new()
            {
                NameId = linkId,
            };

            if (weaponStormElement.TryGetMemberValue("Range", out StormXmlValue rangeValue))
                unitWeapon.Range = rangeValue.GetDouble();

            if (weaponStormElement.TryGetMemberValue("MinimumRange", out StormXmlValue minimumRangeValue))
                unitWeapon.MinimumRange = minimumRangeValue.GetDouble();

            if (weaponStormElement.TryGetMemberValue("Period", out StormXmlValue periodValue))
                unitWeapon.Period = periodValue.GetDouble();

            // <Options index="Disabled" value="1" />
            if (weaponStormElement.TryGetMember("Options", out StormXmlArray? optionsData))
            {
                if (optionsData.TryGetIndexValue("Disabled", out StormXmlValue disabledValue) && disabledValue.GetInt32() == 1)
                    unitWeapon.IsDisabled = true;
            }

            if (weaponStormElement.TryGetMemberValue("DisplayEffect", out StormXmlValue displayEffectValue))
            {
                string displayEffectId = displayEffectValue.GetString();

                if (StormCatalog.TryGetElement("Effect", displayEffectId, out StormXmlElement? effectStormElement))
                {
                    if (effectStormElement.TryGetMemberValue("Amount", out StormXmlValue amountValue))
                    {
                        unitWeapon.Damage = amountValue.GetDouble();

                        if (TryGetScaling(effectStormElement, "Amount", out StormNumber damageScaling))
                        {
                            unitWeapon.DamageScaling = damageScaling.Value;
                            unitWeapon.DamageFormula = LevelScalingFormula.GetFormula(unitWeapon.Damage, damageScaling.FixedValue);
                        }
                    }

                    // <AttributeFactor index="Structure" value="0.5" />
                    foreach ((string attribute, StormXmlMember attributeFactorItem) in effectStormElement.GetArrayItems("AttributeFactor"))
                    {
                        if (attributeFactorItem.Value.HasValue)
                            unitWeapon.AttributeFactors[attribute] = attributeFactorItem.Value.GetDouble();
                    }
                }
            }

            if (weaponStormElement.TryGetMember("Cost", out StormXmlArray? costData))
                SetWeaponCostData(unitWeapon, costData);

            elementObject.Weapons.Add(unitWeapon);
        }
    }

    private void SetAbilityData(Unit elementObject, StormXmlElement stormElement, IEnumerable<Ability> unitButtonAbilities, IEnumerable<StormXmlElement> behaviorAbilityStormElements)
    {
        // keep track of abilities that are being added; by their nameId
        // when we add an ability, we remove it from the checklist
        HashSet<string> abilityIdChecklist = new(StringComparer.OrdinalIgnoreCase);

        // keep track of abilities that have parent ids
        List<Ability> abilitiesWithParentIds = [];

        // the link ids of the abilities that have been added, so an ability is only added once
        HashSet<LinkId> addedLinkIds = [];

        // loop through the abilArray to get the ability ids, <AbilArray Link="..." />
        foreach ((_, StormXmlMember abilItem) in stormElement.GetArrayItems("AbilArray"))
        {
            if (abilItem.TryGetMemberValue("Link", out StormXmlValue linkValue))
            {
                abilityIdChecklist.Add(linkValue.GetString());
            }
        }

        // loop through the cardlayouts to get the abilities
        foreach ((_, StormXmlMember cardLayoutsElement) in stormElement.GetArrayItems("CardLayouts"))
        {
            foreach ((_, StormXmlMember layoutButtonsElement) in cardLayoutsElement.GetArrayItems("LayoutButtons"))
            {
                // Face="Move" Type="AbilCmd" AbilCmd="move,Move" Slot="Stop" />
                Ability? ability = _abilityParser.GetAbility(layoutButtonsElement);

                if (ability is null)
                    continue;

                if (ability.AbilityType != AbilityType.Passive)
                    abilityIdChecklist.Remove(ability.AbilityElementId);

                if ((AllowSpecialAbilities is false && ability is { AbilityType: AbilityType.Taunt or AbilityType.Dance or AbilityType.Spray or AbilityType.Voice }) ||
                    (AllowHiddenAbilities is false && ability is { AbilityType: AbilityType.Hidden }))
                    continue;

                ProcessAbility(elementObject, ability, abilitiesWithParentIds, addedLinkIds);
            }
        }

        // loop through the unit button abilities
        foreach (Ability unitButtonAbility in unitButtonAbilities)
        {
            ProcessAbility(elementObject, unitButtonAbility, abilitiesWithParentIds, addedLinkIds);
        }

        // loop through the behavior abilities
        foreach (StormXmlElement behaviorStormElement in behaviorAbilityStormElements)
        {
            foreach ((_, StormXmlMember buttonItem) in behaviorStormElement.GetArrayItems("Buttons"))
            {
                Ability? behaviorAbility = _abilityParser.GetBehaviorAbility(buttonItem);
                if (behaviorAbility is null)
                    continue;

                abilityIdChecklist.Remove(behaviorAbility.AbilityElementId);

                ProcessAbility(elementObject, behaviorAbility, abilitiesWithParentIds, addedLinkIds);
            }
        }

        if (AllowHiddenAbilities)
        {
            // for any that are left in the ability checklist, we create an ability
            foreach (string abilityId in abilityIdChecklist)
            {
                Ability? ability = _abilityParser.GetAbility(abilityId);

                if (ability is null)
                    continue;

                ProcessAbility(elementObject, ability, abilitiesWithParentIds, addedLinkIds);
            }
        }

        // for any abilities that have parent abilities, we add them as subabilities
        foreach (Ability ability in abilitiesWithParentIds)
        {
            elementObject.AddAsLayoutSubAbilityToAbility(ability);
        }
    }

    // <Cost><Vital index="Energy" value="5" /></Cost>
    private void SetWeaponCostData(UnitWeapon unitWeapon, StormXmlArray costElementData)
    {
        if (!costElementData.TryGetMember("Vital", out StormXmlArray? vitalData))
            return;

        foreach ((string index, StormXmlMember vitalCostItem) in vitalData.GetItems())
        {
            if (!vitalCostItem.Value.HasValue)
                continue;

            double vitalCost = vitalCostItem.Value.GetDouble();
            if (Enum.TryParse(index, true, out VitalType vitalType))
            {
                unitWeapon.VitalCost[vitalType] = vitalCost;
            }
            else
            {
                Logger.LogWarning("Unknown vital type {VitalType} for weapon {WeaponId}", index, unitWeapon.NameId);
                unitWeapon.VitalCost[VitalType.Unknown] = vitalCost;
            }
        }
    }

    private void AddUnitButtonAbility(List<Ability> unitButtonAbilities, StormXmlValue unitButtonValue)
    {
        string unitButtonId = unitButtonValue.GetString();

        // these are just buttons and have no abil
        Ability? ability = _abilityParser.GetUnitButtonAbility(unitButtonId);
        if (ability is not null)
        {
            unitButtonAbilities.Add(ability);
        }
    }
}
