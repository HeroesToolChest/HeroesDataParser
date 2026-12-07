namespace HeroesDataParser.Core;

public interface IAbilityParser
{
    Ability? GetAbility(StormXmlMember layoutButtonMember);

    Ability? GetBehaviorAbility(StormXmlMember buttonMember);

    Ability? GetAbility(string abilityId);

    Ability? GetUnitButtonAbility(string buttonElementId);
}
