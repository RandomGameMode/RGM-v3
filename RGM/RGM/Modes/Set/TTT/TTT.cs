using System;
using System.Collections.Generic;
using System.Linq;
using Exiled.API.Features;
using MEC;
using UnityEngine;
using RGM.API.Features;
using RGM.Modes.TTTRoles;

using PlayerRoles;
using Exiled.API.Extensions;
using static RGM.Variables.Variable;
using Exiled.Events.EventArgs.Player;
using Exiled.Events.EventArgs.Server;
using InventorySystem.Items.Usables.Scp330;
using Random = UnityEngine.Random;

namespace RGM.Modes
{
    [Mode(ModeCategory.Public, ModeInfo.Set, ModeType.TTT)]
    class TTT : Mode
    {
        public override string Name => "TTT";
        public override string Description => "테러리스트 타운에서 일어난 마피아 게임 (자세한 설명 필독)";
        public override string Detail =>
$"""
{_desc}
""";
        public override string Color => "F78181";

        public static TTT Instance;

        private readonly string _desc =
$"""
Trouble in Terrorist Town의 약자.

<b><size=30>[승리 조건]</size></b>
<color={RoleTypeId.ClassD.GetColor().ToHex()}>무죄인 팀</color>(탐정, 무죄인) - <color=red>배신자</color>들을 처단하세요.
<color=red>배신자 팀</color>(배신자) - <color=red>배신자 팀</color> 구성원을 제외한 나머지를 모두 사살하세요.

<b><size=30>[참고]</size></b>
• 탐정은 <color={RoleTypeId.FacilityGuard.GetColor().ToHex()}>시설 경비</color>의 모습을 하고 있습니다. <color={RoleTypeId.ClassD.GetColor().ToHex()}>무죄인</color>들은 가급적이면 그의 명령을 따라야 합니다.
• 가끔씩 진통제, 고폭 수류탄, 섬광탄이 추가로 지급될 수 있습니다.
• <b><color={RoleTypeId.ClassD.GetColor().ToHex()}>무죄인</color>은 잘못된 유저를 죽이면 심각한 피해를 입습니다!</b>
• <color=#c753d9>소울메이트</color>들은 서로의 위치를 확인할 수 있습니다.
• <color=#000000>O5 평의회</color>는 혼자서 살아남아야 하는 대신, 많은 체력과 아이템들을 가지고 시작합니다.
• <color=#f178fc>광대</color>도 혼자서 살아남아야 하는 대신, <color={RoleTypeId.ClassD.GetColor().ToHex()}>무죄인</color>에게 사망하면 1번 부활합니다.

<b>[Map Credit]</b>
@vasileii, @sleeplessbutter
""";

        public bool _isTTTStarted;
        private bool _gameEnded;
        private bool _rolesDisabled;
        private bool _suppressWinCheck;
        private CoroutineHandle _timerHandle;
        public Dictionary<Player, TttRole> _playerRoles = new Dictionary<Player, TttRole>();
        public Dictionary<TttRoleType, string> _teamRankColors = new Dictionary<TttRoleType, string>(){
            { TttRoleType.Innocent, "orange" },
            { TttRoleType.Detective, "cyan" },
            { TttRoleType.Soulmate, "pink" },
            { TttRoleType.Traitor, "red" },
            { TttRoleType.Jester, "pink" },
            { TttRoleType.O5, "brown" }
        };

        public Dictionary<TttRoleType, string> _teamColors = new Dictionary<TttRoleType, string>(){
            { TttRoleType.Innocent, RoleTypeId.ClassD.GetColor().ToHex() },
            { TttRoleType.Detective, "#2ECCFA" },
            { TttRoleType.Soulmate, "#c753d9" },
            { TttRoleType.Traitor, "red" },
            { TttRoleType.Jester, "#f178fc" },
            { TttRoleType.O5, "#000000" }
        };

        public readonly List<ItemType> _tttprimary =
        [
            ItemType.GunAK,
            ItemType.GunShotgun,
            ItemType.GunE11SR,
            ItemType.GunLogicer,
            ItemType.GunFRMG0
        ];

        public readonly List<ItemType> _tttsecondary =
        [
            ItemType.GunRevolver,
            ItemType.GunCOM18,
            ItemType.GunCrossvec
        ];
        public readonly TttRoleType[] TraitorPool = TttPublics.TraitorPool;
        public readonly TttRoleType[] InnocentPool = TttPublics.InnocentPool;
        public readonly TttRoleType[] NeutralPool = TttPublics.NeutralPool;

        private CoroutineHandle _onModeStarted;

