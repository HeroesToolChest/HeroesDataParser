namespace HeroesDataParser.Infrastructure.XmlDataParsers.SubParsers;

public class AbilityTalentParserBase : ParserBase
{
    /// <summary>
    /// Gets the value for an ability that has no ability element id.
    /// </summary>
    public const string PassiveAbilityElementId = ":PASSIVE:";

    /// <summary>
    /// Gets the value for a button that has no button element id.
    /// </summary>
    public const string NoButtonElementId = ":NONE:";

    /// <summary>
    /// Gets the name of the custom hdp parentAbil attribute or element name.
    /// </summary>
    public const string HdpParentAbilName = "hdp-ParentAbilArray";

    /// <summary>
    /// Gets the name of the custom hdp parentTalent attribute or element name.
    /// </summary>
    public const string HdpParentTalentName = "hdp-ParentTalentArray";

    /// <summary>
    /// Gets the name of the custom hdp ability parentLink element name.
    /// </summary>
    public const string HdpParentAbilLinkName = "hdp-ParentAbilLinkArray";

    /// <summary>
    /// Gets the name of the custom hdp talent parentLink element name.
    /// </summary>
    public const string HdpParentTalentLinkName = "hdp-ParentTalentLinkArray";

    public AbilityTalentParserBase(ILogger<AbilityTalentParserBase> logger, IOptions<RootOptions> options, IHeroesStormLoaderService heroesStormLoaderService, IGameStringTextService gameStringTextService)
        : base(logger, options, heroesStormLoaderService, gameStringTextService)
    {
    }

    protected static void SetCustomParentElements(AbilityTalentBase abilityTalent, StormXmlMember elementData)
    {
        foreach ((_, StormXmlMember item) in elementData.GetArrayItems(HdpParentAbilName))
        {
            string value = item.Value.GetString();
            if (!string.IsNullOrEmpty(value))
                abilityTalent.ParentAbilityElementIds.Add(value);
        }

        foreach ((_, StormXmlMember item) in elementData.GetArrayItems(HdpParentTalentName))
        {
            string value = item.Value.GetString();
            if (!string.IsNullOrEmpty(value))
                abilityTalent.ParentTalentElementIds.Add(value);
        }

        foreach ((_, StormXmlMember item) in elementData.GetArrayItems(HdpParentAbilLinkName))
        {
            SetHdpParentAbilLink(abilityTalent, item);
        }

        foreach ((_, StormXmlMember item) in elementData.GetArrayItems(HdpParentTalentLinkName))
        {
            SetHdpParentTalentLink(abilityTalent, item);
        }
    }

