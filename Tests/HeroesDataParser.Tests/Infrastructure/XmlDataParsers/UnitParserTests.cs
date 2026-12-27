namespace HeroesDataParser.Infrastructure.XmlDataParsers.Tests;

[TestClass]
public class UnitParserTests
{
    private readonly ILogger<UnitParser> _logger;
    private readonly ILogger<GameStringTextService> _tooltipLogger;
    private readonly IOptions<RootOptions> _options;
    private readonly IHeroesStormLoaderService _heroesStormLoaderService;
    private readonly IAbilityParser _abilityParser;
    private readonly IGameStringTextService _gameStringTextService;

    private readonly HeroesLoader _heroesStormLoader;

    public UnitParserTests()
    {
        _logger = Substitute.For<ILogger<UnitParser>>();
        _tooltipLogger = Substitute.For<ILogger<GameStringTextService>>();
        _options = Substitute.For<IOptions<RootOptions>>();
        _heroesStormLoaderService = Substitute.For<IHeroesStormLoaderService>();
        _abilityParser = Substitute.For<IAbilityParser>();
        _gameStringTextService = Substitute.For<IGameStringTextService>();

        _heroesStormLoader = TestHeroesStormLoader.GetArrangedHeroesStormLoader();
        _heroesStormLoaderService.HeroesLoader.Returns(_heroesStormLoader);
        _options.Value.Returns(new RootOptions()
        {
            GameStringText = new GameStringTextOptions()
            {
                Type = GameStringTextType.RawText,
            },
        });

        // allow the real instance
        _gameStringTextService = new GameStringTextService(_tooltipLogger, _options, _heroesStormLoaderService);
    }

    [TestMethod]
    public void Parse_HeroAbathur_ReturnsData()
    {
        // arrange
        string unitId = "HeroAbathur";

        UnitParser unitParser = new(_logger, _options, _heroesStormLoaderService, _abilityParser, _gameStringTextService);

        Ability abathurUltimateEvolutionAbility = new()
        {
            AbilityElementId = "AbathurUltimateEvolution",
            ButtonElementId = "AbathurUltimateEvolution",
            AbilityType = AbilityType.Heroic,
            TooltipAppendersTalentElementIds =
            {
                "AbathurVolatileMutation",
                "AbathurHasVolatileMutation",
            },
        };

        Ability abathurSymbioteAbility = new()
        {
            AbilityElementId = "AbathurSymbiote",
            ButtonElementId = "AbathurSymbiote",
            AbilityType = AbilityType.Q,
            TooltipAppendersTalentElementIds =
            {
                "AbathurMasteryPressurizedGlands",
            },
        };

        _abilityParser.GetAbility(Arg.Is<StormXmlMember>(x => StormXmlTestHelper.IsMemberAt(x, _heroesStormLoader, "Unit", unitId, "CardLayouts[0].LayoutButtons[24]"))).Returns(abathurUltimateEvolutionAbility);
        _abilityParser.GetAbility(Arg.Is<StormXmlMember>(x => StormXmlTestHelper.IsMemberAt(x, _heroesStormLoader, "Unit", unitId, "CardLayouts[0].LayoutButtons[27]"))).Returns(abathurSymbioteAbility);

        // act
        Unit? unit = unitParser.Parse(unitId);

        // assert
        unit.Should().NotBeNull();
        unit.Id.Should().Be("HeroAbathur");
        unit.Name!.RawText.Should().Be("Abathur");
        unit.Description.Should().BeNull();
        unit.Gender.Should().Be(Gender.Neutral);
        unit.DamageType.Should().BeNull();
        unit.Radius.Should().Be(0.75);
        unit.InnerRadius.Should().Be(0.75);
        unit.Sight.Should().Be(12);
        unit.Speed.Should().Be(4.8398);
        unit.KillXP.Should().BeNull();
        unit.Attributes.Should().ContainSingle().And
            .Contain("Heroic");
        unit.ScalingLinkIds.Should().ContainSingle().And
            .Contain("HeroDummyVeterancy");
        unit.Life.LifeMax.Should().Be(685);
        unit.Life.LifeMaxScaling.Should().Be(0.04);
        unit.Life.LifeMaxFormula.Should().Be("scaled(685,0.0400390625)");
        unit.Life.LifeRegenerationRate.Should().Be(1.4257);
        unit.Life.LifeRegenerationRateScaling.Should().Be(0.04);
        unit.Life.LifeRegenerationRateFormula.Should().Be("scaledRegen(0.089111328125,0.0400390625)*16"); // 1.4257 is stored as 5840/4096, per game loop 365/4096
        unit.Life.LifeType!.RawText.Should().Be("Health");
        unit.Energy.EnergyMax.Should().Be(0);
        unit.Energy.EnergyRegenerationRate.Should().Be(0);
        unit.Energy.EnergyType.Should().BeNull();
        unit.Shield.ShieldMax.Should().Be(0);
        unit.Shield.ShieldMaxScaling.Should().Be(0);
        unit.Shield.ShieldMaxFormula.Should().BeNull();
        unit.Shield.ShieldRegenerationRate.Should().Be(0);
        unit.Shield.ShieldRegenerationRateScaling.Should().Be(0);
        unit.Shield.ShieldRegenerationRateFormula.Should().BeNull();
        unit.Shield.ShieldType!.RawText.Should().Be("Shields");
        unit.Armor.Should().BeEmpty();
        unit.UnitPortraits.MiniMapIcon.Should().Be("storm_ui_minimapicon_heros_infestor.png");
        unit.UnitPortraits.MiniMapIconPath!.FilePath.Should().StartWith("Assets").And.EndWith("storm_ui_minimapicon_heros_infestor.dds");
        unit.UnitPortraits.TargetInfoPanel.Should().Be("storm_ui_ingame_partyframe_abathur.png");
        unit.UnitPortraits.TargetInfoPanelPath!.FilePath.Should().StartWith("Assets").And.EndWith("storm_ui_ingame_partyframe_Abathur.dds");
        unit.SummonedUnitIds.Should().BeEmpty();
        unit.Weapons.Should().ContainSingle();
        unit.AbilitiesByTooltipTalentElementId.Should().HaveCount(3);
        AssertionExtensions.Should(unit.GetTooltipAbilityLinkIdsByTalentElementId("AbathurVolatileMutation")).ContainSingle().And
            .Contain(new AbilityLinkId("AbathurUltimateEvolution", "AbathurUltimateEvolution", AbilityType.Heroic));

        UnitWeapon abathurWeapon1 = unit.Weapons.First();
        abathurWeapon1.IsDisabled.Should().BeFalse();
        abathurWeapon1.MinimumRange.Should().Be(0);
        abathurWeapon1.Range.Should().Be(1);
        abathurWeapon1.Period.Should().Be(0.7);
        abathurWeapon1.NameId.Should().Be("HeroAbathur");
        abathurWeapon1.Damage.Should().Be(26);
        abathurWeapon1.DamageScaling.Should().Be(0.04);
        abathurWeapon1.DamageFormula.Should().Be("scaled(26,0.0400390625)");
        abathurWeapon1.AttacksPerSecond.Should().BeApproximately(1.429, 3);

        // we are not mocking all the ability returns
        _abilityParser.Received(30).GetAbility(Arg.Any<StormXmlMember>());
        _abilityParser.Received(24).GetAbility(Arg.Any<string>());
    }

