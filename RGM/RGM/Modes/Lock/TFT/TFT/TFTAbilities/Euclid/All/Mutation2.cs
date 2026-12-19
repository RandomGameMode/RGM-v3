namespace RGM.Modes.Lock.TFT.Euclid.All;

[TFTAbility("상급 변이", "다음에 등장하는 증강의 등급이 Keter로 설정됩니다.", 
    TFTAbilityLevel.Euclid, TFTAbilityCategory.All, TFTAbilityPoint.Once, TFTAbilityType.Mutation2, "😡")]
public class Mutation2 : TFTAbility
{
    public override void OnEnabled()
    {
        NextUpgradeLevel = TFTAbilityLevel.Keter;
    }
}