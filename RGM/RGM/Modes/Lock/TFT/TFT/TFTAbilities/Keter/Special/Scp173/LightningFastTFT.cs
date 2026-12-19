using Exiled.Events.EventArgs.Scp173;

namespace RGM.Modes.Lock.TFT.Keter.Scp173;

[TFTAbility("전광석화", "텔레포트 쿨타임이 60% 감소합니다.", 
    TFTAbilityLevel.Keter, TFTAbilityCategory.Scp173, TFTAbilityPoint.Continuous, TFTAbilityType.LightningFast, "🌟")]

public class LightningFastTFT : TFTAbility
{
    private const float DefaultBlinkCd = 3.0f;
    private bool _isEnabled;

    public override void OnEnabled()
    {
        _isEnabled = true;
        Exiled.Events.Handlers.Scp173.Blinking += OnBlinking;
    }

    public override void OnDisabled()
    {
        _isEnabled = false;
        Exiled.Events.Handlers.Scp173.Blinking -= OnBlinking;
    }

    private void OnBlinking(BlinkingEventArgs ev)
    {
        if (ev.Player != Owner || !ev.IsAllowed) return;

        if (_isEnabled)
            ev.BlinkCooldown = DefaultBlinkCd * 0.4f;
    }
}