    [TestMethod]
    public void Parse_HeroFenix_ReturnsData()
    {
        // arrange
        string unitId = "HeroFenix";

        UnitParser unitParser = new(_logger, _options, _heroesStormLoaderService, _abilityParser, _gameStringTextService);

        // act
        Unit? unit = unitParser.Parse(unitId);

        // assert
        unit.Should().NotBeNull();
        unit.Id.Should().Be("HeroFenix");
        unit.Shield.ShieldMax.Should().Be(760);
        unit.Shield.ShieldRegenerationRate.Should().Be(76);
        unit.Shield.ShieldRegenerationDelay.Should().Be(5);
        unit.Shield.ShieldType!.RawText.Should().Be("Shields");
        unit.UnitPortraits.TargetInfoPanel.Should().Be("storm_ui_ingame_partyframe_fenix.png"); // from an Image with an index
    }

    [TestMethod]
    [DataRow("HeroDiablo", 2825, 5.8853, "scaled(2825,0.0400390625)", "scaledRegen(0.36767578125,0.0400390625)*16")] // regen 24106/4096 per second, per game loop 1506/4096 rounding down
    [DataRow("HeroTinker", 2375, 4.94, "scaled(2375,0.0400390625)", "scaledRegen(0.30859375,0.0400390625)*16")] // regen 20234/4096 per second, per game loop 1264/4096 rounding down
    public void Parse_HeroLifeRegenScales_ReturnsFormulaOfTheStoredRatePerGameLoop(string unitId, double lifeMax, double lifeRegen, string lifeMaxFormula, string lifeRegenFormula)
    {
        // arrange
        UnitParser unitParser = new(_logger, _options, _heroesStormLoaderService, _abilityParser, _gameStringTextService);

        // act
        Unit? unit = unitParser.Parse(unitId);

        // assert
        unit.Should().NotBeNull();
        unit.Life.LifeMax.Should().Be(lifeMax);
        unit.Life.LifeMaxScaling.Should().Be(0.04);
        unit.Life.LifeMaxFormula.Should().Be(lifeMaxFormula);
        unit.Life.LifeRegenerationRate.Should().Be(lifeRegen);
        unit.Life.LifeRegenerationRateScaling.Should().Be(0.04);
        unit.Life.LifeRegenerationRateFormula.Should().Be(lifeRegenFormula);
    }

    [TestMethod]
    public void Parse_GroupIconHasMultipleImages_ReturnsLastImageThatIsSet()
    {
        // arrange - the images are the clone's own icon, an empty one, then the hero's portrait
        string unitId = "SamuroMirrorImage";

        UnitParser unitParser = new(_logger, _options, _heroesStormLoaderService, _abilityParser, _gameStringTextService);

        // act
        Unit? unit = unitParser.Parse(unitId);

        // assert
        unit.Should().NotBeNull();
        unit.UnitPortraits.TargetInfoPanel.Should().Be("storm_ui_ingame_partyframe_samuro.png");
    }

    [TestMethod]
    public void Parse_ArmorSetHasMultipleDamageTypes_ReturnsAllDamageTypes()
    {
        // arrange - like Alterac Pass' ReaverMinion, which has all the damage types in each armor set
        string unitId = "ArmorUnit";

        LoadArmorUnit(
            unitId,
            """
            <ArmorSet index="Structure">
              <ArmorMitigationTable index="Splash" value="75" />
              <ArmorMitigationTable index="Basic" value="50" />
              <ArmorMitigationTable index="Ability" value="25" />
            </ArmorSet>
            """);

        UnitParser unitParser = new(_logger, _options, _heroesStormLoaderService, _abilityParser, _gameStringTextService);

        // act
        Unit? unit = unitParser.Parse(unitId);

        // assert
        unit.Should().NotBeNull();
        unit.Armor.Should().ContainSingle();
        unit.Armor[ArmorSet.Structure].BasicArmor.Should().Be(50);
        unit.Armor[ArmorSet.Structure].AbilityArmor.Should().Be(25);
        unit.Armor[ArmorSet.Structure].SplashArmor.Should().Be(75);
    }

