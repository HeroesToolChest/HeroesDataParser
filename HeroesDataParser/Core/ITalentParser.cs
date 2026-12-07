namespace HeroesDataParser.Core;

public interface ITalentParser
{
    Talent? GetTalent(Hero hero, StormXmlMember talentTreeMember);

    List<Ability> GetBehaviorAbilitiesFromTalent(Talent talent);
}
