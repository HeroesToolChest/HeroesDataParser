namespace HeroesDataParser.Infrastructure.XmlDataParsers;

public class VeterancyParser : DataParser<Veterancy>
{
    private readonly ILogger<VeterancyParser> _logger;

    public VeterancyParser(ILogger<VeterancyParser> logger, IOptions<RootOptions> options, IHeroesStormLoaderService heroesStormLoaderService, IGameStringTextService gameStringTextService)
        : base(logger, options, heroesStormLoaderService, gameStringTextService)
    {
        _logger = logger;
    }

    public override string DataObjectType => "Behavior";

    protected override string[] AllowedElementTypes => ["CBehaviorVeterancy"];

    protected override void SetProperties(Veterancy elementObject, StormXmlElement stormElement)
    {
        if (stormElement.TryGetMember("Flags", out StormXmlArray? flagsData))
        {
            if (flagsData.TryGetIndexValue("CombineNumericModifications", out StormXmlValue numericModsData) && numericModsData.TryGetInt32(out int numericModsValue))
                elementObject.CombineModifications = numericModsValue == 1;
            if (flagsData.TryGetIndexValue("CombineXP", out StormXmlValue combineXPData) && combineXPData.TryGetInt32(out int combineXPDataValue))
                elementObject.CombineXP = combineXPDataValue == 1;
        }

        foreach ((_, StormXmlMember veterancyLevelData) in stormElement.GetArrayItems("VeterancyLevelArray"))
        {
            VeterancyLevel veterancyLevel = new();

            if (veterancyLevelData.TryGetMemberValue("MinVeterancyXP", out StormXmlValue minVeterancyXpValue))
                veterancyLevel.MinimumVeterancyXP = minVeterancyXpValue.GetInt32();

            if (veterancyLevelData.TryGetMember("Modification", out StormXmlArray? modificationData))
            {
                VeterancyModification veterancyModification = new();

                if (modificationData.TryGetMemberValue("KillXPBonus", out StormXmlValue killXpBonusValue))
                    veterancyModification.KillXpBonus = killXpBonusValue.GetDouble();

                ParseDamageDealtScaled(modificationData, veterancyModification);
                ParseDamageDealtFraction(modificationData, veterancyModification);
                ParseVitalMaxArray(modificationData, veterancyModification);
                ParseVitalMaxFractionArray(modificationData, veterancyModification);
                ParseVitalRegenArray(modificationData, veterancyModification);
                ParseVitalRegenFractionArray(modificationData, veterancyModification);

                veterancyLevel.VeterancyModification = veterancyModification;
            }

            elementObject.VeterancyLevels.Add(veterancyLevel);
        }
    }

    // the values of an array that is indexed by the name (e.g. <DamageDealtScaled index="Basic" value="25" />)
    private static bool TryGetIndexedDouble(StormXmlArray modificationData, string arrayName, string index, out double value)
    {
        if (modificationData.TryGetMember(arrayName, out StormXmlArray? arrayData) && arrayData.TryGetIndexValue(index, out StormXmlValue indexValue))
        {
            value = indexValue.GetDouble();
            return true;
        }

        value = 0;
        return false;
    }

    private static void ParseDamageDealtScaled(StormXmlArray modificationData, VeterancyModification veterancyModification)
    {
        if (TryGetIndexedDouble(modificationData, "DamageDealtScaled", "Basic", out double basic))
        {
            veterancyModification.DamageDealtScaled ??= new();
            veterancyModification.DamageDealtScaled.Basic = basic;
        }

        if (TryGetIndexedDouble(modificationData, "DamageDealtScaled", "Ability", out double ability))
        {
            veterancyModification.DamageDealtScaled ??= new();
            veterancyModification.DamageDealtScaled.Ability = ability;
        }

        if (TryGetIndexedDouble(modificationData, "DamageDealtScaled", "Splash", out double splash))
        {
            veterancyModification.DamageDealtScaled ??= new();
            veterancyModification.DamageDealtScaled.Splash = splash;
        }
    }