    [TestMethod]
    public void Parse_MultipleArmorSets_ReturnsArmorOfEachArmorSet()
    {
        // arrange
        string unitId = "ArmorUnit";

        LoadArmorUnit(
            unitId,
            """
            <ArmorSet index="Structure">
              <ArmorMitigationTable index="Splash" value="75" />
              <ArmorMitigationTable index="Basic" value="70" />
              <ArmorMitigationTable index="Ability" value="65" />
            </ArmorSet>
            """,
            """
            <ArmorSet index="Minion">
              <ArmorMitigationTable index="Basic" value="-50" />
              <ArmorMitigationTable index="Ability" value="20" />
            </ArmorSet>
            """,
            """
            <ArmorSet index="Hero">
              <ArmorMitigationTable index="Basic" value="10" />
            </ArmorSet>
            """,
            """
            <ArmorSet index="Merc" />
            """);

        UnitParser unitParser = new(_logger, _options, _heroesStormLoaderService, _abilityParser, _gameStringTextService);

        // act
        Unit? unit = unitParser.Parse(unitId);

        // assert
        unit.Should().NotBeNull();
        unit.Armor.Keys.Should().BeEquivalentTo([ArmorSet.Hero, ArmorSet.Structure, ArmorSet.Minion]); // Merc has no damage types
        unit.Armor[ArmorSet.Structure].BasicArmor.Should().Be(70);
        unit.Armor[ArmorSet.Structure].AbilityArmor.Should().Be(65);
        unit.Armor[ArmorSet.Structure].SplashArmor.Should().Be(75);
        unit.Armor[ArmorSet.Minion].BasicArmor.Should().Be(-50);
        unit.Armor[ArmorSet.Minion].AbilityArmor.Should().Be(20);
        unit.Armor[ArmorSet.Minion].SplashArmor.Should().Be(0);
        unit.Armor[ArmorSet.Hero].BasicArmor.Should().Be(10);
        unit.Armor[ArmorSet.Hero].AbilityArmor.Should().Be(0);
        unit.Armor[ArmorSet.Hero].SplashArmor.Should().Be(0);
    }

    [TestMethod]
    public void Parse_ArmorSetIsNotKnown_ReturnsArmorAsUnknown()
    {
        // arrange
        string unitId = "ArmorUnit";

        LoadArmorUnit(
            unitId,
            """
            <ArmorSet index="NewArmorSet">
              <ArmorMitigationTable index="Basic" value="50" />
              <ArmorMitigationTable index="Ability" value="25" />
            </ArmorSet>
            """);

        UnitParser unitParser = new(_logger, _options, _heroesStormLoaderService, _abilityParser, _gameStringTextService);

        // act
        Unit? unit = unitParser.Parse(unitId);

        // assert
        unit.Should().NotBeNull();
        unit.Armor.Should().ContainSingle();
        unit.Armor[ArmorSet.Unknown].BasicArmor.Should().Be(50);
        unit.Armor[ArmorSet.Unknown].AbilityArmor.Should().Be(25);
    }

    [TestMethod]
    public void Parse_AbathurSymbiote_ReturnsData()
    {
        // arrange
        string unitId = "AbathurSymbiote";

        UnitParser unitParser = new(_logger, _options, _heroesStormLoaderService, _abilityParser, _gameStringTextService);

        // act
        Unit? unit = unitParser.Parse(unitId);

        // assert
        unit.Should().NotBeNull();
        unit.Id.Should().Be("AbathurSymbiote");
        unit.Name!.RawText.Should().Be("Symbiote");
        unit.Description!.RawText.Should().Be("Spawn and attach a Symbiote...");
        unit.Attributes.Should().HaveCount(6);

        _abilityParser.Received(10).GetAbility(Arg.Any<StormXmlMember>());
        _abilityParser.Received(7).GetAbility(Arg.Any<string>());
    }

    [TestMethod]
    public void Parse_AbathurEvolveMonstrosityActiveSymbioteCommand_ReturnAsSubAbility()
    {
        // arrange
        string unitId = "HeroAbathur";

        UnitParser unitParser = new(_logger, _options, _heroesStormLoaderService, _abilityParser, _gameStringTextService);

        _abilityParser.GetAbility(Arg.Is<StormXmlMember>(x => StormXmlTestHelper.IsMemberAt(x, _heroesStormLoader, "Unit", unitId, "CardLayouts[0].LayoutButtons[25]"))).Returns(new Ability()
        {
            AbilityElementId = "AbathurEvolveMonstrosityActiveSymbiote",
            ButtonElementId = "EvolveMonstrosityActiveHotbar",
            AbilityType = AbilityType.Heroic,
            ParentAbilityElementIds = ["AbathurEvolveMonstrosity"],
        });
        _abilityParser.GetAbility(Arg.Is<StormXmlMember>(x => StormXmlTestHelper.IsMemberAt(x, _heroesStormLoader, "Unit", unitId, "CardLayouts[0].LayoutButtons[26]"))).Returns(new Ability()
        {
            AbilityElementId = "AbathurEvolveMonstrosity",
            ButtonElementId = "AbathurEvolveMonstrosityHotbar",
            AbilityType = AbilityType.Heroic,
            SummonedUnitIds = { "AbathurEvolveMonstrosity" },
        });

        // act
        Unit? unit = unitParser.Parse(unitId);

        // assert
        unit.Should().NotBeNull();
        unit.SubAbilities.Should().ContainSingle();
        unit.SubAbilities.Should().ContainKey(new AbilityLinkId("AbathurEvolveMonstrosity", "AbathurEvolveMonstrosityHotbar", AbilityType.Heroic));
        unit.SummonedUnitIds.Should().ContainInConsecutiveOrder("AbathurEvolveMonstrosity");
    }

