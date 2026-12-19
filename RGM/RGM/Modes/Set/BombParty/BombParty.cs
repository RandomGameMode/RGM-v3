using System.Collections.Generic;
using System.Linq;
using Exiled.API.Enums;
using Exiled.API.Extensions;
using Exiled.API.Features;
using Exiled.API.Features.Items;
using Exiled.Events.EventArgs.Player;
using MEC;
using Mirror;
using PlayerRoles;
using RGM.API.Features;
using UnityEngine;

namespace RGM.Modes
{
    [Mode(ModeCategory.Private, ModeInfo.Set, ModeType.BombParty)]
    internal class BombParty : Mode
    {
        public override string Name => "폭탄 파티";
        public override string Description => "버티면 버틸수록 난이도가 올라갑니다.";

        public override string Detail =>
            """
            투사체 또는 SCP 아이템이 랜덤한 곳에 떨어집니다.

            3초마다 <color=#F7BE81>이벤트</color>가 일어납니다.

            라운드 경과
            0초 후ㅣ<b>고폭 수류탄</b>이 떨어집니다.
            30초 후ㅣ<b>섬광탄</b>이 1/3 확률로 떨어집니다.
            60초 후ㅣ<b>고폭 수류탄</b>이 1/3 확률로 떨어집니다.
            90초 후ㅣ<b>SCP-244</b>가 1/3 확률로 떨어집니다.
            120초 후ㅣ<b>SCP-018</b>이 1/3 확률로 떨어집니다.
            150초 후ㅣ모든 아이템들이 확률 조건을 불만족 할 때 가지 무제한으로 떨어집니다.
            또한, 150초 이후 10초가 지날 때 마다 OVERDRIVE 단계가 1씩 증가합니다.
            """;

        public override string Color => "FAAC58";
        public override string Map => "bp";

        public static BombParty Instance;

        private readonly List<Player> _pl = [];
        private static int _overDrive = 0;

        private CoroutineHandle _onModeStarted;

        public override void OnEnabled()
        {
            Round.IsLocked = true;
            Respawn.PauseWaves();
            Server.FriendlyFire = true;

            Exiled.Events.Handlers.Player.Died += OnDied;

            _onModeStarted = Timing.RunCoroutine(OnModeStarted());
        }

        public override void OnDisabled()
        {
            Round.IsLocked = false;
            Respawn.ResumeWaves();
            Server.FriendlyFire = false;

            Exiled.Events.Handlers.Player.Died -= OnDied;

            Timing.KillCoroutines(_onModeStarted);
        }

        private static IEnumerator<float> Timer()
        {
            for (var time = 0; !Round.IsEnded; time++)
            {
                PlayerManager.List.ToList()
                    .ForEach(x => x.AddBroadcast(1, $"<size=30>{time}</size>"));

                switch (time)
                {
                    case 0:
                        PlayerManager.List.ToList()
                            .ForEach(x => x.AddBroadcast(10, "<b><color=red><size=36>ROUND 1</size></color></b>"));
                        break;
                    case 30:
                        PlayerManager.List.ToList()
                            .ForEach(x => x.AddBroadcast(10, "<b><color=red><size=36>ROUND 2</size></color></b>"));
                        break;
                    case 60:
                        PlayerManager.List.ToList()
                            .ForEach(x => x.AddBroadcast(10, "<b><color=red><size=36>ROUND 3</size></color></b>"));
                        break;
                    case 90:
                        PlayerManager.List.ToList()
                            .ForEach(x => x.AddBroadcast(10, "<b><color=red><size=36>ROUND 4</size></color></b>"));
                        break;
                    case 120:
                        PlayerManager.List.ToList()
                            .ForEach(x => x.AddBroadcast(10, "<b><color=red><size=36>ROUND 5</size></color></b>"));
                        break;
                    case 150:
                        PlayerManager.List.ToList()
                            .ForEach(x => x.AddBroadcast(10, "<b><color=red><size=36>FINAL ROUND</size></color></b>"));
                        break;
                    case 160:
                        PlayerManager.List.ToList()
                            .ForEach(x => x.AddBroadcast(10, "<b><color=red><size=36>OVERDRIVE 1</size></color></b>"));
                        break;
                    case 170:
                        PlayerManager.List.ToList()
                            .ForEach(x => x.AddBroadcast(10, "<b><color=red><size=36>OVERDRIVE 2</size></color></b>"));
                        break;
                    case 180:
                        PlayerManager.List.ToList()
                            .ForEach(x => x.AddBroadcast(10, "<b><color=red><size=36>OVERDRIVE 3</size></color></b>"));
                        break;
                    case 190:
                        PlayerManager.List.ToList()
                            .ForEach(x => x.AddBroadcast(10, "<b><color=red><size=36>OVERDRIVE 4</size></color></b>"));
                        break;
                    case 200:
                        PlayerManager.List.ToList()
                            .ForEach(x => x.AddBroadcast(10, "<b><color=red><size=36>OVERDRIVE 5</size></color></b>"));
                        break;
                }

                yield return Timing.WaitForSeconds(1);
            }
        }

