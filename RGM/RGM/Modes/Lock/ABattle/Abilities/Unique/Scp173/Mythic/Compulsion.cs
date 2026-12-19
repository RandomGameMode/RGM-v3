using Exiled.API.Enums;
using Exiled.Events.EventArgs.Player;
using MEC;
using PlayerRoles.PlayableScps;
using RGM.API.Features;
using RGM.Modes.Abilities.Legend;
using RGM.Modes.Abilities.Synergy;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;


namespace RGM.Modes.Abilities.Unique.Scp173.Mythic;

/*
[Ability("강박증",
    """
    40m 이내의 플레이어가 자신을 강제로 보게 하며. 보는 시간이 길어질수록 점차 강해지는 실명 효과를 부여합니다.
    추가로, 『피격 제한』이 자신의 최대 HP의 0.05%까지 적용됩니다.
    """,
    AbilityCategory.Mythic,
    AbilityType.MYTHIC_SCP173_COMPULSION,
    RoleAbility.Scp173)]
    */

public class Compulsion : Ability
{
    private const float MaxHealthRatio = 0.0005f;
    private int visionMask = VisionInformation.VisionLayerMask;
    private CoroutineHandle Handle;
    public override void OnEnabled()
    {
        Handle = Timing.RunCoroutine(WeMustLookAt());
        Exiled.Events.Handlers.Player.Hurting += OnHurting;
    }
    public override void OnDisabled()
    {
        Timing.KillCoroutines(Handle);
        Exiled.Events.Handlers.Player.Hurting -= OnHurting;
    }
    
    private void OnHurting(HurtingEventArgs ev)
    {
        if (ev.Player != Owner ||
            ev.DamageHandler.Type == DamageType.Crushed ||
            WeakPointAttack.ShouldIgnoreDefenses(ev.Attacker) || 
            ApplyFixedDamage.IsApplying)
            return;

        if (ev.IsInstantKill)
        {
            ev.IsAllowed = false;
            ev.Player.Hurt(Owner.MaxHealth * MaxHealthRatio, ev.DamageHandler.Type);

            return;
        }

        if (ev.DamageHandler.Damage > Owner.MaxHealth * MaxHealthRatio)
        {
            ev.DamageHandler.Damage = Owner.MaxHealth * MaxHealthRatio;
        }
    }
    private IEnumerator<float> WeMustLookAt()
    {
        while (Owner != null && Owner.IsAlive)
        {
            foreach (var target in PlayerManager.List.Where(target => target != Owner && target.IsAlive && Vector3.Distance(target.Position, Owner.Position) <= 40f))
            {
                if (Physics.Linecast(target.CameraTransform.position, Owner.CameraTransform.position, visionMask,
                        QueryTriggerInteraction.Collide)) continue;
                target.ForceLookAt(Owner.CameraTransform.position);
                target.AddHint("강박증", "<b><color=#FF0000>눈을 떼지 않으면 안돼...</color></b>");
                target.AddEffect(EffectType.Blindness, 1, 1);
            }
            yield return Timing.WaitForSeconds(0.0667f);
        }
    }
}