    [TestMethod]
    public void Parse_AlarakDeadlyChargeExecute2ndHeroic_ReturnAsSubAbility()
    {
        // arrange
        string unitId = "HeroAlarak";

        UnitParser unitParser = new(_logger, _options, _heroesStormLoaderService, _abilityParser, _gameStringTextService);

        _abilityParser.GetAbility(Arg.Is<StormXmlMember>(x => StormXmlTestHelper.IsMemberAt(x, _heroesStormLoader, "Unit", unitId, "CardLayouts[0].LayoutButtons[32]"))).Returns(new Ability()
        {
            AbilityElementId = "AlarakDeadlyChargeExecute2ndHeroic",
            ButtonElementId = "AlarakUnleashDeadlyCharge",
            AbilityType = AbilityType.Trait,
            Tier = AbilityTier.Trait,
            ParentAbilityElementIds = ["AlarakDeadlyChargeActivate2ndHeroic"],
        });
        _abilityParser.GetAbility(Arg.Is<StormXmlMember>(x => StormXmlTestHelper.IsMemberAt(x, _heroesStormLoader, "Unit", unitId, "CardLayouts[0].LayoutButtons[33]"))).Returns(new Ability()
        {
            AbilityElementId = "AlarakDeadlyChargeActivate2ndHeroic",
            ButtonElementId = "AlarakDeadlyCharge2ndHeroicSadism",
            AbilityType = AbilityType.Trait,
            Tier = AbilityTier.Trait,
            ParentTalentElementIds = ["AlarakDeadlyChargeSecondHeroic"],
        });

        // act
        Unit? unit = unitParser.Parse(unitId);

        // assert
        unit.Should().NotBeNull();
        unit.Abilities.Should().BeEmpty();
        unit.SubAbilities.Should().BeEmpty();
    }

    [TestMethod]
    public void Parse_DisallowHiddenAbilities_GetAbilityIsntReceived()
    {
        // arrange
        string unitId = "HeroAmazon";

        UnitParser unitParser = new(_logger, _options, _heroesStormLoaderService, _abilityParser, _gameStringTextService)
        {
            AllowHiddenAbilities = false,
        };

        // act
        Unit? unit = unitParser.Parse(unitId);

        // assert
        unit.Should().NotBeNull();
        _abilityParser.DidNotReceive().GetAbility(Arg.Any<string>());
    }

    [TestMethod]
    [DataRow(true, 4)]
    [DataRow(false, 0)]
    public void Parse_SpecialAbilities_AbilitiesAdded(bool allow, int count)
    {
        // arrange
        string unitId = "HeroAmazon";

        UnitParser unitParser = new(_logger, _options, _heroesStormLoaderService, _abilityParser, _gameStringTextService)
        {
            AllowSpecialAbilities = allow,
        };

        _abilityParser.GetAbility(Arg.Is<StormXmlMember>(x => StormXmlTestHelper.IsMemberAt(x, _heroesStormLoader, "Unit", unitId, "CardLayouts[0].LayoutButtons[13]"))).Returns(new Ability()
        {
            AbilityElementId = "stop",
            ButtonElementId = "Tease",
            AbilityType = AbilityType.Taunt,
            Tier = AbilityTier.Taunt,
        });
        _abilityParser.GetAbility(Arg.Is<StormXmlMember>(x => StormXmlTestHelper.IsMemberAt(x, _heroesStormLoader, "Unit", unitId, "CardLayouts[0].LayoutButtons[14]"))).Returns(new Ability()
        {
            AbilityElementId = "stop",
            ButtonElementId = "Dance",
            AbilityType = AbilityType.Dance,
            Tier = AbilityTier.Dance,
        });
        _abilityParser.GetAbility(Arg.Is<StormXmlMember>(x => StormXmlTestHelper.IsMemberAt(x, _heroesStormLoader, "Unit", unitId, "CardLayouts[0].LayoutButtons[20]"))).Returns(new Ability()
        {
            AbilityElementId = "LootSpray",
            ButtonElementId = "LootSpray",
            AbilityType = AbilityType.Spray,
            Tier = AbilityTier.Spray,
        });
        _abilityParser.GetAbility(Arg.Is<StormXmlMember>(x => StormXmlTestHelper.IsMemberAt(x, _heroesStormLoader, "Unit", unitId, "CardLayouts[0].LayoutButtons[21]"))).Returns(new Ability()
        {
            AbilityElementId = "LootYellVoiceLine",
            ButtonElementId = "LootYellVoiceLine",
            AbilityType = AbilityType.Voice,
            Tier = AbilityTier.Voice,
        });

        // act
        Unit? unit = unitParser.Parse(unitId);

        // assert
        unit.Should().NotBeNull();
        unit.Abilities.Should().HaveCount(count);
    }

    [TestMethod]
    [DataRow(true, 1)]
    [DataRow(false, 0)]
    public void Parse_AbilityHiddenCommand_GetAbility(bool allow, int count)
    {
        // arrange
        string unitId = "HeroHpTESTHero";

        UnitParser unitParser = new(_logger, _options, _heroesStormLoaderService, _abilityParser, _gameStringTextService)
        {
            AllowHiddenAbilities = allow,
        };

        _abilityParser.GetAbility(Arg.Is<StormXmlMember>(x => StormXmlTestHelper.IsMemberAt(x, _heroesStormLoader, "Unit", unitId, "CardLayouts[0].LayoutButtons[0]"))).Returns(new Ability()
        {
            AbilityElementId = "Test",
            ButtonElementId = "Test",
            AbilityType = AbilityType.Hidden,
            Tier = AbilityTier.Hidden,
        });

        // act
        Unit? unit = unitParser.Parse(unitId);

        // assert
        unit.Should().NotBeNull();
        _abilityParser.Received().GetAbility(Arg.Any<StormXmlMember>());
        unit.Abilities.Should().HaveCount(count);
    }

