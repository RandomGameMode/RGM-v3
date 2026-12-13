using Exiled.API.Enums;

namespace RGM.API.Features;

/// <summary>
/// 폭발 계열 <see cref="DamageType"/> 판별을 위한 확장 메서드를 제공합니다.
/// </summary>
public static class CheckExplosionDamage
{
    /// <summary>
    /// 지정한 <see cref="DamageType"/>이 폭발 계열 피해인지 여부를 반환합니다.
    /// </summary>
    /// <param name="type">확인할 피해 유형입니다.</param>
    /// <returns>폭발 계열 피해이면 <see langword="true"/>, 아니면 <see langword="false"/>입니다.</returns>
    public static bool IsExplosion(this DamageType type) => type is
        DamageType.ExplosionGrenade or
        DamageType.ExplosionScp018 or
        DamageType.ExplosionCola or
        DamageType.ExplosionPinkCandy or
        DamageType.ExplosionDisruptor or
        DamageType.ExplosionJailbird or
        DamageType.ExplosionCustom;
}