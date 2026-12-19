namespace RGM.Modes.Lock.TFT.Euclid.All;

[TFTAbility("변이", "다음에 등장하는 증강의 등급이 Euclid로 설정됩니다.", 
    TFTAbilityLevel.Safe, TFTAbilityCategory.All, TFTAbilityPoint.Once, TFTAbilityType.Mutation1, "😡")]

public class Mutation1 : TFTAbility
{
    public override void OnEnabled()
    {
        NextUpgradeLevel = TFTAbilityLevel.Euclid;
    }
}