    protected void SetButtonData(AbilityTalentBase abilityTalent)
    {
        if (!StormCatalog.TryGetElement("Button", abilityTalent.ButtonElementId, out StormXmlElement? buttonElement))
            return;

        StormXmlMember buttonDataValues = buttonElement.Members;

        if (buttonDataValues.TryGetMemberValue("Name", out StormXmlValue nameValue))
            abilityTalent.Name = GameStringTextService.GetGameStringTextFromId(nameValue.GetString());

        if (buttonDataValues.TryGetMemberValue("SimpleDisplayText", out StormXmlValue simpleDisplayTextValue))
            abilityTalent.ShortText = GameStringTextService.GetGameStringTextFromId(simpleDisplayTextValue.GetString());

        if (buttonDataValues.TryGetMemberValue("Tooltip", out StormXmlValue tooltipValue))
            abilityTalent.FullText = GameStringTextService.GetGameStringTextFromId(tooltipValue.GetString());

        if (buttonDataValues.TryGetMemberValue("Icon", out StormXmlValue iconValue))
        {
            ImageFileNamePath? imageFilePath = GetImageFilePath(iconValue);
            if (imageFilePath is not null)
            {
                abilityTalent.Icon = imageFilePath.Image;
                abilityTalent.IconPath = imageFilePath.FilePath;
            }
        }

        // must be done before the TooltipVital overrides
        // <TooltipVitalName index="Energy" value="UI/Tooltip/Abil/Mana" />
        if (buttonDataValues.TryGetMember("TooltipVitalName", out StormXmlArray? tooltipVitalNonOverrideData) && tooltipVitalNonOverrideData.TryGetResolvedValue(out StormXmlValue tooltipVitalNonOverrideValue))
        {
            string? value = GameStringTextService.GetStormGameString(tooltipVitalNonOverrideValue.GetString());

            if (!string.IsNullOrEmpty(value))
            {
                if (tooltipVitalNonOverrideData.ContainsIndex("Energy") && abilityTalent.EnergyCost is not null)
                    abilityTalent.EnergyText = GameStringTextService.GetGameStringTextFromGameString(value.Replace(GameStringConstants.ReplacementCharacter, abilityTalent.EnergyCost));
                else if (tooltipVitalNonOverrideData.ContainsIndex("Life") && abilityTalent.LifeCost is not null)
                    abilityTalent.LifeText = GameStringTextService.GetGameStringTextFromGameString(value.Replace(GameStringConstants.ReplacementCharacter, abilityTalent.LifeCost));
            }
        }

        // <TooltipVitalOverrideText index="Energy" value="..." />
        if (buttonDataValues.TryGetMember("TooltipVitalOverrideText", out StormXmlArray? tooltipVitalOverrideTextData))
        {
            if (tooltipVitalOverrideTextData.TryGetIndexValue("Energy", out StormXmlValue energyValue))
            {
                string? energyText = GameStringTextService.GetStormGameString(energyValue.GetString());
                if (!string.IsNullOrEmpty(energyText))
                {
                    if (buttonDataValues.TryGetMember("TooltipVitalName", out StormXmlArray? tooltipVitalNameData) && tooltipVitalNameData.TryGetIndexValue("Energy", out StormXmlValue vitalNameEnergyValue))
                    {
                        string? defaultEnergyText = GameStringTextService.GetStormGameString(vitalNameEnergyValue.GetString());

                        if (!string.IsNullOrEmpty(defaultEnergyText))
                            abilityTalent.EnergyText = GameStringTextService.GetGameStringTextFromGameString(defaultEnergyText.Replace(GameStringConstants.ReplacementCharacter, energyText, StringComparison.OrdinalIgnoreCase));
                    }
                }
            }

            if (tooltipVitalOverrideTextData.TryGetIndexValue("Life", out StormXmlValue lifeValue))
            {
                string? lifeText = GameStringTextService.GetStormGameString(lifeValue.GetString());
                if (!string.IsNullOrEmpty(lifeText))
                {
                    if (buttonDataValues.TryGetMember("TooltipVitalName", out StormXmlArray? tooltipVitalNameData) && tooltipVitalNameData.TryGetIndexValue("Life", out StormXmlValue vitalNameLifeValue))
                    {
                        string? defaultLifeText = GameStringTextService.GetStormGameString(vitalNameLifeValue.GetString());

                        if (!string.IsNullOrEmpty(defaultLifeText))
                            abilityTalent.LifeText = GameStringTextService.GetGameStringTextFromGameString(defaultLifeText.Replace(GameStringConstants.ReplacementCharacter, lifeText, StringComparison.OrdinalIgnoreCase));
                    }
                }
            }
        }

        if (buttonDataValues.TryGetMemberValue("TooltipCooldownOverrideText", out StormXmlValue tooltipCooldownOverrideTextValue))
            SetTooltipCooldownOverrideText(abilityTalent, tooltipCooldownOverrideTextValue);

        // <TooltipFlags index="ShowName" value="0" />
        if (buttonDataValues.TryGetMember("TooltipFlags", out StormXmlArray? tooltipFlagsData))
        {
            if (IsFlagValue(tooltipFlagsData, "ShowName", 0))
            {
                abilityTalent.Name = null;
            }

            if (IsFlagValue(tooltipFlagsData, "ShowUsage", 0))
            {
                abilityTalent.EnergyText = null;
                abilityTalent.LifeText = null;
            }

            if (IsFlagValue(tooltipFlagsData, "ShowCooldown", 0))
            {
                abilityTalent.CooldownText = null;
            }
        }

        if (buttonDataValues.TryGetMemberValue("UseHotkeyLabel", out StormXmlValue useHotkeyLabelValue))
        {
            if (useHotkeyLabelValue.GetInt32() == 0)
                abilityTalent.IsActive = false; // ability has no hotkey, not activable
        }

        // <TooltipAppender Validator="..." />
        foreach ((_, StormXmlMember tooltipAppenderData) in buttonDataValues.GetArrayItems("TooltipAppender"))
        {
            if (tooltipAppenderData.TryGetMemberValue("Validator", out StormXmlValue validatorValue))
            {
                ProcessValidatorData(abilityTalent, validatorValue.GetString());
            }
        }

        if (buttonDataValues.TryGetMemberValue("hdp-IsActive", out StormXmlValue hdpIsActiveValue))
        {
            if (hdpIsActiveValue.GetInt32() == 1)
                abilityTalent.IsActive = true;
            else if (hdpIsActiveValue.GetInt32() == 0)
                abilityTalent.IsActive = false;
        }

        SetCustomParentElements(abilityTalent, buttonDataValues);
    }