        public override void OnEnabled()
        {
            Instance = this;
            _isTTTStarted = false;
            _gameEnded = false;
            _playerRoles.Clear();
            Server.FriendlyFire = true;
            Round.IsLocked = true;
            Respawn.PauseWaves();

            Exiled.Events.Handlers.Server.RoundEnded += OnRoundEnded;

            Exiled.Events.Handlers.Player.Shot += OnShot;
            Exiled.Events.Handlers.Player.TogglingNoClip += OnTogglingNoClip;
            Exiled.Events.Handlers.Player.Died += OnDied;

            _onModeStarted = Timing.RunCoroutine(OnModeStarted());
        }

        public override void OnDisabled()
        {
            Exiled.Events.Handlers.Server.RoundEnded -= OnRoundEnded;

            Exiled.Events.Handlers.Player.Shot -= OnShot;
            Exiled.Events.Handlers.Player.TogglingNoClip -= OnTogglingNoClip;
            Exiled.Events.Handlers.Player.Died -= OnDied;

            Timing.KillCoroutines(_onModeStarted);
            DisableRoles();
            _playerRoles.Clear();
            _isTTTStarted = false;
            _gameEnded = false;
            GodModePlayers.Clear();
        }

        private void Spawn(Player player)
        {
            GodModePlayers.Add(player);

            player.Role.Set(RoleTypeId.ClassD);
            player.AddItem(_tttprimary.GetRandomValue());
            player.AddItem(_tttsecondary.GetRandomValue());
            player.Position = Tools.GetObjectList("Spot Random").GetRandomValue().position;
            switch (Convert.ToByte(Random.Range(1, 101)))
            {
                case 1:
                    player.AddCandy(CandyKindID.Pink);
                    break;

                case >= 2 and <= 16:
                    player.AddItem(ItemType.GrenadeHE);
                    break;

                case >= 17 and <= 33:
                    player.AddItem(ItemType.Painkillers);
                    break;
                            
                case >= 34 and <= 50:
                    player.AddItem(ItemType.Medkit);
                    break;
            }
        }

        private IEnumerator<float> OnModeStarted()
        {
            Tools.LoadMap($"{Maps.GetRandomValue()}");

            foreach (var player in PlayerManager.List)
            {
                Spawn(player);
            }

            for (int i = 0; i < 30; i++)
            {
                foreach (var player in PlayerManager.List)
                    player.AddHint("TTT 안내", $"""
                                              <align=left><size=25>
                                              {_desc}
                                              </size></align>

                                              {30 - i}초 후 게임이 시작됩니다.



                                              """, 1.05f);

                yield return Timing.WaitForSeconds(1f);
            }

            Timing.RunCoroutine(Timer());

            foreach (var player in PlayerManager.List.Where(x => x.IsDead))
            {
                Spawn(player);
            }

            GodModePlayers.Clear();
            AssignRoles();
            _isTTTStarted = true;
        }

        private IEnumerator<float> Timer()
        {
            for (int i = 1; i < 480; i++)
            {
                if (Round.IsEnded)
                    yield break;

                PlayerManager.List.ToList().ForEach(x => x.AddBroadcast(1, $"<size=25>게임 종료까지 {480 - i}초</size>"));

                yield return Timing.WaitForSeconds(1f);
            }

            ResolveTimeout();
        }

        private void OnRoundEnded(RoundEndedEventArgs ev)
        {
            foreach (var player in PlayerManager.List)
            {
                if (_playerRoles.TryGetValue(player, out var playerRole))
                {
                    player.RankName = playerRole.Name;
                    player.RankColor = $"{_teamRankColors[playerRole.RoleType]}";
                }
            }
        }
        private void OnShot(ShotEventArgs ev)
        {
            ev.Player.AddAmmo(ev.Firearm.AmmoType, 1);
        }

        private void OnTogglingNoClip(TogglingNoClipEventArgs ev)
        {
            ev.Player.Grab();
        }

        private void OnDied(DiedEventArgs ev)
        {
            if (Round.IsEnded || !_isTTTStarted || _gameEnded)
                return;

            CheckWin();
        }

        public int GetTraitorCount(int count) => count switch
        {
            < 2 => 0,
            >= 2 and <= 5 => 1,
            >= 6 and <= 12 => 2,
            >= 13 and <= 19 => 3,
            >= 20 and <= 26 => 4,
            >= 27 and <= 30 => 5,
            _ => 6
        };

        public int GetInnocentRoleCount(int count) => count switch
        {
            >= 1 and <= 5 => 1,
            >= 6 and <= 12 => 3,
            >= 13 and <= 19 => 4,
            >= 20 and <= 26 => 5,
            >= 27 and <= 30 => 7,
            _ => 8
        };

