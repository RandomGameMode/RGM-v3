using System.Collections.Generic;
using System.Linq;
using Exiled.API.Extensions;
using Exiled.API.Features;
using Exiled.API.Features.Items;
using Exiled.Events.EventArgs.Player;
using Exiled.Events.EventArgs.Server;
using MEC;

using PlayerRoles;
using RGM.API.Features;
using UnityEngine;
using VoiceChat.Codec;
using static RGM.Variables.Variable;

namespace RGM.Modes
{
    [Mode(ModeCategory.Public, ModeInfo.Set, ModeType.Tag)]
    internal class Tag : Mode
    {
        public override string Name => "술래잡기";
        public override string Description => "사냥개를 피해 천천히 도망다니세요. 제한 시간동안 버티세요!";

        public override string Detail =>
            """
            고도의 심리전 싸움입니다.

            최후의 승자는 과연 누가 될 것인가..

            TIP. [ALT] 키를 통해 아군을 밀칠 수 있습니다.
            TIP. 이 모드에서는 말하기가 금지됩니다.
            """;

        public override string Color => "F5A9E1";
        public override string Map => "HideAndSeek1205";

        private readonly List<Player> _finders = [];

        private CoroutineHandle _onModeStarted;

        public override void OnEnabled()
        {
            Round.IsLocked = true;
            Respawn.PauseWaves();
            Server.FriendlyFire = true;

            Exiled.Events.Handlers.Player.TogglingNoClip += OnTogglingNoClip;
            Exiled.Events.Handlers.Player.VoiceChatting += OnVoiceChatting;
            
            Exiled.Events.Handlers.Server.RoundEnded += OnRoundEnded;

            _onModeStarted = Timing.RunCoroutine(OnModeStarted());
        }

        public override void OnDisabled()
        {
            Exiled.Events.Handlers.Player.TogglingNoClip -= OnTogglingNoClip;
            Exiled.Events.Handlers.Player.VoiceChatting -= OnVoiceChatting;
            
            Exiled.Events.Handlers.Server.RoundEnded -= OnRoundEnded;

            Timing.KillCoroutines(_onModeStarted);
        }

        private IEnumerator<float> OnModeStarted()
        {
            for (var i = 1; i < PlayerManager.List.Count / 10 + 2; i++)
                _finders.Add(PlayerManager.List.Where(x => !_finders.Contains(x)).ToList().GetRandomValue());

            PlayerManager.List.ToList().ForEach(x => x.IsGodModeEnabled = true);

            foreach (var player in PlayerManager.List.Where(x => !_finders.Contains(x)))
            {
                player.Role.Set(RoleTypeId.ClassD);
                player.Position = GameObject.Find("StartPoint").transform.position;
            }

            for (var i = 1; i < 10; i++)
            {
                MultiBroadcast.API.MultiBroadcast.AddMapBroadcast(1,
                    $"<size=25><b><color=red>{10 - i}초 뒤 술래가 출몰합니다.</color></b></size>");

                yield return Timing.WaitForSeconds(1f);
            }

            const int remaining = 75;

            foreach (var finder in _finders)
            {
                finder.Role.Set(RoleTypeId.Scp939);
                finder.Position = GameObject.Find("StartPoint").transform.position;
            }

            yield return Timing.WaitForSeconds(1f);

            PlayerManager.List.ToList().ForEach(x => x.IsGodModeEnabled = false);
            Round.IsLocked = false;

            for (var i = 1; i < remaining; i++)
            {
                foreach (var player in PlayerManager.List)
                    player.AddBroadcast(1,
                        $"<size=25><b><color=#2EFEF7>{remaining - i}초 뒤 술래가 패배합니다.</color></b></size>");

                yield return Timing.WaitForSeconds(1f);
            }

            if (!Round.IsEnded)
                _finders.ForEach(x => x.Kill($"제한 시간 안에 생존자를 전부 죽이지 못했습니다."));
        }

        private void OnTogglingNoClip(TogglingNoClipEventArgs ev)
        {
            if (!ev.Player.TryGetLookPlayer(2, out var target, out _)) return;
            if (!target.IsScpRole()) ev.Player.Push(target, height: 0.7f);
        }
        
        private void OnVoiceChatting(VoiceChattingEventArgs ev)
        {
            if (!ev.Player.IsAlive) return;
            var g = (ExplosiveGrenade)Item.Create(ItemType.GrenadeHE, ev.Player);
            g.FuseTime = 0f;
            g.MaxRadius = 0;
            g.SpawnActive(ev.Player.Position, null);

            if (GodModePlayers.Contains(ev.Player))
                GodModePlayers.Remove(ev.Player);

            ev.Player.Kill("입이 근질거리는 것을 참지 못했습니다.");
        }

        private void OnRoundEnded(RoundEndedEventArgs ev)
        {
            List<Player> players = [.. PlayerManager.List.Where(x => x.IsAlive && !x.IsNPC)];

            switch (players.Count)
            {
                case 1:
                    Timing.RunCoroutine(Tools.SetWinner(players.ToList(), 5));
                    break;
                case > 1:
                    Timing.RunCoroutine(Tools.SetWinner(players.ToList(), 1));
                    break;
            }
        }
    }
}
