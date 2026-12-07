namespace HeroesDataParser.Infrastructure.XmlDataParsers.Tests;

[TestClass]
public class HeroParserTests
{
    private readonly ILogger<HeroParser> _logger;
    private readonly ILogger<GameStringTextService> _tooltipLogger;
    private readonly IOptions<RootOptions> _options;
    private readonly IHeroesStormLoaderService _heroesStormLoaderService;
    private readonly IUnitParser _unitParser;
    private readonly ITalentParser _talentParser;
    private readonly IGameStringTextService _gameStringTextService;

    private readonly HeroesLoader _heroesStormLoader;

    public HeroParserTests()
    {
        _logger = Substitute.For<ILogger<HeroParser>>();
        _tooltipLogger = Substitute.For<ILogger<GameStringTextService>>();
        _options = Substitute.For<IOptions<RootOptions>>();
        _heroesStormLoaderService = Substitute.For<IHeroesStormLoaderService>();
        _unitParser = Substitute.For<IUnitParser>();
        _talentParser = Substitute.For<ITalentParser>();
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
    public void Parse_UnitParsingForHeroUnit_UnitParsed()
    {
        // arrange
        string heroUnit = "HpTESTHero";
        string unitId = "HeroHpTESTHero";

        HeroParser heroParser = new(_logger, _options, _heroesStormLoaderService, _unitParser, _talentParser, _gameStringTextService);

        Hero hero = new(heroUnit)
        {
            UnitId = unitId,
        };

        // act
        _ = heroParser.Parse(hero.Id);

        // assert
        _unitParser.Received().Parse(hero);
    }

    [TestMethod]
    public void Parse_CustomPartyFrameImageArray_ReceivesImageFilePath()
    {
        // arrange
        string heroUnit = "HpTESTHero";

        HeroParser heroParser = new(_logger, _options, _heroesStormLoaderService, _unitParser, _talentParser, _gameStringTextService);

        // act
        Hero? hero = heroParser.Parse(heroUnit);

        // assert
        hero.Should().NotBeNull();
        hero.HeroPortraits.PartyFrames.Should().HaveCount(4)
            .And.ContainInConsecutiveOrder("test-default.png", "test-image1.png", "test-image2.png", "test-image3.png");
    }

    [TestMethod]
    public void Parse_HiddenOptions_OptionsReceived()
    {
        // arrange
        string heroUnit = "HpTESTHero";
        string unitId = "HeroHpTESTHero";

        _options.Value.Returns(new RootOptions()
        {
            Hidden = new HiddenOptions()
            {
                AllowHeroHiddenAbilities = true,
                AllowHeroSpecialAbilities = true,
            },
        });

        HeroParser heroParser = new(_logger, _options, _heroesStormLoaderService, _unitParser, _talentParser, _gameStringTextService);

        Hero hero = new(heroUnit)
        {
            UnitId = unitId,
        };

        // act
        _ = heroParser.Parse(hero.Id);

        // assert
        _unitParser.AllowHiddenAbilities.Should().BeTrue();
        _unitParser.AllowSpecialAbilities.Should().BeTrue();
    }

    [TestMethod]
    public void Parse_AbathurDataHeroDataOnly_ReturnHeroData()
    {
        // arrange
        string heroUnit = "Abathur";

        HeroParser heroParser = new(_logger, _options, _heroesStormLoaderService, _unitParser, _talentParser, _gameStringTextService);

        _unitParser.Parse("AbathurSymbiote").Returns(new Unit("AbathurSymbiote"));

        // act
        Hero? hero = heroParser.Parse(heroUnit);

        // assert
        hero.Should().NotBeNull();
        hero.Name!.RawText.Should().Be("Abathur");
        hero.SortName.Should().BeNull();
        hero.HyperlinkId.Should().Be("Abathur");
        hero.AttributeId.Should().Be("Abat");
        hero.RewardLicenseIds.Should().ContainSingle()
            .And.Contain("Abathur");
        hero.Franchise.Should().Be(Franchise.Starcraft);
        hero.Rarity.Should().Be(Rarity.Legendary);
        hero.ReleaseDate.Should().Be(new DateOnly(2014, 3, 13));
        hero.Category.Should().BeNull();
        hero.Event.Should().BeNull();
        hero.SearchText!.RawText.Should().Be("Abathur Zerg Swarm HotS Heart of the Swarm StarCraft II 2 SC2 Star2 Starcraft2 SC slug Double Soak ");
        hero.Description!.RawText.Should().Be("A unique Hero that can manipulate the battle from anywhere on the map.");
        hero.UnitId.Should().Be("HeroAbathur");
        hero.Title!.RawText.Should().Be("Evolution Master");
        hero.Difficulty!.RawText.Should().Be("Very Hard");
        hero.IsMelee.Should().BeTrue();
        hero.DefaultMountId.Should().BeNull();
        hero.Roles.Should().ContainSingle().And.Contain(new GameStringText("Specialist"));
        hero.ExpandedRole!.RawText.Should().Be("Support");
        hero.Ratings.Damage.Should().Be(3);
        hero.Ratings.Complexity.Should().Be(9);
        hero.Ratings.Survivability.Should().Be(1);
        hero.Ratings.Utility.Should().Be(7);
        hero.SkinIds.Should().HaveCount(4).And
            .SatisfyRespectively(
                first => first.Should().Be("AbathurMecha"),
                second => second.Should().Be("AbathurPajamathur"),
                third => third.Should().Be("AbathurSkelethur"),
                fourth => fourth.Should().Be("AbathurUltimate"));
        hero.VariationSkinIds.Should().HaveCount(3).And
            .SatisfyRespectively(
                first => first.Should().Be("AbathurBaseVar3"),
                second => second.Should().Be("AbathurBone"),
                third => third.Should().Be("AbathurChar"));
        hero.VoiceLineIds.Should().HaveCount(5).And
            .SatisfyRespectively(
                first => first.Should().Be("AbathurBase_VoiceLine01"),
                second => second.Should().Be("AbathurBase_VoiceLine02"),
                third => third.Should().Be("AbathurBase_VoiceLine03"),
                fourth => fourth.Should().Be("AbathurBase_VoiceLine04"),
                fifth => fifth.Should().Be("AbathurBase_VoiceLine05"));
        hero.MountCategoryIds.Should().BeEmpty();
        hero.InfoText!.RawText.Should().Be("Abathur, the Evolution Master of Kerrigan's Swarm, works ceaselessly...");
        hero.HeroUnits.Should().ContainSingle();
        hero.HeroPortraits.DraftScreen.Should().Be("storm_ui_glues_draft_portrait_abathur.png");
        hero.HeroPortraits.DraftScreenPath!.FilePath.Should().StartWith("Assets").And.EndWith("storm_ui_glues_draft_portrait_Abathur.dds");
        hero.HeroPortraits.HeroSelectPortrait.Should().Be("storm_ui_ingame_heroselect_btn_infestor.png");
        hero.HeroPortraits.HeroSelectPortraitPath!.FilePath.Should().StartWith("Assets").And.EndWith("storm_ui_ingame_heroselect_btn_infestor.dds");
        hero.HeroPortraits.LeaderboardPortrait.Should().Be("storm_ui_ingame_hero_leaderboard_abathur.png");
        hero.HeroPortraits.LeaderboardPortraitPath!.FilePath.Should().StartWith("Assets").And.EndWith("storm_ui_ingame_hero_leaderboard_Abathur.dds");
        hero.HeroPortraits.LoadingScreenPortrait.Should().Be("storm_ui_ingame_hero_loadingscreen_abathur.png");
        hero.HeroPortraits.LoadingScreenPortraitPath!.FilePath.Should().StartWith("Assets").And.EndWith("storm_ui_ingame_hero_loadingscreen_Abathur.dds");
        hero.HeroPortraits.PartyPanelPortrait.Should().Be("storm_ui_ingame_partypanel_btn_abathur.png");
        hero.HeroPortraits.PartyPanelPortraitPath!.FilePath.Should().StartWith("Assets").And.EndWith("storm_ui_ingame_partypanel_btn_Abathur.dds");
        hero.HeroPortraits.TargetPortrait.Should().Be("ui_targetportrait_hero_abathur.png");
        hero.HeroPortraits.TargetPortraitPath!.FilePath.Should().StartWith("Assets").And.EndWith("UI_targetportrait_Hero_Abathur.dds");
        hero.HeroPortraits.PartyFrames.Should().ContainSingle().And
            .Contain("storm_ui_ingame_partyframe_abathur.png");
        hero.HeroPortraits.PartyFramePaths.Should().ContainSingle();
        hero.HeroPortraits.PartyFramePaths[0].FilePath.Should().StartWith("Assets").And.EndWith("storm_ui_ingame_partyframe_Abathur.dds");
        hero.HeroPortraits.MiniMapIcon.Should().BeEmpty();
        hero.HeroPortraits.TargetInfoPanel.Should().BeEmpty();
    }

    [TestMethod]
    public void Parse_BarbarianDataHeroDataOnly_ReturnHeroData()
    {
        // arrange
        string heroUnit = "Barbarian";

        HeroParser heroParser = new(_logger, _options, _heroesStormLoaderService, _unitParser, _talentParser, _gameStringTextService);

        // act
        Hero? hero = heroParser.Parse(heroUnit);

        // assert
        hero.Should().NotBeNull();
        hero.Gender.Should().Be(Gender.Female);
        hero.RewardLicenseIds.Should().ContainSingle()
            .And.Contain("Barbarian");
    }

    [TestMethod]
    public void Parse_AmazonRequiredRewardIsCassia_ReturnsCassiaRewardLicenseId()
    {
        // arrange
        string heroUnit = "Amazon";

        HeroParser heroParser = new(_logger, _options, _heroesStormLoaderService, _unitParser, _talentParser, _gameStringTextService);

        // act
        Hero? hero = heroParser.Parse(heroUnit);

        // assert
        hero.Should().NotBeNull();
        hero.RewardLicenseIds.Should().ContainSingle()
            .And.Contain("Cassia");
    }

    [TestMethod]
    public void Parse_WithUnitData_ReturnsHeroData()
    {
        // arrange
        string heroUnit = "Abathur";

        HeroParser heroParser = new(_logger, _options, _heroesStormLoaderService, _unitParser, _talentParser, _gameStringTextService);

        // unit part for abathur hero
        _unitParser.When(x => x.Parse(Arg.Any<Unit>()))
            .Do(x =>
            {
                Unit argUnit = x.Arg<Unit>();
                argUnit.Id = "HeroAbathur";
                argUnit.Description = null;
                argUnit.UnitPortraits.MiniMapIcon = "minimap_icon.png";
                argUnit.UnitPortraits.MiniMapIconPath = new ImagePath()
                {
                    FilePath = Path.Join("Assets", "minimap_icon.dds"),
                };
                argUnit.UnitPortraits.TargetInfoPanel = "target_info_panel.png";
                argUnit.UnitPortraits.TargetInfoPanelPath = new ImagePath()
                {
                    FilePath = Path.Join("Assets", "target_info_panel.dds"),
                };
            });

        // act
        Hero? hero = heroParser.Parse(heroUnit);

        // assert
        hero.Should().NotBeNull();
        hero.Description!.RawText.Should().Be("A unique Hero that can manipulate the battle from anywhere on the map.");
        hero.HeroPortraits.MiniMapIcon.Should().Be("minimap_icon.png");
        hero.HeroPortraits.MiniMapIconPath!.FilePath.Should().StartWith("Assets").And.EndWith("minimap_icon.dds");
        hero.HeroPortraits.TargetInfoPanel.Should().Be("target_info_panel.png");
        hero.HeroPortraits.TargetInfoPanelPath!.FilePath.Should().StartWith("Assets").And.EndWith("target_info_panel.dds");
    }

    [TestMethod]
    public void Parse_AbathurSettingTalentUpgradeLinks_TalentUpgradeLinksAreSet()
    {
        // arrange
        string heroUnit = "Abathur";

        HeroParser heroParser = new(_logger, _options, _heroesStormLoaderService, _unitParser, _talentParser, _gameStringTextService);

        Ability abathurSymbioteAbility = new()
        {
            AbilityElementId = "AbathurSymbiote",
            ButtonElementId = "AbathurSymbiote",
            Tier = AbilityTier.Basic,
            AbilityType = AbilityType.Q,
        };
        abathurSymbioteAbility.TooltipAppendersTalentElementIds.Add("AbathurMasteryPressurizedGlands");

        Ability envenomedNestAbility = new()
        {
            AbilityElementId = "AbathurToxicNest",
            ButtonElementId = "AbathurToxicNest",
            Tier = AbilityTier.Basic,
            AbilityType = AbilityType.W,
        };
        abathurSymbioteAbility.TooltipAppendersTalentElementIds.Add("AbathurMasteryEnvenomedNestsToxicNest");

        // unit part for abathur hero
        _unitParser.When(x => x.Parse(Arg.Any<Unit>()))
            .Do(x =>
            {
                Unit argUnit = x.Arg<Unit>();
                argUnit.Id = "HeroAbathur";
                argUnit.AddLayoutAbility(abathurSymbioteAbility);
                argUnit.AddLayoutAbility(envenomedNestAbility);
                argUnit.AddAbilityByTooltipTalentElementId("AbathurMasteryPressurizedGlands", abathurSymbioteAbility);
                argUnit.AddAbilityByTooltipTalentElementId("AbathurMasteryEnvenomedNestsToxicNest", envenomedNestAbility);
            });

        _talentParser.GetTalent(Arg.Any<Hero>(), Arg.Is<StormXmlMember>(x => StormXmlTestHelper.IsMemberAt(x, _heroesStormLoader, "Hero", heroUnit, "TalentTreeArray[0]"))).Returns(new Talent()
        {
            TalentElementId = "AbathurMasteryPressurizedGlands",
            ButtonElementId = "AbathurSymbiotePressurizedGlandsTalent",
            Tier = TalentTier.Level1,
            AbilityType = AbilityType.W,
        });
        _talentParser.GetTalent(Arg.Any<Hero>(), Arg.Is<StormXmlMember>(x => StormXmlTestHelper.IsMemberAt(x, _heroesStormLoader, "Hero", heroUnit, "TalentTreeArray[1]"))).Returns(new Talent()
        {
            TalentElementId = "AbathurMasteryEnvenomedNestsToxicNest",
            ButtonElementId = "AbathurToxicNestEnvenomedNestTalent",
            Tier = TalentTier.Level1,
            AbilityType = AbilityType.W,
        });
        _talentParser.GetBehaviorAbilitiesFromTalent(Arg.Any<Talent>()).Returns([]);

        // hero unit Symbiote
        Unit abathurSymbioteUnit = new("AbathurSymbiote");

        Ability abathurSymbioteSpikeBurstAbility = new()
        {
            AbilityElementId = "AbathurSymbioteSpikeBurst",
            ButtonElementId = "AbathurSymbioteSpikeBurst",
            Tier = AbilityTier.Basic,
            AbilityType = AbilityType.W,
        };
        abathurSymbioteAbility.TooltipAppendersTalentElementIds.Add("AbathurMasteryPressurizedGlands");

        abathurSymbioteUnit.AddLayoutAbility(abathurSymbioteSpikeBurstAbility);
        abathurSymbioteUnit.AddAbilityByTooltipTalentElementId("AbathurMasteryPressurizedGlands", abathurSymbioteSpikeBurstAbility);

        _unitParser.Parse("AbathurSymbiote").Returns(abathurSymbioteUnit);

        // act
        Hero? hero = heroParser.Parse(heroUnit);

        // assert
        hero.Should().NotBeNull();
        hero.HeroUnits.Should().ContainSingle();
        hero.Talents[TalentTier.Level1].Should().HaveCount(2);
        hero.Talents[TalentTier.Level1][0].LinkId.ToString().Should().Be("AbathurMasteryPressurizedGlands|AbathurSymbiotePressurizedGlandsTalent|W|Level1");
        hero.Talents[TalentTier.Level1][0].TooltipAbilityLinkIds.Should()
            .ContainInConsecutiveOrder([new AbilityLinkId("AbathurSymbiote", "AbathurSymbiote", AbilityType.Q), new AbilityLinkId("AbathurSymbioteSpikeBurst", "AbathurSymbioteSpikeBurst", AbilityType.W)]);
        hero.Talents[TalentTier.Level1][1].LinkId.ToString().Should().Be("AbathurMasteryEnvenomedNestsToxicNest|AbathurToxicNestEnvenomedNestTalent|W|Level1");
        hero.Talents[TalentTier.Level1][1].TooltipAbilityLinkIds.Should()
            .ContainInConsecutiveOrder([new AbilityLinkId("AbathurToxicNest", "AbathurToxicNest", AbilityType.W)]);
    }

    [TestMethod]
    public void Parse_HasSubAbilitiesWithTalentParents_ReturnsSubAbilities()
    {
        // arrange
        string heroUnit = "Alarak";

        HeroParser heroParser = new(_logger, _options, _heroesStormLoaderService, _unitParser, _talentParser, _gameStringTextService);

        // unit part for alarak hero
        _unitParser.When(x => x.Parse(Arg.Any<Unit>()))
            .Do(x =>
            {
                Unit argUnit = x.Arg<Unit>();
                argUnit.Id = "HeroAlarak";
                argUnit.AddLayoutAbility(new Ability()
                {
                    AbilityElementId = "someability",
                    ButtonElementId = "someability",
                    Tier = AbilityTier.Trait,
                    AbilityType = AbilityType.Trait,
                });
                argUnit.AddAsLayoutSubAbilityToAbility(new Ability()
                {
                    AbilityElementId = "AlarakDeadlyChargeExecute2ndHeroic",
                    ButtonElementId = "AlarakUnleashDeadlyCharge",
                    Tier = AbilityTier.Trait,
                    AbilityType = AbilityType.Trait,
                    ParentAbilityElementIds = ["AlarakDeadlyChargeActivate2ndHeroic"],
                });
                argUnit.AddAsUnknownSubAbility(new Ability()
                {
                    AbilityElementId = "AlarakDeadlyChargeActivate2ndHeroic",
                    ButtonElementId = "AlarakDeadlyCharge2ndHeroicSadism",
                    Tier = AbilityTier.Trait,
                    AbilityType = AbilityType.Trait,
                    ParentTalentElementIds = ["AlarakDeadlyChargeSecondHeroic"],
                });
            });

        _talentParser.GetTalent(Arg.Any<Hero>(), Arg.Is<StormXmlMember>(x => StormXmlTestHelper.IsMemberAt(x, _heroesStormLoader, "Hero", heroUnit, "TalentTreeArray[0]"))).Returns(new Talent()
        {
            TalentElementId = "AlarakDeadlyChargeSecondHeroic",
            ButtonElementId = "AlarakDeadlyCharge",
            Tier = TalentTier.Level20,
            AbilityType = AbilityType.Heroic,
        });
        _talentParser.GetBehaviorAbilitiesFromTalent(Arg.Any<Talent>()).Returns([]);

        // act
        Hero? hero = heroParser.Parse(heroUnit);

        // assert
        hero.Should().NotBeNull();
        hero.SubAbilities.Should().HaveCount(2)
            .And.ContainKeys(
                new AbilityLinkId("AlarakDeadlyChargeActivate2ndHeroic", "AlarakDeadlyCharge2ndHeroicSadism", AbilityType.Trait),
                new TalentLinkId("AlarakDeadlyChargeSecondHeroic", "AlarakDeadlyCharge", AbilityType.Heroic, TalentTier.Level20));
    }

    [TestMethod]
    public void Parse_AlarakShowofForceTalentUpgradeLinkIds_TalentUpgradeLinksAreSet()
    {
        // arrange
        string heroUnit = "Alarak";

        HeroParser heroParser = new(_logger, _options, _heroesStormLoaderService, _unitParser, _talentParser, _gameStringTextService);

        Ability sadismAbility = new()
        {
            AbilityElementId = AbilityTalentParserBase.PassiveAbilityElementId,
            ButtonElementId = "AlarakSadism",
            Tier = AbilityTier.Trait,
            AbilityType = AbilityType.Trait,
            TooltipAppendersTalentElementIds =
            {
                "AlarakShowofForce",
            },
        };

        Ability alarakCounterStrikeTargeted2ndHeroicAbility = new()
        {
            AbilityElementId = "AlarakCounterStrikeTargeted2ndHeroic",
            ButtonElementId = "AlarakCounterStrike2ndHeroicSadism",
            Tier = AbilityTier.Trait,
            AbilityType = AbilityType.Trait,
            TooltipAppendersTalentElementIds =
            {
                "AlarakShowofForce",
            },
        };

        Ability alarakDeadlyChargeActivate2ndHeroicmAbility = new()
        {
            AbilityElementId = "AlarakDeadlyChargeActivate2ndHeroic",
            ButtonElementId = "AlarakDeadlyCharge2ndHeroicSadism",
            Tier = AbilityTier.Trait,
            AbilityType = AbilityType.Trait,
            TooltipAppendersTalentElementIds =
            {
                "AlarakShowofForce",
            },
        };

        // unit part for alark hero
        _unitParser.When(x => x.Parse(Arg.Any<Unit>()))
            .Do(x =>
            {
                Unit argUnit = x.Arg<Unit>()!;
                argUnit.Id = "HeroAlarak";
                argUnit.AddLayoutAbility(sadismAbility);
                argUnit.AddLayoutAbility(alarakCounterStrikeTargeted2ndHeroicAbility);
                argUnit.AddLayoutAbility(alarakDeadlyChargeActivate2ndHeroicmAbility);
                argUnit.AddAbilityByTooltipTalentElementId("AlarakShowofForce", sadismAbility);
                argUnit.AddAbilityByTooltipTalentElementId("AlarakShowofForce", alarakCounterStrikeTargeted2ndHeroicAbility);
                argUnit.AddAbilityByTooltipTalentElementId("AlarakShowofForce", alarakDeadlyChargeActivate2ndHeroicmAbility);
            });

        _talentParser.GetTalent(Arg.Any<Hero>(), Arg.Is<StormXmlMember>(x => StormXmlTestHelper.IsMemberAt(x, _heroesStormLoader, "Hero", heroUnit, "TalentTreeArray[5]"))).Returns(new Talent()
        {
            TalentElementId = "AlarakShowofForce",
            ButtonElementId = "AlarakShowofForce",
            Tier = TalentTier.Level4,
            AbilityType = AbilityType.Trait,
        });

        _talentParser.GetBehaviorAbilitiesFromTalent(Arg.Any<Talent>()).Returns([]);

        // act
        Hero? hero = heroParser.Parse(heroUnit);

        // assert
        hero.Should().NotBeNull();
        hero.Talents[TalentTier.Level4].Should().ContainSingle();
        hero.Talents[TalentTier.Level4][0].TooltipAbilityLinkIds.Should()
            .ContainInConsecutiveOrder(
                [
                    new AbilityLinkId(":PASSIVE:", "AlarakSadism", AbilityType.Trait),
                    new AbilityLinkId("AlarakCounterStrikeTargeted2ndHeroic", "AlarakCounterStrike2ndHeroicSadism", AbilityType.Trait),
                    new AbilityLinkId("AlarakDeadlyChargeActivate2ndHeroic", "AlarakDeadlyCharge2ndHeroicSadism", AbilityType.Trait),
                ]);
    }

    [TestMethod]
    public void Parse_TalentUpgradeLinksShouldOnlyBeAddedIfAbilityOrSubAbilityAvailable_ReturnsCorrectUpgradeTalentLinks()
    {
        // arrange
        string heroUnit = "Deathwing";

        HeroParser heroParser = new(_logger, _options, _heroesStormLoaderService, _unitParser, _talentParser, _gameStringTextService);

        Ability deathwingIncinerateAbility = new()
        {
            AbilityElementId = "DeathwingIncinerate",
            ButtonElementId = "DeathwingIncinerate",
            AbilityType = AbilityType.W,
            Tier = AbilityTier.Basic,
            TooltipAppendersTalentElementIds =
            {
                "DeathwingDragonSoul",
            },
        };

        Ability deathwingLavaBurstAbility = new()
        {
            AbilityElementId = "DeathwingLavaBurst",
            ButtonElementId = "DeathwingLavaBurst",
            AbilityType = AbilityType.W,
            Tier = AbilityTier.Basic,
            ParentAbilityElementIds = ["DeathwingFormSwitch"],
            TooltipAppendersTalentElementIds =
            {
                "DeathwingDragonSoul",
            },
        };

        _unitParser.When(x => x.Parse(Arg.Any<Unit>()))
            .Do(x =>
            {
                Unit argUnit = x.Arg<Unit>();
                argUnit.Id = "HeroDeathwing";
                argUnit.AddLayoutAbility(deathwingIncinerateAbility);
                argUnit.AddAsLayoutSubAbilityToAbility(deathwingLavaBurstAbility);
                argUnit.AddAbilityByTooltipTalentElementId("DeathwingDragonSoul", deathwingIncinerateAbility);
                argUnit.AddAbilityByTooltipTalentElementId("DeathwingDragonSoul", deathwingLavaBurstAbility);
            });

        _talentParser.GetTalent(Arg.Any<Hero>(), Arg.Is<StormXmlMember>(x => StormXmlTestHelper.IsMemberAt(x, _heroesStormLoader, "Hero", heroUnit, "TalentTreeArray[0]"))).Returns(new Talent()
        {
            TalentElementId = "DeathwingDragonSoul",
            ButtonElementId = "DeathwingDragonSoul",
            Tier = TalentTier.Level1,
            AbilityType = AbilityType.W,
        });

        _talentParser.GetBehaviorAbilitiesFromTalent(Arg.Any<Talent>()).Returns([]);

        // act
        Hero? hero = heroParser.Parse(heroUnit);

        // assert
        hero.Should().NotBeNull();
        hero.Talents[TalentTier.Level1][0].TooltipAbilityLinkIds.Should().HaveCount(2, "DeathwingLavaBurst is being put into the unknown slot and it still counts");
        hero.Talents[TalentTier.Level1][0].TooltipAbilityLinkIds.Should().ContainInOrder(
            new AbilityLinkId("DeathwingIncinerate", "DeathwingIncinerate", AbilityType.W),
            new AbilityLinkId("DeathwingLavaBurst", "DeathwingLavaBurst", AbilityType.W));
    }

    [TestMethod]
    public void Parse_GuldanSubAbilitiesToTalents_ReturnsTalentUpgradeLinks()
    {
        // arrange
        string heroUnit = "Guldan";

        HeroParser heroParser = new(_logger, _options, _heroesStormLoaderService, _unitParser, _talentParser, _gameStringTextService);

        Ability guldanLifeTapAbility = new()
        {
            AbilityElementId = "GuldanLifeTap",
            ButtonElementId = "GuldanLifeTap",
            AbilityType = AbilityType.Trait,
            Tier = AbilityTier.Trait,
            TooltipAppendersTalentElementIds =
            {
                "GuldanLifeTapImprovedLifeTap",
                "GuldanLifeTapDarknessWithin",
            },
        };

        Ability guldanLifeTapFreeSubAbility = new()
        {
            AbilityElementId = "GuldanLifeTapFree",
            ButtonElementId = "GuldanLifeTapFree",
            AbilityType = AbilityType.Trait,
            Tier = AbilityTier.Trait,
            TooltipAppendersTalentElementIds =
            {
                "GuldanLifeTapImprovedLifeTap",
                "GuldanLifeTapDarknessWithin",
            },
            ParentTalentElementIds = ["GuldanLifeTapDarknessWithin"],
        };

        _unitParser.When(x => x.Parse(Arg.Any<Unit>()))
            .Do(x =>
            {
                Unit argUnit = x.Arg<Unit>();
                argUnit.Id = "HeroGuldan";
                argUnit.AddLayoutAbility(guldanLifeTapAbility);
                argUnit.AddLayoutAbility(guldanLifeTapFreeSubAbility);
                argUnit.AddAbilityByTooltipTalentElementId("GuldanLifeTapImprovedLifeTap", guldanLifeTapAbility);
                argUnit.AddAbilityByTooltipTalentElementId("GuldanLifeTapDarknessWithin", guldanLifeTapAbility);
                argUnit.AddAbilityByTooltipTalentElementId("GuldanLifeTapImprovedLifeTap", guldanLifeTapFreeSubAbility);
                argUnit.AddAbilityByTooltipTalentElementId("GuldanLifeTapDarknessWithin", guldanLifeTapFreeSubAbility);
            });

        _talentParser.GetTalent(Arg.Any<Hero>(), Arg.Is<StormXmlMember>(x => StormXmlTestHelper.IsMemberAt(x, _heroesStormLoader, "Hero", heroUnit, "TalentTreeArray[4]"))).Returns(new Talent()
        {
            TalentElementId = "GuldanLifeTapImprovedLifeTap",
            ButtonElementId = "GuldanLifeTapImprovedLifeTap",
            Tier = TalentTier.Level4,
            AbilityType = AbilityType.Trait,
        });
        _talentParser.GetTalent(Arg.Any<Hero>(), Arg.Is<StormXmlMember>(x => StormXmlTestHelper.IsMemberAt(x, _heroesStormLoader, "Hero", heroUnit, "TalentTreeArray[17]"))).Returns(new Talent()
        {
            TalentElementId = "GuldanLifeTapDarknessWithin",
            ButtonElementId = "GuldanLifeTapDarknessWithin",
            Tier = TalentTier.Level16,
            AbilityType = AbilityType.Trait,
        });
        _talentParser.GetBehaviorAbilitiesFromTalent(Arg.Any<Talent>()).Returns([]);

        // act
        Hero? hero = heroParser.Parse(heroUnit);

        // assert
        hero.Should().NotBeNull();
        hero.Talents[TalentTier.Level4][0].TooltipAbilityLinkIds.Should().HaveCount(2);
        hero.Talents[TalentTier.Level4][0].TooltipAbilityLinkIds.Should().ContainInConsecutiveOrder(new AbilityLinkId("GuldanLifeTap", "GuldanLifeTap", AbilityType.Trait), new AbilityLinkId("GuldanLifeTapFree", "GuldanLifeTapFree", AbilityType.Trait));
        hero.Talents[TalentTier.Level16][0].TooltipAbilityLinkIds.Should().HaveCount(2);
        hero.Talents[TalentTier.Level16][0].TooltipAbilityLinkIds.Should().ContainInConsecutiveOrder(new AbilityLinkId("GuldanLifeTap", "GuldanLifeTap", AbilityType.Trait), new AbilityLinkId("GuldanLifeTapFree", "GuldanLifeTapFree", AbilityType.Trait));
    }

    [TestMethod]
    public void Parse_HasSubAbilitiesToOtherSubAbilities_ReturnsSubAbilities()
    {
        // arrange
        string heroUnit = "MalGanis";

        HeroParser heroParser = new(_logger, _options, _heroesStormLoaderService, _unitParser, _talentParser, _gameStringTextService);

        Ability malGanisFelClawsFirstAbility = new()
        {
            AbilityElementId = "MalGanisFelClawsFirst",
            ButtonElementId = "MalGanisFelClawsFirst",
            AbilityType = AbilityType.Q,
            Tier = AbilityTier.Basic,
        };

        Ability malGanisFelClawsSecondSubAbility = new()
        {
            AbilityElementId = "MalGanisFelClawsSecond",
            ButtonElementId = "MalGanisFelClawsSecond",
            AbilityType = AbilityType.Q,
            Tier = AbilityTier.Basic,
            ParentAbilityElementIds = ["MalGanisFelClawsFirst"],
        };

        Ability malGanisFelClawsThirdSubAbility = new()
        {
            AbilityElementId = "MalGanisFelClawsThird",
            ButtonElementId = "MalGanisFelClawsThird",
            AbilityType = AbilityType.Q,
            Tier = AbilityTier.Basic,
            ParentAbilityElementIds = ["MalGanisFelClawsSecond"],
        };

        _unitParser.When(x => x.Parse(Arg.Any<Unit>()))
            .Do(x =>
            {
                Unit argUnit = x.Arg<Unit>();
                argUnit.Id = "HeroMalGanis";
                argUnit.AddLayoutAbility(malGanisFelClawsFirstAbility);
                argUnit.AddAsLayoutSubAbilityToAbility(malGanisFelClawsThirdSubAbility);
                argUnit.AddAsLayoutSubAbilityToAbility(malGanisFelClawsSecondSubAbility);
            });

        // act
        Hero? hero = heroParser.Parse(heroUnit);

        // assert
        hero.Should().NotBeNull();
        hero.Abilities[AbilityTier.Basic].Should().ContainSingle();
        hero.Abilities[AbilityTier.Basic][0].LinkId.ToString().Should().Be("MalGanisFelClawsFirst|MalGanisFelClawsFirst|Q");
        hero.SubAbilities[new AbilityLinkId("MalGanisFelClawsFirst", "MalGanisFelClawsFirst", AbilityType.Q)][AbilityTier.Basic][0].LinkId.ToString().Should().Be("MalGanisFelClawsSecond|MalGanisFelClawsSecond|Q");
        hero.SubAbilities[new AbilityLinkId("MalGanisFelClawsSecond", "MalGanisFelClawsSecond", AbilityType.Q)][AbilityTier.Basic][0].LinkId.ToString().Should().Be("MalGanisFelClawsThird|MalGanisFelClawsThird|Q");
    }

    [TestMethod]
    public void Parse_TalentThatGrantsAnActiveAbilityAsItem_ReturnsSubAbility()
    {
        // arrange
        string heroUnit = "Ragnaros";

        HeroParser heroParser = new(_logger, _options, _heroesStormLoaderService, _unitParser, _talentParser, _gameStringTextService);

        Ability ragnarosCatchingFireAbility = new()
        {
            AbilityElementId = "RagnarosCatchingFire",
            ButtonElementId = "RagnarosCatchingFireItem",
            AbilityType = AbilityType.Active,
            Tier = AbilityTier.Activable,
            ParentTalentLinkIds = [new TalentLinkId("RagnarosCatchingFire", "RagnarosCatchingFireTalent", AbilityType.Active, TalentTier.Level4)],
        };

        _unitParser.When(x => x.Parse(Arg.Any<Unit>()))
            .Do(x =>
            {
                Unit argUnit = x.Arg<Unit>()!;
                argUnit.Id = "HeroRagnaros";
            });

        Talent ragnarosCatchingFireTalent = new()
        {
            TalentElementId = "RagnarosCatchingFire",
            ButtonElementId = "RagnarosCatchingFireTalent",
            Tier = TalentTier.Level4,
            AbilityType = AbilityType.Active,
        };

        _talentParser.GetTalent(Arg.Any<Hero>(), Arg.Is<StormXmlMember>(x => StormXmlTestHelper.IsMemberAt(x, _heroesStormLoader, "Hero", heroUnit, "TalentTreeArray[5]"))).Returns(ragnarosCatchingFireTalent);
        _talentParser.GetBehaviorAbilitiesFromTalent(ragnarosCatchingFireTalent).Returns([ragnarosCatchingFireAbility]);

        // act
        Hero? hero = heroParser.Parse(heroUnit);

        // assert
        hero.Should().NotBeNull();
        hero.SubAbilities.Should().ContainSingle();
        hero.SubAbilities[new TalentLinkId("RagnarosCatchingFire", "RagnarosCatchingFireTalent", AbilityType.Active, TalentTier.Level4)][AbilityTier.Activable][0].LinkId.ToString().Should().Be("RagnarosCatchingFire|RagnarosCatchingFireItem|Active");
    }

    [TestMethod]
    public void Parse_GarroshArmorUpInnerRageAffectsSubAbility_ReturnsSubAbility()
    {
        // arrange
        string heroUnit = "Garrosh";

        HeroParser heroParser = new(_logger, _options, _heroesStormLoaderService, _unitParser, _talentParser, _gameStringTextService);

        Ability garroshArmorUpBodyCheckAbility = new()
        {
            AbilityElementId = "GarroshArmorUpBodyCheck",
            ButtonElementId = "GarroshArmorUpBodyCheck",
            AbilityType = AbilityType.Active,
            Tier = AbilityTier.Activable,
            TooltipAppendersTalentElementIds =
            {
                "GarroshArmorUpInnerRage",
            },
            ParentTalentLinkIds = [new TalentLinkId("GarroshArmorUpBodyCheck", "GarroshArmorUpBodyCheck", AbilityType.Active, TalentTier.Level1)],
        };

        _unitParser.When(x => x.Parse(Arg.Any<Unit>()))
            .Do(x =>
            {
                Unit argUnit = x.Arg<Unit>();
                argUnit.Id = "HeroGarrosh";
            });

        Talent garroshArmorUpBodyCheckTalent = new()
        {
            TalentElementId = "GarroshArmorUpBodyCheck",
            ButtonElementId = "GarroshArmorUpBodyCheck",
            Tier = TalentTier.Level1,
            AbilityType = AbilityType.Active,
        };

        Talent garroshArmorUpInnerRageTalent = new()
        {
            TalentElementId = "GarroshArmorUpInnerRage",
            ButtonElementId = "GarroshArmorUpInnerRage",
            Tier = TalentTier.Level20,
            AbilityType = AbilityType.Active,
        };

        _talentParser.GetTalent(Arg.Any<Hero>(), Arg.Is<StormXmlMember>(x => StormXmlTestHelper.IsMemberAt(x, _heroesStormLoader, "Hero", heroUnit, "TalentTreeArray[2]"))).Returns(garroshArmorUpBodyCheckTalent);
        _talentParser.GetTalent(Arg.Any<Hero>(), Arg.Is<StormXmlMember>(x => StormXmlTestHelper.IsMemberAt(x, _heroesStormLoader, "Hero", heroUnit, "TalentTreeArray[20]"))).Returns(garroshArmorUpInnerRageTalent);
        _talentParser.GetBehaviorAbilitiesFromTalent(garroshArmorUpBodyCheckTalent).Returns([garroshArmorUpBodyCheckAbility]);
        _talentParser.GetBehaviorAbilitiesFromTalent(garroshArmorUpInnerRageTalent).Returns([]);

        // act
        Hero? hero = heroParser.Parse(heroUnit);

        // assert
        hero.Should().NotBeNull();
        hero.SubAbilities.Should().ContainSingle();
        hero.Talents.Should().HaveCount(2);
        hero.Talents[TalentTier.Level20][0].LinkId.ToString().Should().Be("GarroshArmorUpInnerRage|GarroshArmorUpInnerRage|Active|Level20");

        Ability subAbility = hero.SubAbilities[new TalentLinkId("GarroshArmorUpBodyCheck", "GarroshArmorUpBodyCheck", AbilityType.Active, TalentTier.Level1)][AbilityTier.Activable][0];
        subAbility.LinkId.ToString().Should().Be("GarroshArmorUpBodyCheck|GarroshArmorUpBodyCheck|Active");
        subAbility.TooltipAppendersTalentElementIds.Should().ContainSingle().And
            .ContainInConsecutiveOrder("GarroshArmorUpInnerRage");
    }

    [TestMethod]
    public void Parse_VarianHasMultiplyMultiClassRoles_ReturnsAllRoles()
    {
        // arrange
        string heroUnit = "Varian";

        HeroParser heroParser = new(_logger, _options, _heroesStormLoaderService, _unitParser, _talentParser, _gameStringTextService);

        // act
        Hero? hero = heroParser.Parse(heroUnit);

        // assert
        hero.Should().NotBeNull();
        hero.Roles.Should().HaveCount(3);

        List<GameStringText> roles = [.. hero.Roles];
        roles[0].RawText.Should().Be("Multiclass");
        roles[1].RawText.Should().Be("Warrior");
        roles[2].RawText.Should().Be("Assassin");
    }
}