namespace HeroesDataParser.Options;

[Flags]
public enum ExtractDataOptions
{
    None = 0,
    Hero = 1 << 0,
    Unit = 1 << 1,
    MatchAward = 1 << 2,
    Skin = 1 << 3,
    Mount = 1 << 4,
    Banner = 1 << 5,
    Spray = 1 << 6,
    AnnouncerPack = 1 << 7,
    VoiceLine = 1 << 8,
    PortraitPack = 1 << 9,
    RewardPortrait = 1 << 10,
    RewardLicense = 1 << 11,
    Emoticon = 1 << 12,
    EmoticonPack = 1 << 13,
    Veterancy = 1 << 14,
    Bundle = 1 << 15,
    Boost = 1 << 16,
    LootChest = 1 << 17,
    TypeDescription = 1 << 18,
    Map = 1 << 19,
    AbilLink = 1 << 20,
    All = ~(~0 << 21),
}
