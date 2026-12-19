using CustomPlayerEffects;
using Exiled.API.Enums;
using Exiled.Events.EventArgs.Player;
using Exiled.Events.EventArgs.Scp049;
using MEC;
using RGM.API.Features;

namespace RGM.Modes.Lock.TFT.Keter.Scp049;

[TFTAbility("코드 블루", "공격 시 대상에게 심장 마비 효과를 2회 중첩합니다. 해당 효과는 의사의 부름 스킬에도 적용됩니다.", 
    TFTAbilityLevel.Keter, TFTAbilityCategory.Scp049, TFTAbilityPoint.Continuous, TFTAbilityType.BestDoctor, "💉")]

public class CodeBlue : TFTAbility
{
    private const float CardiacArrestDuration = 60f;

    public override void OnEnabled()
    {
        Exiled.Events.Handlers.Player.Hurting += OnHurting;
        Exiled.Events.Handlers.Scp049.ActivatingSense += OnActivatingSense;
    }

    public override void OnDisabled()
    {
        Exiled.Events.Handlers.Player.Hurting -= OnHurting;
        Exiled.Events.Handlers.Scp049.ActivatingSense -= OnActivatingSense;
    }

    private void OnHurting(HurtingEventArgs ev)
    {
        if (!ev.IsAllowed || 
            ev.Attacker != Owner || 
            ev.Attacker is null)
            return;
        
        ev.Player.EnableEffect(EffectType.CardiacArrest, 1, CardiacArrestDuration);
        
        if (ev.Player.TryGetEffect<CardiacArrest>(out var cardiacArrest))
            cardiacArrest.SetAttacker(Owner.ReferenceHub);
        
        Timing.CallDelayed(Timing.WaitForOneFrame, () =>
        {
            if (!ev.Player.IsAlive)
                return;

            ApplyLethalDamage.Apply(Owner, ev.Player);
        });
    }
    
    private void OnActivatingSense(ActivatingSenseEventArgs ev)
    {
        if (!ev.IsAllowed || ev.Player != Owner || ev.Target is null)
            return;

        ev.Target.EnableEffect(EffectType.CardiacArrest, 1, CardiacArrestDuration);

        if (ev.Target.TryGetEffect<CardiacArrest>(out var cardiacArrest))
            cardiacArrest.SetAttacker(Owner.ReferenceHub);

        Timing.CallDelayed(Timing.WaitForOneFrame, () =>
        {
            if (!ev.Target.IsAlive)
                return;

            ApplyLethalDamage.Apply(Owner, ev.Target);
        });
    }
}