    protected void SetAbilityData(StormXmlElement abilityElement, AbilityTalentBase abilityTalent, string? abilCmdIndex)
    {
        StormXmlMember abilityDataValues = abilityElement.Members;

        // it's important to have the cost data set first (before the button data) because the tooltips need the cost data
        // only when there is no abilCmdIndex set, or if it's On
        if ((string.IsNullOrEmpty(abilCmdIndex) || !abilCmdIndex.Equals("Off", StringComparison.OrdinalIgnoreCase)) && abilityDataValues.TryGetMember("Cost", out StormXmlArray? costData))
            SetCostData(abilityTalent, costData);

        // OffCost is the when is ability is manually cancelled
        if (!string.IsNullOrWhiteSpace(abilCmdIndex) && abilCmdIndex.Equals("Off", StringComparison.OrdinalIgnoreCase) && abilityDataValues.TryGetMember("OffCost", out StormXmlArray? offCostData))
            SetCostData(abilityTalent, offCostData);

        if (abilityDataValues.TryGetMember("Effect", out StormXmlArray? effectData) && effectData.TryGetResolvedValue(out StormXmlValue effectValue))
            SetEffectData(abilityTalent, effectValue.GetString());

        if (abilityDataValues.TryGetMemberValue("Name", out StormXmlValue nameValue))
            abilityTalent.Name = GameStringTextService.GetGameStringTextFromId(nameValue.GetString());

        foreach ((_, StormXmlMember producedUnitItem) in abilityDataValues.GetArrayItems("ProducedUnitArray"))
        {
            AddSummonedUnit(abilityTalent, producedUnitItem.Value.GetString());
        }

        if (abilityDataValues.TryGetMemberValue("ParentAbil", out StormXmlValue parentAbilValue))
        {
            string value = parentAbilValue.GetString();
            if (!string.IsNullOrEmpty(value))
            {
                abilityTalent.ParentAbilityElementIds.Add(value);
            }
        }

        SetCustomParentElements(abilityTalent, abilityDataValues);

        // must be done last
        // <CmdButtonArray index="Execute" DefaultButtonFace="..." />
        if (abilityDataValues.TryGetMember("CmdButtonArray", out StormXmlArray? cmdButtonArrayData))
        {
            if (abilCmdIndex is not null && cmdButtonArrayData.TryGetByIndex(abilCmdIndex, out StormXmlMember? abilCmdData))
            {
                SetCmdButtonArrayData(abilityTalent, abilCmdData);
            }
            else if (cmdButtonArrayData.TryGetByIndex("Execute", out StormXmlMember? executeData))
            {
                SetCmdButtonArrayData(abilityTalent, executeData);
            }
        }
    }

    private static bool IsFlagValue(StormXmlArray flagsData, string flag, int value) =>
        flagsData.TryGetIndexValue(flag, out StormXmlValue flagValue) && flagValue.TryGetInt32(out int flagIntValue) && flagIntValue == value;

    private static void SetHdpParentAbilLink(AbilityTalentBase abilityTalent, StormXmlMember hdpParentAbilLinkNameData)
    {
        if (hdpParentAbilLinkNameData.TryGetMemberValue("abilityId", out StormXmlValue abilityIdValue) &&
            hdpParentAbilLinkNameData.TryGetMemberValue("buttonId", out StormXmlValue buttonIdValue) &&
            hdpParentAbilLinkNameData.TryGetMemberValue("abilityType", out StormXmlValue abilityTypeValue) && Enum.TryParse(abilityTypeValue.GetString(), true, out AbilityType abilityType))
        {
            abilityTalent.ParentAbilityLinkIds.Add(new AbilityLinkId(abilityIdValue.GetString(), buttonIdValue.GetString(), abilityType));
        }
    }