    [TestMethod]
    public void Parse_ChoWeapons_ReturnsWeapons()
    {
        // arrange
        string unitId = "HeroCho";

        UnitParser unitParser = new(_logger, _options, _heroesStormLoaderService, _abilityParser, _gameStringTextService);

        // act
        Unit? unit = unitParser.Parse(unitId);

        // assert
        unit.Should().NotBeNull();
        UnitWeapon choWeapon1 = unit.Weapons.ToList()[0];
        choWeapon1.IsDisabled.Should().BeFalse();
        choWeapon1.MinimumRange.Should().Be(0);
        choWeapon1.Range.Should().Be(1);
        choWeapon1.Period.Should().Be(1.1);

        UnitWeapon choWeapon2 = unit.Weapons.ToList()[1];
        choWeapon2.IsDisabled.Should().BeFalse();
        choWeapon2.MinimumRange.Should().Be(1);
        choWeapon2.Range.Should().Be(2);
        choWeapon2.Period.Should().Be(1.1);

        UnitWeapon choWeapon3 = unit.Weapons.ToList()[2];
        choWeapon3.IsDisabled.Should().BeTrue();
        choWeapon3.MinimumRange.Should().Be(2);
        choWeapon3.Range.Should().Be(5);
        choWeapon3.Period.Should().Be(1.1);
    }

    [TestMethod]
    public void Parse_TracerWeapons_ReturnsWeapons()
    {
        // arrange
        string unitId = "HeroTracer";

        UnitParser unitParser = new(_logger, _options, _heroesStormLoaderService, _abilityParser, _gameStringTextService);

        // act
        Unit? unit = unitParser.Parse(unitId);

        // assert
        unit.Should().NotBeNull();
        UnitWeapon weapon1 = unit.Weapons.ToList()[0];
        weapon1.IsDisabled.Should().BeFalse();
        weapon1.MinimumRange.Should().Be(0);
        weapon1.Range.Should().Be(5);
        weapon1.Period.Should().Be(0.125);
        weapon1.VitalCost[VitalType.Energy].Should().Be(2);
    }

    [TestMethod]
    public void Parse_DeathwingBehaviorAbility_ReturnsBehaviorAbility()
    {
        // arrange
        string unitId = "HeroDeathwing";

        UnitParser unitParser = new(_logger, _options, _heroesStormLoaderService, _abilityParser, _gameStringTextService);

        _abilityParser.GetBehaviorAbility(Arg.Is<StormXmlMember>(x => StormXmlTestHelper.IsMemberAt(x, _heroesStormLoader, "Behavior", "DeathwingFormSwitchAbility", "Buttons[0]"))).Returns(new Ability()
        {
            AbilityElementId = "Test",
            ButtonElementId = "Test",
            AbilityType = AbilityType.Active,
            Tier = AbilityTier.Activable,
        });

        // act
        Unit? unit = unitParser.Parse(unitId);

        // assert
        unit.Should().NotBeNull();
        unit.Abilities.Should().ContainSingle();
        unit.Abilities[AbilityTier.Activable].Should().ContainSingle();
        unit.Abilities[AbilityTier.Activable][0].AbilityElementId.Should().Be("Test");
    }

    [TestMethod]
    public void Parse_AbilityIsChildToBehaviorAbility_ReturnsAbilityAsSubAbility()
    {
        // arrange
        string unitId = "HeroDeathwing";

        UnitParser unitParser = new(_logger, _options, _heroesStormLoaderService, _abilityParser, _gameStringTextService);

        Ability deathwingLavaBurstAbility = new()
        {
            AbilityElementId = "DeathwingLavaBurst",
            ButtonElementId = "DeathwingLavaBurst",
            AbilityType = AbilityType.W,
            Tier = AbilityTier.Basic,
            ParentAbilityElementIds = ["DeathwingFormSwitch"],
            TooltipAppendersTalentElementIds =
            {
                "DeathwingHasDragonSoulTalent",
            },
        };

        _abilityParser.GetBehaviorAbility(Arg.Is<StormXmlMember>(x => StormXmlTestHelper.IsMemberAt(x, _heroesStormLoader, "Behavior", "DeathwingFormSwitchAbility", "Buttons[0]"))).Returns(new Ability()
        {
            AbilityElementId = "DeathwingFormSwitch",
            ButtonElementId = "DeathwingFormSwitch",
            AbilityType = AbilityType.Active,
            Tier = AbilityTier.Activable,
        });

        _abilityParser.GetAbility(Arg.Is<StormXmlMember>(x => StormXmlTestHelper.IsMemberAt(x, _heroesStormLoader, "Unit", unitId, "CardLayouts[0].LayoutButtons[29]"))).Returns(deathwingLavaBurstAbility);

        // act
        Unit? unit = unitParser.Parse(unitId);

        // assert
        unit.Should().NotBeNull();
        unit.Abilities.Should().ContainSingle();
        unit.Abilities[AbilityTier.Activable].Should().ContainSingle();
        unit.Abilities[AbilityTier.Activable][0].AbilityElementId.Should().Be("DeathwingFormSwitch");
        unit.SubAbilities.Should().ContainKey(new AbilityLinkId("DeathwingFormSwitch", "DeathwingFormSwitch", AbilityType.Active));

        // we are not mocking all the ability returns
        _abilityParser.Received(35).GetAbility(Arg.Any<StormXmlMember>());
        _abilityParser.Received(30).GetAbility(Arg.Any<string>());
    }