        public int GetNeutralRoleCount(int count) => count switch
        {
            < 2 => 0,
            >= 2 and <= 5 => 0,
            >= 6 and <= 19=> 1,
            >= 20 and <= 30 => 2,
            _ => 3
        };
        private void AssignRoles()
        {
            DisableRoles();
            _playerRoles.Clear();
            _gameEnded = false;
            _rolesDisabled = false;

            // 아직 직업을 못 받은 사람들(섞인 상태). 직업을 줄 때마다 여기서 빠지므로 제외 리스트 역할을 함
            List<Player> remaining = PlayerManager.List.OrderBy(_ => Random.value).ToList();
            int count = remaining.Count;

            AssignGroup(remaining, GetTraitorCount(count), TraitorPool, TttRoleType.Traitor);   // 1) 배신자 (부족분은 일반 배신자)
            TryAssign(TttRoleType.Detective, remaining);                                        // 2) 탐정은 확정
            AssignGroup(remaining, GetNeutralRoleCount(count), NeutralPool, null);              // 3) 중립
            AssignGroup(remaining, GetInnocentRoleCount(count), InnocentPool, null);            // 4) 탐정 제외 무죄인 직업

            foreach (Player player in remaining)                                                // 5) 남은 사람은 일반 무죄인
                Give(new Innocent(), player);

            // 전원 배정이 끝난 뒤에 활성화하고 안내 힌트를 띄움
            foreach (TttRole role in _playerRoles.Values.ToList())
            {
                role.OnEnabled();
                role.Owner.AddHint($"TTT {role.Name}", role.Description, 20);
            }
        }
        // 한 팀의 직업을 배정: 풀에서 겹치지 않게 amount개를 뽑고, 풀이 모자란 만큼은 plain 직업으로 채움
        private void AssignGroup(List<Player> remaining, int amount, TttRoleType[] pool, TttRoleType? plain)
        {
            List<TttRoleType> picked = pool.OrderBy(_ => Random.value).Take(amount).ToList();

            foreach (TttRoleType type in picked)
                TryAssign(type, remaining);

            if (plain != null)
                for (int i = picked.Count; i < amount; i++)
                    TryAssign(plain.Value, remaining);
        }

        // 직업 하나를 배정. 필요한 인원이 모자라면 스폰하지 않고 false
        private bool TryAssign(TttRoleType type, List<Player> remaining)
        {
            int need = type == TttRoleType.Soulmate ? 2 : 1;
            if (remaining.Count < need)
                return false;

            switch (type)
            {
                case TttRoleType.Traitor:
                    Give(new Traitor(), Take(remaining));
                    break;
                case TttRoleType.Detective:
                    Give(new Detective(), Take(remaining));
                    break;
                case TttRoleType.Jester:
                    Give(new Jester(), Take(remaining));
                    break;
                case TttRoleType.O5:
                    Give(new O5(), Take(remaining));
                    break;
                case TttRoleType.Soulmate:
                    {
                        var a = new Soulmate();
                        var b = new Soulmate();
                        Give(a, Take(remaining));
                        Give(b, Take(remaining));
                        a.mate = b.Owner;   // 고유 변수가 있는 직업은 여기서 채움
                        b.mate = a.Owner;
                        break;
                    }
                default:
                    return false;
            }

            return true;
        }

        // 남은 사람 중 맨 앞 사람을 꺼냄 (이미 섞여 있으니 랜덤)
        private static Player Take(List<Player> remaining)
        {
            Player player = remaining[0];
            remaining.RemoveAt(0);
            return player;
        }

        private void Give(TttRole role, Player player)
        {
            role.Owner = player;
            _playerRoles[player] = role;
        }

        private static int GetReward(TttRole role) => role.RoleType switch
        {
            TttRoleType.Traitor => 4,
            TttRoleType.Jester => 13,
            TttRoleType.O5 => 8,
            _ => 1,   // 무죄인 팀 (탐정, 소울메이트 포함)
        };

        private List<TttRole> AliveRoles() =>
            _playerRoles.Values.Where(r => r.Owner != null && r.Owner.IsAlive).ToList();

        private List<TttRole> RolesOfTeam(TttTeam team) =>
            _playerRoles.Values.Where(r => r.Team == team).ToList();