    private static void SetHdpParentTalentLink(AbilityTalentBase abilityTalent, StormXmlMember hdpParentTalentLinkNameData)
    {
        if (hdpParentTalentLinkNameData.TryGetMemberValue("talentId", out StormXmlValue talentIdValue) &&
            hdpParentTalentLinkNameData.TryGetMemberValue("buttonId", out StormXmlValue buttonIdValue) &&
            hdpParentTalentLinkNameData.TryGetMemberValue("abilityType", out StormXmlValue abilityTypeValue) && Enum.TryParse(abilityTypeValue.GetString(), true, out AbilityType abilityType) &&
            hdpParentTalentLinkNameData.TryGetMemberValue("talentTier", out StormXmlValue talentTierValue) && Enum.TryParse(talentTierValue.GetString(), true, out TalentTier talentTier))
        {
            abilityTalent.ParentTalentLinkIds.Add(new TalentLinkId(talentIdValue.GetString(), buttonIdValue.GetString(), abilityType, talentTier));
        }
    }

    // <Cost><Charge .../><Cooldown TimeUse="..." /><Vital index="Energy" value="..." /></Cost>
    private void SetCostData(AbilityTalentBase abilityTalent, StormXmlArray costElementData)
    {
        if (costElementData.TryGetMember("Charge", out StormXmlArray? chargeData))
            SetCostChargeData(abilityTalent, chargeData);

        if (costElementData.TryGetMember("Cooldown", out StormXmlArray? cooldownData))
        {
            if (cooldownData.TryGetMemberValue("TimeUse", out StormXmlValue timeUseValue))
            {
                string cooldownString = timeUseValue.GetString();
                double cooldown = timeUseValue.GetDouble();

                if (abilityTalent.Charges is not null && abilityTalent.Charges.CountUse > 0)
                {
                    abilityTalent.Charges.RecastCooldown = cooldown;
                }

                if (abilityTalent.CooldownText is null || (abilityTalent.Charges is not null && abilityTalent.Charges.IsCountHidden))
                {
                    if (cooldown == 1)
                    {
                        string? abilTooltipCooldown = GameStringTextService.GetStormGameString(GameStringConstants.AbilTooltipCooldownText);
                        if (abilTooltipCooldown is not null)
                            abilityTalent.CooldownText = GameStringTextService.GetGameStringTextFromGameString(abilTooltipCooldown.Replace(GameStringConstants.ReplacementCharacter, cooldownString, StringComparison.OrdinalIgnoreCase));
                    }
                    else if (cooldown > 1)
                    {
                        string? abilTooltipCooldownPlural = GameStringTextService.GetStormGameString(GameStringConstants.AbilTooltipCooldownPluralText);
                        if (abilTooltipCooldownPlural is not null)
                            abilityTalent.CooldownText = GameStringTextService.GetGameStringTextFromGameString(abilTooltipCooldownPlural.Replace(GameStringConstants.ReplacementCharacter, cooldownString, StringComparison.OrdinalIgnoreCase));
                    }
                    else if (cooldown > 0 && (abilityTalent.Charges is null || !abilityTalent.Charges.HasCharges))
                    {
                        // a cooldown of 0 (e.g. Punisher Arena's Leap, TimeUse 0) is no cooldown, not a toggle cooldown
                        abilityTalent.ToggleCooldown = cooldown;
                    }
                }
            }
        }

        if (costElementData.TryGetMember("Vital", out StormXmlArray? vitalData))
        {
            if (vitalData.TryGetIndexValue("Energy", out StormXmlValue energyValue))
            {
                abilityTalent.EnergyCost = energyValue.GetString();
            }
        }
    }