        private static IEnumerator<float> Rounds()
        {
            for (var time = 0; !Round.IsEnded; time++)
            {
                if (time % 3 == 0)
                {
                    var g = (ExplosiveGrenade)Item.Create(ItemType.GrenadeHE, Server.Host);
                    g.FuseTime = 3f;
                    g.SpawnActive(GetRandomPosition(), Server.Host);

                    if (time >= 30)
                        if (Random.Range(1, 4) == 1)
                        {
                            var f1 = (FlashGrenade)Item.Create(ItemType.GrenadeFlash);
                            f1.FuseTime = 2f;
                            f1.SpawnActive(GetRandomPosition());
                        }

                    if (time >= 60)
                        if (Random.Range(1, 4) == 1)
                        {
                            var g1 = (ExplosiveGrenade)Item.Create(ItemType.GrenadeHE, Server.Host);
                            g1.FuseTime = 5f;
                            g1.SpawnActive(GetRandomPosition(), Server.Host);
                        }

                    if (time >= 90)
                        if (Random.Range(1, 4) == 1)
                        {
                            var scp244 =
                                (Scp244)Item.Create(
                                    new List<ItemType> { ItemType.SCP244a, ItemType.SCP244b }.GetRandomValue(),
                                    Server.Host);
                            scp244.CreatePickup(GetRandomPosition(), new Quaternion(45, 0, 0, 0));
                        }

                    if (time >= 120)
                        if (Random.Range(1, 4) == 1)
                        {
                            var scp018 = (Scp018)Item.Create(ItemType.SCP018, Server.Host);
                            scp018.SpawnActive(GetRandomPosition(), Server.Host);
                        }

                    if (time >= 150)
                    {
                        if (time >= 160 && time % 10 == 0) _overDrive++;
                        
                        var g2 = (ExplosiveGrenade)Item.Create(ItemType.GrenadeHE, Server.Host);
                        g2.FuseTime = 3f;
                        do
                        {
                            g2.SpawnActive(GetRandomPosition(), Server.Host);
                        } while (Random.Range(1, 101) <= 40 + 10 * _overDrive);

                        var f2 = (FlashGrenade)Item.Create(ItemType.GrenadeFlash);
                        f2.FuseTime = 2f;
                        do
                        {
                            f2.SpawnActive(GetRandomPosition(), Server.Host);
                        } while (Random.Range(1, 101) <= 20 + 10 * _overDrive);

                        var scp244 =
                            (Scp244)Item.Create(
                                new List<ItemType> { ItemType.SCP244a, ItemType.SCP244b }.GetRandomValue(),
                                Server.Host);
                        do
                        {
                            scp244.CreatePickup(GetRandomPosition(), new Quaternion(45, 0, 0, 0));
                        } while (Random.Range(1, 101) <= 20 + 10 * _overDrive);

                        var scp018 = (Scp018)Item.Create(ItemType.SCP018, Server.Host);
                        do
                        {
                            scp018.SpawnActive(GetRandomPosition(), Server.Host);
                        } while (Random.Range(1, 101) <= 30 + 10 * _overDrive);
                    }
                }

                PlayerManager.List.ToList().ForEach(x => x.DisableEffect(EffectType.Flashed));
                yield return Timing.WaitForSeconds(1);
            }
        }

        private IEnumerator<float> OnModeStarted()
        {
            PlayerManager.List.ToList().CopyTo(_pl);

            foreach (var player in PlayerManager.List)
            {
                player.Role.Set(RoleTypeId.ClassD);
                player.Position = new Vector3(-0.3515625f, 300.9572f, -9.261719f);
            }

            PlayerManager.List.ToList()
                .ForEach(x => x.AddBroadcast(7, $"<b><color=green><size=36>10초 후 라운드가 시작됩니다.</size></color></b>"));

            for (var i = 3; i > 0; i--)
            {
                PlayerManager.List.ToList()
                    .ForEach(x => x.AddBroadcast(1, $"<b><color=green><size=32>{i}</size></color></b>"));

                yield return Timing.WaitForSeconds(1);
            }
            
            Timing.CallDelayed(10, () =>
            {
                Timing.RunCoroutine(Timer());
                Timing.RunCoroutine(Rounds());
            });
        }

        private static Vector3 GetRandomPosition()
        {
            return new Vector3(Random.Range(-9.941405f, 10.92998f), 303.9572f, Random.Range(-15.76172f, 2.550781f));
        }

        private void OnDied(DiedEventArgs ev)
        {
            if (!_pl.Contains(ev.Player)) return;
            _pl.Remove(ev.Player);

            if (_pl.Count >= 2) return;
            Round.IsLocked = false;

            PlayerManager.List.ToList().ForEach(x => x.AddBroadcast(20, $"승리자 : {_pl[0].DisplayNickname}"));
            Timing.RunCoroutine(Tools.SetWinner([_pl[0]], 5));
        }
    }
}