    [TestMethod]
    public void Parse_TwoAbilitiesDiffByAbilCmdIndex_ReturnsAbilities()
    {
        // arrange
        string unitId = "HeroDVaMech";

        UnitParser unitParser = new(_logger, _options, _heroesStormLoaderService, _abilityParser, _gameStringTextService);

        Ability dVaMechBunnyHopHeroicOff = new()
        {
            AbilityElementId = "DVaMechBunnyHopHeroic",
            ButtonElementId = "DVaBunnyHopOff",
            AbilityType = AbilityType.Heroic,
            Tier = AbilityTier.Heroic,
            ParentAbilityElementIds = ["DVaMechBunnyHopHeroic"],
        };

        Ability dVaMechBunnyHopHeroicOn = new()
        {
            AbilityElementId = "DVaMechBunnyHopHeroic",
            ButtonElementId = "DVaBunnyHopOn",
            AbilityType = AbilityType.Heroic,
            Tier = AbilityTier.Heroic,
        };

        _abilityParser.GetAbility(Arg.Is<StormXmlMember>(x => StormXmlTestHelper.IsMemberAt(x, _heroesStormLoader, "Unit", unitId, "CardLayouts[0].LayoutButtons[23]"))).Returns(dVaMechBunnyHopHeroicOff);
        _abilityParser.GetAbility(Arg.Is<StormXmlMember>(x => StormXmlTestHelper.IsMemberAt(x, _heroesStormLoader, "Unit", unitId, "CardLayouts[0].LayoutButtons[24]"))).Returns(dVaMechBunnyHopHeroicOn);

        // act
        Unit? unit = unitParser.Parse(unitId);

        // assert
        unit.Should().NotBeNull();
        unit.Abilities[AbilityTier.Heroic][0].ButtonElementId.Should().Be("DVaBunnyHopOn");
        unit.SubAbilities[new AbilityLinkId("DVaMechBunnyHopHeroic", "DVaBunnyHopOn", AbilityType.Heroic)][AbilityTier.Heroic][0].ButtonElementId.Should().Be("DVaBunnyHopOff");
    }

    [TestMethod]
    public void Parse_NonPassiveAbilityChildToPassiveAbility_ReturnsAbilities()
    {
        // arrange
        string unitId = "HeroFenix";

        UnitParser unitParser = new(_logger, _options, _heroesStormLoaderService, _abilityParser, _gameStringTextService);

        Ability fenixShieldCapacitorPassiveAbility = new()
        {
            AbilityElementId = AbilityTalentParserBase.PassiveAbilityElementId,
            ButtonElementId = "FenixShieldCapacitor",
            AbilityType = AbilityType.Trait,
            Tier = AbilityTier.Trait,
        };

        Ability fenixShieldCapacitorVisualAbility = new()
        {
            AbilityElementId = "FenixShieldCapacitorVisual",
            ButtonElementId = "FenixShieldCapacitor",
            AbilityType = AbilityType.Trait,
            Tier = AbilityTier.Trait,
            ParentAbilityLinkIds = [new AbilityLinkId(AbilityTalentParserBase.PassiveAbilityElementId, "FenixShieldCapacitor", AbilityType.Trait)],
        };

        _abilityParser.GetAbility(Arg.Is<StormXmlMember>(x => StormXmlTestHelper.IsMemberAt(x, _heroesStormLoader, "Unit", unitId, "CardLayouts[0].LayoutButtons[32]"))).Returns(fenixShieldCapacitorPassiveAbility);
        _abilityParser.GetAbility(Arg.Is<StormXmlMember>(x => StormXmlTestHelper.IsMemberAt(x, _heroesStormLoader, "Unit", unitId, "CardLayouts[0].LayoutButtons[33]"))).Returns(fenixShieldCapacitorVisualAbility);

        // act
        Unit? unit = unitParser.Parse(unitId);

        // assert
        unit.Should().NotBeNull();
        unit.Abilities[AbilityTier.Trait][0].LinkId.ToString().Should().Be(":PASSIVE:|FenixShieldCapacitor|Trait");
        unit.SubAbilities[new AbilityLinkId(":PASSIVE:", "FenixShieldCapacitor", AbilityType.Trait)][AbilityTier.Trait][0].LinkId.ToString().Should().Be("FenixShieldCapacitorVisual|FenixShieldCapacitor|Trait");
    }

    [TestMethod]
    public void Parse_BehaviorAbilities_ReturnsBehaviorAbilities()
    {
        // arrange
        string unitId = "HeroNecromancer";

        UnitParser unitParser = new(_logger, _options, _heroesStormLoaderService, _abilityParser, _gameStringTextService);

        Ability necromancerBoneArmorBehaviorAbility = new()
        {
            AbilityElementId = "NecromancerBoneArmor",
            ButtonElementId = "NecromancerBoneArmor",
            AbilityType = AbilityType.Active,
            Tier = AbilityTier.Activable,
        };

        Ability necromancerBoneArmorAbilBacklashBehaviorAbility = new()
        {
            AbilityElementId = "NecromancerBoneArmor",
            ButtonElementId = "NecromancerBoneArmorAbilBacklash",
            AbilityType = AbilityType.Active,
            Tier = AbilityTier.Activable,
        };

        Ability necromancerBoneArmorAbilShacklerAbility = new()
        {
            AbilityElementId = "NecromancerBoneArmor",
            ButtonElementId = "NecromancerBoneArmorAbilShackler",
            AbilityType = AbilityType.Active,
            Tier = AbilityTier.Activable,
        };

        _abilityParser.GetBehaviorAbility(Arg.Is<StormXmlMember>(x => StormXmlTestHelper.IsMemberAt(x, _heroesStormLoader, "Behavior", "NecromancerBoneArmor", "Buttons[0]"))).Returns(necromancerBoneArmorBehaviorAbility);
        _abilityParser.GetBehaviorAbility(Arg.Is<StormXmlMember>(x => StormXmlTestHelper.IsMemberAt(x, _heroesStormLoader, "Behavior", "NecromancerBoneArmor", "Buttons[1]"))).Returns(necromancerBoneArmorAbilBacklashBehaviorAbility);
        _abilityParser.GetBehaviorAbility(Arg.Is<StormXmlMember>(x => StormXmlTestHelper.IsMemberAt(x, _heroesStormLoader, "Behavior", "NecromancerBoneArmor", "Buttons[2]"))).Returns(necromancerBoneArmorAbilShacklerAbility);

        // act
        Unit? unit = unitParser.Parse(unitId);

        // assert
        unit.Should().NotBeNull();
        unit.Abilities[AbilityTier.Activable].Should().HaveCount(3);
        unit.Abilities[AbilityTier.Activable][0].LinkId.ToString().Should().Be("NecromancerBoneArmor|NecromancerBoneArmor|Active");
        unit.Abilities[AbilityTier.Activable][1].LinkId.ToString().Should().Be("NecromancerBoneArmor|NecromancerBoneArmorAbilBacklash|Active");
        unit.Abilities[AbilityTier.Activable][2].LinkId.ToString().Should().Be("NecromancerBoneArmor|NecromancerBoneArmorAbilShackler|Active");
    }