    private void SetCostChargeData(AbilityTalentBase abilityTalent, StormXmlArray chargeData)
    {
        abilityTalent.Charges ??= new TooltipCharges();

        // this needs to be done first
        if (chargeData.TryGetMemberValue("Link", out StormXmlValue linkValue))
            SetChargeLinkData(abilityTalent, linkValue.GetString());

        // the linked charge data clears the charges if the link has none (e.g. only the default Location from the base class)
        abilityTalent.Charges ??= new TooltipCharges();

        if (chargeData.TryGetMemberValue("CountMax", out StormXmlValue countMaxValue))
            abilityTalent.Charges.CountMax = countMaxValue.GetInt32();

        if (chargeData.TryGetMemberValue("CountStart", out StormXmlValue countStartValue))
            abilityTalent.Charges.CountStart = countStartValue.GetInt32();

        if (chargeData.TryGetMemberValue("CountUse", out StormXmlValue countUseValue))
            abilityTalent.Charges.CountUse = countUseValue.GetInt32();

        if (chargeData.TryGetMemberValue("HideCount", out StormXmlValue hideCountValue))
            abilityTalent.Charges.IsCountHidden = hideCountValue.GetInt32() == 1;

        if (chargeData.TryGetMemberValue("TimeUse", out StormXmlValue timeUseData))
        {
            string? timeUseValue = timeUseData.GetString();

            string? replaceText;
            if (abilityTalent.Charges.CountMax.HasValue && abilityTalent.Charges.CountMax.Value > 1)
                replaceText = GameStringTextService.GetStormGameString(GameStringConstants.StringChargeCooldownColon); // Charge Cooldown:<space>
            else
                replaceText = GameStringTextService.GetStormGameString(GameStringConstants.StringCooldownColon); // Cooldown:<space>

            if (string.IsNullOrEmpty(replaceText))
                Logger.LogWarning("{ReplaceText} was not found", replaceText);

            string? cooldownTooltip;
            if (timeUseValue == "1")
                cooldownTooltip = GameStringTextService.GetStormGameString(GameStringConstants.AbilTooltipCooldownText);
            else
                cooldownTooltip = GameStringTextService.GetStormGameString(GameStringConstants.AbilTooltipCooldownPluralText);

            if (string.IsNullOrEmpty(cooldownTooltip))
                Logger.LogWarning("{CooldownTooltip} was not found", cooldownTooltip);

            string? cooldownTooltipFinal = cooldownTooltip?
                    .Replace(GameStringTextService.GetStormGameString(GameStringConstants.StringCooldownColon) ?? string.Empty, replaceText, StringComparison.OrdinalIgnoreCase)
                    .Replace(GameStringConstants.ReplacementCharacter, timeUseValue, StringComparison.OrdinalIgnoreCase);

            if (string.IsNullOrEmpty(cooldownTooltipFinal))
                Logger.LogWarning("No cooldown tooltip was set");
            else
                abilityTalent.CooldownText = GameStringTextService.GetGameStringTextFromGameString(cooldownTooltipFinal);
        }

        if (abilityTalent.Charges.HasCharges is false)
            abilityTalent.Charges = null;
    }

    // the link is the catalog and the id, e.g. Abil/AlarakTelekinesis
    private void SetChargeLinkData(AbilityTalentBase abilityTalent, string linkValue)
    {
        if (!string.IsNullOrEmpty(linkValue))
        {
            Span<Range> linkSplitSpan = stackalloc Range[2];
            linkValue.AsSpan().Split(linkSplitSpan, '/');

            // we need to check to see if the link is not pointing to the current (same) abilityTalent.
            if (linkValue[linkSplitSpan[1]].Equals(abilityTalent.AbilityElementId) is false)
            {
                if (StormCatalog.TryGetElement(linkValue[linkSplitSpan[0]], linkValue[linkSplitSpan[1]], out StormXmlElement? linkAbilElement) &&
                    linkAbilElement.TryGetMember("Cost", out StormXmlArray? costData) &&
                    costData.TryGetMember("Charge", out StormXmlArray? linkChargeData))
                {
                    SetCostChargeData(abilityTalent, linkChargeData);
                }
            }
        }
    }

    private void SetEffectData(AbilityTalentBase abilityTalent, string effectId)
    {
        if (!StormCatalog.TryGetElement("Effect", effectId, out StormXmlElement? stormElement))
            return;

        foreach ((_, StormXmlMember effectItem) in stormElement.GetArrayItems("EffectArray"))
        {
            ProcessEffectForSpawnUnit(abilityTalent, effectItem.Value.GetString());
        }

        if (stormElement.TryGetMemberValue("CaseDefault", out StormXmlValue caseDefaultValue))
            ProcessEffectForSpawnUnit(abilityTalent, caseDefaultValue.GetString());
        if (stormElement.TryGetMember("ProducedUnitArray", out StormXmlArray? producedUnitArrayData) && producedUnitArrayData.TryGetResolvedValue(out StormXmlValue producedUnitValue))
            ProcessEffectForSpawnUnit(abilityTalent, producedUnitValue.GetString());
    }