    private static void ParseDamageDealtFraction(StormXmlArray modificationData, VeterancyModification veterancyModification)
    {
        if (TryGetIndexedDouble(modificationData, "DamageDealtFraction", "Basic", out double basic))
        {
            veterancyModification.DamageDealtFraction ??= new();
            veterancyModification.DamageDealtFraction.Basic = basic;
        }

        if (TryGetIndexedDouble(modificationData, "DamageDealtFraction", "Ability", out double ability))
        {
            veterancyModification.DamageDealtFraction ??= new();
            veterancyModification.DamageDealtFraction.Ability = ability;
        }

        if (TryGetIndexedDouble(modificationData, "DamageDealtFraction", "Splash", out double splash))
        {
            veterancyModification.DamageDealtFraction ??= new();
            veterancyModification.DamageDealtFraction.Splash = splash;
        }
    }

    private static void ParseVitalMaxArray(StormXmlArray modificationData, VeterancyModification veterancyModification)
    {
        if (TryGetIndexedDouble(modificationData, "VitalMaxArray", "Life", out double life))
        {
            veterancyModification.VitalMaxValue ??= new();
            veterancyModification.VitalMaxValue.Life = life;
        }

        if (TryGetIndexedDouble(modificationData, "VitalMaxArray", "Energy", out double energy))
        {
            veterancyModification.VitalMaxValue ??= new();
            veterancyModification.VitalMaxValue.Energy = energy;
        }

        if (TryGetIndexedDouble(modificationData, "VitalMaxArray", "Shields", out double shield))
        {
            veterancyModification.VitalMaxValue ??= new();
            veterancyModification.VitalMaxValue.Shield = shield;
        }
    }

    private static void ParseVitalMaxFractionArray(StormXmlArray modificationData, VeterancyModification veterancyModification)
    {
        if (TryGetIndexedDouble(modificationData, "VitalMaxFractionArray", "Life", out double life))
        {
            veterancyModification.VitalMaxFraction ??= new();
            veterancyModification.VitalMaxFraction.Life = life;
        }

        if (TryGetIndexedDouble(modificationData, "VitalMaxFractionArray", "Energy", out double energy))
        {
            veterancyModification.VitalMaxFraction ??= new();
            veterancyModification.VitalMaxFraction.Energy = energy;
        }

        if (TryGetIndexedDouble(modificationData, "VitalMaxFractionArray", "Shields", out double shield))
        {
            veterancyModification.VitalMaxFraction ??= new();
            veterancyModification.VitalMaxFraction.Shield = shield;
        }
    }

    private static void ParseVitalRegenArray(StormXmlArray modificationData, VeterancyModification veterancyModification)
    {
        if (TryGetIndexedDouble(modificationData, "VitalRegenArray", "Life", out double life))
        {
            veterancyModification.VitalRegeneration ??= new();
            veterancyModification.VitalRegeneration.Life = life;
        }

        if (TryGetIndexedDouble(modificationData, "VitalRegenArray", "Energy", out double energy))
        {
            veterancyModification.VitalRegeneration ??= new();
            veterancyModification.VitalRegeneration.Energy = energy;
        }

        if (TryGetIndexedDouble(modificationData, "VitalRegenArray", "Shields", out double shield))
        {
            veterancyModification.VitalRegeneration ??= new();
            veterancyModification.VitalRegeneration.Shield = shield;
        }
    }

    private static void ParseVitalRegenFractionArray(StormXmlArray modificationData, VeterancyModification veterancyModification)
    {
        if (TryGetIndexedDouble(modificationData, "VitalRegenFractionArray", "Life", out double life))
        {
            veterancyModification.VitalRegenerationFraction ??= new();
            veterancyModification.VitalRegenerationFraction.Life = life;
        }

        if (TryGetIndexedDouble(modificationData, "VitalRegenFractionArray", "Energy", out double energy))
        {
            veterancyModification.VitalRegenerationFraction ??= new();
            veterancyModification.VitalRegenerationFraction.Energy = energy;
        }

        if (TryGetIndexedDouble(modificationData, "VitalRegenFractionArray", "Shields", out double shield))
        {
            veterancyModification.VitalRegenerationFraction ??= new();
            veterancyModification.VitalRegenerationFraction.Shield = shield;
        }
    }
}