        // 광대와 O5만 남았으면 부활한 광대(과학자)의 승리, 아니면 O5의 승리. 한 명만 남았으면 그 사람
        private TttRole PickNeutralWinner(List<TttRole> alive)
        {
            TttRole jester = alive.FirstOrDefault(r => r.RoleType == TttRoleType.Jester);
            TttRole o5 = alive.FirstOrDefault(r => r.RoleType == TttRoleType.O5);

            if (alive.Count == 2 && jester != null && o5 != null)
                return jester.Owner.Role == RoleTypeId.Scientist ? jester : o5;

            return alive.Count == 1 ? alive[0] : null;
        }

        private void CheckWin()
        {
            if (_gameEnded || _suppressWinCheck)
                return;

            List<TttRole> alive = AliveRoles();

            if (alive.Count == 0)
            {
                EndGame("<color=orange>무죄인</color> 팀의 승리입니다!", RolesOfTeam(TttTeam.Innocent));
                return;
            }

            // 살아있는 사람이 전부 중립이면 중립 승리 규칙으로 판정
            if (alive.All(r => r.Team == TttTeam.Neutral))
            {
                TttRole winner = PickNeutralWinner(alive);
                if (winner != null)
                    EndGame($"<color={_teamColors[winner.RoleType]}>{winner.Name}</color>의 승리입니다!", new List<TttRole> { winner });
                return;
            }

            // 살아있는 사람이 전부 같은 팀이면 그 팀의 승리. 섞여 있으면 계속 진행
            TttTeam team = alive[0].Team;
            if (alive.Any(r => r.Team != team))
                return;

            if (team == TttTeam.Traitor)
                EndGame("<color=red>배신자</color> 팀의 승리입니다!", RolesOfTeam(TttTeam.Traitor));
            else
                EndGame("<color=orange>무죄인</color> 팀의 승리입니다!", RolesOfTeam(TttTeam.Innocent));
        }
        //foreach (TttRole role in alive.Where(r => !winners.Contains(r)))
        private void EndGame(string message, List<TttRole> winners)
        {
            if (_gameEnded)
                return;
            _gameEnded = true;

            Round.IsLocked = false;

            foreach (var player in PlayerManager.List)
                player.AddBroadcast(20, message);

            if (winners.Count > 0)
            {
                List<Player> rewardTargets = winners.Select(r => r.Owner).Where(p => p != null && p.IsConnected).ToList();
                Timing.RunCoroutine(Tools.SetWinner(rewardTargets, GetReward(winners[0])));
            }

            // 직업들의 이벤트를 해제 (탐정이 D계급으로 돌아가 라운드가 끝남). 이벤트 처리가 끝난 뒤에 실행
            Timing.CallDelayed(0.1f, DisableRoles);
        }

        private void DisableRoles()
        {
            if (_rolesDisabled)
                return;
            _rolesDisabled = true;

            foreach (TttRole role in _playerRoles.Values.ToList())
            {
                try
                {
                    role.OnDisabled();
                }
                catch (Exception e)
                {
                    Log.Error($"TTT 직업 비활성화 중 오류: {e}");
                }
            }
        }
        private void ResolveTimeout()
        {
            if (_gameEnded)
                return;

            List<TttRole> alive = AliveRoles();
            List<TttRole> innocents = alive.Where(r => r.Team == TttTeam.Innocent).ToList();

            List<TttRole> winners;
            string killMessage;
            string winMessage;

            if (innocents.Count > 0)
            {
                winners = RolesOfTeam(TttTeam.Innocent);
                killMessage = "무죄인 팀이 승리하였습니다!";
                winMessage = "<color=orange>무죄인</color> 팀의 승리입니다!";
            }
            else
            {
                TttRole neutral = PickNeutralWinner(alive.Where(r => r.Team == TttTeam.Neutral).ToList());
                if (neutral == null)
                {
                    CheckWin();
                    return;
                }

                winners = new List<TttRole> { neutral };
                killMessage = neutral.RoleType == TttRoleType.Jester ? "광대가 승리를 탈취해갔습니다!" : "아뿔싸! O5 평의회가 살아있었군요!";
                winMessage = $"<color={_teamColors[neutral.RoleType]}>{neutral.Name}</color>의 승리입니다!";
            }

            // 승리하지 못한 생존자는 처형. 처형 도중에 승리 판정이 끼어들지 않게 막아 둠
            _suppressWinCheck = true;
            try
            {
                foreach (TttRole role in alive.Where(r => !winners.Contains(r)))
                {
                    GodModePlayers.Remove(role.Owner);
                    role.Owner.Kill(killMessage);
                }
            }
            finally
            {
                _suppressWinCheck = false;
            }
            _suppressWinCheck = false;

            EndGame(winMessage, winners);
        }
    }
}