    private void SetCmdButtonArrayData(AbilityTalentBase abilityTalent, StormXmlMember cmdButtonArrayElementData)
    {
        if (cmdButtonArrayElementData.TryGetMemberValue("DefaultButtonFace", out StormXmlValue defaultButtonFaceData))
        {
            string defaultButtonFaceValue = defaultButtonFaceData.GetString();

            if (string.IsNullOrEmpty(abilityTalent.ButtonElementId))
                abilityTalent.ButtonElementId = defaultButtonFaceValue;
        }

        SetCustomParentElements(abilityTalent, cmdButtonArrayElementData);
        SetButtonData(abilityTalent);

        if (cmdButtonArrayElementData.TryGetMemberValue("Requirements", out StormXmlValue requirementsValue) &&
            StormCatalog.TryGetElement("Requirement", requirementsValue.GetString(), out StormXmlElement? requirementElement))
        {
            // <NodeArray index="Use" Link="0" />
            foreach ((string index, StormXmlMember nodeArray) in requirementElement.GetArrayItems("NodeArray"))
            {
                if (index.Equals("use", StringComparison.OrdinalIgnoreCase) &&
                    nodeArray.TryGetMemberValue("Link", out StormXmlValue linkValue) && linkValue.GetString() == "0")
                {
                    abilityTalent.IsValid = false;
                }
            }
        }
    }

    private void ProcessEffectForSpawnUnit(AbilityTalentBase abilityTalent, string id)
    {
        if (!StormCatalog.TryGetElement("Effect", id, out StormXmlElement? stormElement))
            return;

        if (stormElement.TryGetMemberValue("SpawnUnit", out StormXmlValue spawnUnitValue))
        {
            AddSummonedUnit(abilityTalent, spawnUnitValue.GetString());
        }
    }

    private void AddSummonedUnit(AbilityTalentBase abilityTalent, string unitId)
    {
        if (!StormCatalog.TryGetElement("Unit", unitId, out StormXmlElement? unitStormElement))
            return;

        // <Attributes index="Summoned" value="1" />
        if (unitStormElement.TryGetMember("Attributes", out StormXmlArray? attributesData) && IsFlagValue(attributesData, "Summoned", 1))
            abilityTalent.SummonedUnitIds.Add(unitId);
    }

    private void ProcessValidatorData(AbilityTalentBase abilityTalent, string validatorId)
    {
        // find the validator
        if (!StormCatalog.TryGetElement("Validator", validatorId, out StormXmlElement? validatorElement))
            return;

        if (validatorElement.TryGetMemberValue("Value", out StormXmlValue valueData))
        {
            // this is the CTalent id
            string valueValue = valueData.GetString();

            // check if it exists
            if (StormCatalog.ElementExists("Talent", valueValue))
                abilityTalent.TooltipAppendersTalentElementIds.Add(valueValue);
        }
        else
        {
            foreach ((_, StormXmlMember combineItem) in validatorElement.GetArrayItems("CombineArray"))
            {
                // another validator id
                ProcessValidatorData(abilityTalent, combineItem.Value.GetString());
            }
        }
    }

    private void SetTooltipCooldownOverrideText(AbilityTalentBase abilityTalent, StormXmlValue tooltipCooldownOverrideTextValue)
    {
        if (abilityTalent is Talent && (string.IsNullOrEmpty(abilityTalent.AbilityElementId) || abilityTalent.AbilityElementId == PassiveAbilityElementId))
            return; // if a talent has no ability element id or is passive, then we don't set the cooldown text

        string? cooldownText = GameStringTextService.GetStormGameString(tooltipCooldownOverrideTextValue.GetString());
        if (string.IsNullOrEmpty(cooldownText))
            return;

        string? defaultCooldownText = GameStringTextService.GetStormGameString(GameStringConstants.StringCooldownColon);
        if (string.IsNullOrEmpty(defaultCooldownText))
            return;

        GameStringText cooldownTooltip = GameStringTextService.GetGameStringText(cooldownText);

        if (!cooldownTooltip.PlainText.StartsWith(defaultCooldownText, StringComparison.OrdinalIgnoreCase))
            abilityTalent.CooldownText = GameStringTextService.GetGameStringTextFromGameString($"{defaultCooldownText}{cooldownText}");
        else
            abilityTalent.CooldownText = cooldownTooltip;
    }
}