    [TestMethod]
    public void Parse_UnitButtonAbilities_ReturnsUnitButtonAbilities()
    {
        // arrange
        string unitId = "HeroSamuro";

        UnitParser unitParser = new(_logger, _options, _heroesStormLoaderService, _abilityParser, _gameStringTextService);

        _abilityParser.GetUnitButtonAbility("SamuroSelectSamuroPrime").Returns(new Ability()
        {
            AbilityElementId = AbilityTalentParserBase.PassiveAbilityElementId,
            ButtonElementId = "SamuroSelectSamuroPrime",
            AbilityType = AbilityType.Active,
            Tier = AbilityTier.Activable,
        });
        _abilityParser.GetUnitButtonAbility("SamuroSelectAll").Returns(new Ability()
        {
            AbilityElementId = AbilityTalentParserBase.PassiveAbilityElementId,
            ButtonElementId = "SamuroSelectAll",
            AbilityType = AbilityType.Active,
            Tier = AbilityTier.Activable,
        });

        // act
        Unit? unit = unitParser.Parse(unitId);

        // assert
        unit.Should().NotBeNull();
        unit.Abilities[AbilityTier.Activable].Should().HaveCount(2);
        unit.Abilities[AbilityTier.Activable][0].LinkId.ToString().Should().Be(":PASSIVE:|SamuroSelectSamuroPrime|Active");
        unit.Abilities[AbilityTier.Activable][1].LinkId.ToString().Should().Be(":PASSIVE:|SamuroSelectAll|Active");
    }

    [TestMethod]
    public void Parse_TwoLayoutButtonsAreTheSameAbility_AddsAbilityOnce()
    {
        // arrange - like Chen's HearthstoneBrew, which is at LayoutButtons index 1 and is also an added LayoutButtons
        string unitId = "HeroAmazon";

        UnitParser unitParser = new(_logger, _options, _heroesStormLoaderService, _abilityParser, _gameStringTextService);

        _abilityParser.GetAbility(Arg.Is<StormXmlMember>(x => StormXmlTestHelper.IsMemberAt(x, _heroesStormLoader, "Unit", unitId, "CardLayouts[0].LayoutButtons[13]"))).Returns(CreateHearthstoneAbility());
        _abilityParser.GetAbility(Arg.Is<StormXmlMember>(x => StormXmlTestHelper.IsMemberAt(x, _heroesStormLoader, "Unit", unitId, "CardLayouts[0].LayoutButtons[14]"))).Returns(CreateHearthstoneAbility());

        // act
        Unit? unit = unitParser.Parse(unitId);

        // assert
        unit.Should().NotBeNull();
        unit.Abilities.Should().ContainSingle();
        unit.Abilities[AbilityTier.Hearth].Should().ContainSingle()
            .Which.LinkId.ToString().Should().Be("Hearthstone|HearthstoneBrew|B");
    }

    [TestMethod]
    public void Parse_TwoLayoutButtonsAreTheSameAbilityButDifferentButton_AddsBothAbilities()
    {
        // arrange
        string unitId = "HeroAmazon";

        UnitParser unitParser = new(_logger, _options, _heroesStormLoaderService, _abilityParser, _gameStringTextService);

        Ability hearthstoneNoMana = CreateHearthstoneAbility();
        hearthstoneNoMana.ButtonElementId = "HearthstoneNoMana";

        _abilityParser.GetAbility(Arg.Is<StormXmlMember>(x => StormXmlTestHelper.IsMemberAt(x, _heroesStormLoader, "Unit", unitId, "CardLayouts[0].LayoutButtons[13]"))).Returns(CreateHearthstoneAbility());
        _abilityParser.GetAbility(Arg.Is<StormXmlMember>(x => StormXmlTestHelper.IsMemberAt(x, _heroesStormLoader, "Unit", unitId, "CardLayouts[0].LayoutButtons[14]"))).Returns(hearthstoneNoMana);

        // act
        Unit? unit = unitParser.Parse(unitId);

        // assert
        unit.Should().NotBeNull();
        unit.Abilities[AbilityTier.Hearth].Select(x => x.LinkId.ToString()).Should()
            .Equal("Hearthstone|HearthstoneBrew|B", "Hearthstone|HearthstoneNoMana|B");
    }

    [TestMethod]
    public void Parse_TwoLayoutButtonsAreTheSameSubAbility_AddsSubAbilityOnce()
    {
        // arrange
        string unitId = "HeroDVaMech";

        UnitParser unitParser = new(_logger, _options, _heroesStormLoaderService, _abilityParser, _gameStringTextService);

        Ability dVaMechBunnyHopHeroicOn = new()
        {
            AbilityElementId = "DVaMechBunnyHopHeroic",
            ButtonElementId = "DVaBunnyHopOn",
            AbilityType = AbilityType.Heroic,
            Tier = AbilityTier.Heroic,
        };

        static Ability CreateBunnyHopOff() => new()
        {
            AbilityElementId = "DVaMechBunnyHopHeroic",
            ButtonElementId = "DVaBunnyHopOff",
            AbilityType = AbilityType.Heroic,
            Tier = AbilityTier.Heroic,
            ParentAbilityElementIds = ["DVaMechBunnyHopHeroic"],
        };

        _abilityParser.GetAbility(Arg.Is<StormXmlMember>(x => StormXmlTestHelper.IsMemberAt(x, _heroesStormLoader, "Unit", unitId, "CardLayouts[0].LayoutButtons[22]"))).Returns(CreateBunnyHopOff());
        _abilityParser.GetAbility(Arg.Is<StormXmlMember>(x => StormXmlTestHelper.IsMemberAt(x, _heroesStormLoader, "Unit", unitId, "CardLayouts[0].LayoutButtons[23]"))).Returns(CreateBunnyHopOff());
        _abilityParser.GetAbility(Arg.Is<StormXmlMember>(x => StormXmlTestHelper.IsMemberAt(x, _heroesStormLoader, "Unit", unitId, "CardLayouts[0].LayoutButtons[24]"))).Returns(dVaMechBunnyHopHeroicOn);

        // act
        Unit? unit = unitParser.Parse(unitId);

        // assert
        unit.Should().NotBeNull();
        unit.Abilities[AbilityTier.Heroic].Should().ContainSingle();
        unit.SubAbilities[new AbilityLinkId("DVaMechBunnyHopHeroic", "DVaBunnyHopOn", AbilityType.Heroic)][AbilityTier.Heroic].Should().ContainSingle()
            .Which.ButtonElementId.Should().Be("DVaBunnyHopOff");
    }

    [TestMethod]
    public void Parse_TwoBehaviorButtonsAreTheSameAbility_AddsAbilityOnce()
    {
        // arrange
        string unitId = "HeroNecromancer";

        UnitParser unitParser = new(_logger, _options, _heroesStormLoaderService, _abilityParser, _gameStringTextService);

        static Ability CreateBoneArmorAbility() => new()
        {
            AbilityElementId = "NecromancerBoneArmor",
            ButtonElementId = "NecromancerBoneArmor",
            AbilityType = AbilityType.Active,
            Tier = AbilityTier.Activable,
        };

        _abilityParser.GetBehaviorAbility(Arg.Is<StormXmlMember>(x => StormXmlTestHelper.IsMemberAt(x, _heroesStormLoader, "Behavior", "NecromancerBoneArmor", "Buttons[0]"))).Returns(CreateBoneArmorAbility());
        _abilityParser.GetBehaviorAbility(Arg.Is<StormXmlMember>(x => StormXmlTestHelper.IsMemberAt(x, _heroesStormLoader, "Behavior", "NecromancerBoneArmor", "Buttons[1]"))).Returns(CreateBoneArmorAbility());

        // act
        Unit? unit = unitParser.Parse(unitId);

        // assert
        unit.Should().NotBeNull();
        unit.Abilities[AbilityTier.Activable].Should().ContainSingle()
            .Which.LinkId.ToString().Should().Be("NecromancerBoneArmor|NecromancerBoneArmor|Active");
    }

    [TestMethod]
    public void Parse_TwoUnitButtonsAreTheSameAbility_AddsAbilityOnce()
    {
        // arrange
        string unitId = "HeroSamuro";

        UnitParser unitParser = new(_logger, _options, _heroesStormLoaderService, _abilityParser, _gameStringTextService);

        static Ability CreateSelectAllAbility() => new()
        {
            AbilityElementId = AbilityTalentParserBase.PassiveAbilityElementId,
            ButtonElementId = "SamuroSelectAll",
            AbilityType = AbilityType.Active,
            Tier = AbilityTier.Activable,
        };

        _abilityParser.GetUnitButtonAbility("SamuroSelectSamuroPrime").Returns(CreateSelectAllAbility());
        _abilityParser.GetUnitButtonAbility("SamuroSelectAll").Returns(CreateSelectAllAbility());

        // act
        Unit? unit = unitParser.Parse(unitId);

        // assert
        unit.Should().NotBeNull();
        unit.Abilities[AbilityTier.Activable].Should().ContainSingle()
            .Which.LinkId.ToString().Should().Be(":PASSIVE:|SamuroSelectAll|Active");
    }

    [TestMethod]
    public void Parse_UnitButtonAbilityIsTheSameAsLayoutButtonAbility_KeepsLayoutButtonAbility()
    {
        // arrange
        string unitId = "HeroSamuro";

        UnitParser unitParser = new(_logger, _options, _heroesStormLoaderService, _abilityParser, _gameStringTextService);

        Ability layoutButtonAbility = new()
        {
            AbilityElementId = AbilityTalentParserBase.PassiveAbilityElementId,
            ButtonElementId = "SamuroSelectAll",
            AbilityType = AbilityType.Active,
            Tier = AbilityTier.Activable,
        };

        Ability unitButtonAbility = new()
        {
            AbilityElementId = AbilityTalentParserBase.PassiveAbilityElementId,
            ButtonElementId = "SamuroSelectAll",
            AbilityType = AbilityType.Active,
            Tier = AbilityTier.Activable,
        };

        // every layout button is the same ability, so it is added once
        _abilityParser.GetAbility(Arg.Any<StormXmlMember>()).Returns(layoutButtonAbility);
        _abilityParser.GetUnitButtonAbility("SamuroSelectAll").Returns(unitButtonAbility);

        // act
        Unit? unit = unitParser.Parse(unitId);

        // assert
        unit.Should().NotBeNull();
        _abilityParser.Received().GetUnitButtonAbility("SamuroSelectAll");
        unit.Abilities[AbilityTier.Activable].Should().ContainSingle()
            .Which.Should().BeSameAs(layoutButtonAbility);
    }

    private static Ability CreateHearthstoneAbility() => new()
    {
        AbilityElementId = "Hearthstone",
        ButtonElementId = "HearthstoneBrew",
        AbilityType = AbilityType.B,
        Tier = AbilityTier.Hearth,
    };

    private void LoadArmorUnit(string unitId, params string[] armorSets)
    {
        _heroesStormLoader.LoadCustomMod(new ManualModLoader("armor")
            .AddElements(
            [
                XElement.Parse($"<CUnit id=\"{unitId}\"><ArmorLink value=\"{unitId}Armor\" /></CUnit>"),
                XElement.Parse($"<CArmor id=\"{unitId}Armor\">{string.Concat(armorSets)}</CArmor>"),
            ]));
    }
}
