using System;
using System.Collections.Generic;
using System.Linq;
using Exiled.API.Features;
using Exiled.Events.EventArgs.Player;
using MEC;

namespace RGM.API.Features
{
    /**
     * <summary>플레이어에게 스택 형태로 표시되는 단일 브로드캐스트 항목입니다</summary>
     */
    public sealed class StackedBroadcast
    {
        public StackedBroadcast(Player player, string text, int id, ushort duration, byte priority = 0, string tag = "")
        {
            Player = player;
            Text = text;
            Id = id;
            Duration = duration;
            Priority = priority;
            Tag = tag ?? string.Empty;
        }

        public Player Player { get; }

        public string Text { get; set; }

        public int Id { get; }

        public ushort Duration { get; }

        public byte Priority { get; set; }

        public string Tag { get; set; }

        internal CoroutineHandle CoroutineHandle { get; set; }
    }

    /**
     * <summary>플레이어별 스택형 브로드캐스트를 내부적으로 관리합니다</summary>
     */
    public static class BroadcastManager
    {
        private const ushort DisplayDuration = 300;
        private static readonly Dictionary<string, List<StackedBroadcast>> PlayerBroadcasts = new();
        private static int _nextId;

        static BroadcastManager()
        {
            Exiled.Events.Handlers.Server.RestartingRound += OnRestarting;
            Exiled.Events.Handlers.Player.Left += OnLeft;
        }

        public static List<StackedBroadcast> AddMapBroadcast(ushort duration, string text, byte priority = 0, string tag = "")
        {
            var broadcasts = new List<StackedBroadcast>();

            if (duration is 0 or > DisplayDuration || string.IsNullOrWhiteSpace(text))
                return broadcasts;

            foreach (Player player in Player.List)
            {
                StackedBroadcast added = AddPlayerBroadcast(player, duration, text, priority, tag);
                if (added != null)
                    broadcasts.Add(added);
            }

            return broadcasts;
        }

        public static StackedBroadcast AddPlayerBroadcast(Player player, ushort duration, string text, byte priority = 0,
            string tag = "")
        {
            if (!IsValidTarget(player) || duration is 0 or > DisplayDuration || string.IsNullOrWhiteSpace(text))
                return null;

            int id = ++_nextId;
            var broadcast = new StackedBroadcast(player, text, id, duration, priority, tag);

            if (!PlayerBroadcasts.TryGetValue(player.UserId, out List<StackedBroadcast> list))
            {
                list = [];
                PlayerBroadcasts[player.UserId] = list;
            }

            list.Add(broadcast);
            RefreshBroadcast(player);

            broadcast.CoroutineHandle = Timing.RunCoroutine(ExpireBroadcastCoroutine(broadcast));
            return broadcast;
        }

        public static bool EditBroadcast(string text, string tag)
        {
            if (text == null || tag == null)
                return false;

            var targets = new HashSet<Player>();
            bool edited = false;

            foreach (List<StackedBroadcast> list in PlayerBroadcasts.Values)
            {
                foreach (StackedBroadcast broadcast in list)
                {
                    if (broadcast.Tag != tag)
                        continue;

                    broadcast.Text = text;
                    edited = true;

                    if (broadcast.Player != null)
                        targets.Add(broadcast.Player);
                }
            }

            foreach (Player player in targets)
                RefreshBroadcast(player);

            return edited;
        }

        public static bool EditPlayerBroadcast(Player player, string text, string tag)
        {
            if (!IsValidTarget(player) || text == null || tag == null)
                return false;

            if (!PlayerBroadcasts.TryGetValue(player.UserId, out List<StackedBroadcast> list))
                return false;

            bool edited = false;

            foreach (StackedBroadcast broadcast in list)
            {
                if (broadcast.Tag != tag)
                    continue;

                broadcast.Text = text;
                edited = true;
            }

            if (edited)
                RefreshBroadcast(player);

            return edited;
        }

        public static bool EditBroadcast(string text, params StackedBroadcast[] broadcasts)
        {
            if (text == null || broadcasts == null || broadcasts.Length == 0)
                return false;

            var targets = new HashSet<Player>();
            bool edited = false;

            foreach (StackedBroadcast broadcast in broadcasts)
            {
                if (broadcast == null)
                    continue;

                broadcast.Text = text;
                edited = true;

                if (broadcast.Player != null)
                    targets.Add(broadcast.Player);
            }

            foreach (Player player in targets)
                RefreshBroadcast(player);

            return edited;
        }

        public static bool RemoveBroadcast(string tag)
        {
            if (tag == null)
                return false;

            var targets = new HashSet<Player>();
            bool removed = false;

            foreach (List<StackedBroadcast> list in PlayerBroadcasts.Values)
            {
                for (int i = list.Count - 1; i >= 0; i--)
                {
                    StackedBroadcast broadcast = list[i];
                    if (broadcast.Tag != tag)
                        continue;

                    KillCoroutine(broadcast);
                    list.RemoveAt(i);
                    removed = true;

                    if (broadcast.Player != null)
                        targets.Add(broadcast.Player);
                }
            }

            foreach (Player player in targets)
                RefreshBroadcast(player);

            return removed;
        }

        public static bool RemovePlayerBroadcast(Player player, string tag)
        {
            if (!IsValidTarget(player) || tag == null)
                return false;

            if (!PlayerBroadcasts.TryGetValue(player.UserId, out List<StackedBroadcast> list))
                return false;

            bool removed = false;

            for (int i = list.Count - 1; i >= 0; i--)
            {
                StackedBroadcast broadcast = list[i];
                if (broadcast.Tag != tag)
                    continue;

                KillCoroutine(broadcast);
                list.RemoveAt(i);
                removed = true;
            }

            if (removed)
                RefreshBroadcast(player);

            return removed;
        }

        public static bool HasBroadcast(string tag)
        {
            if (tag == null)
                return false;

            return PlayerBroadcasts.Values.Any(list => list.Any(b => b.Tag == tag));
        }

        public static bool HasPlayerBroadcast(Player player, string tag)
        {
            if (!IsValidTarget(player) || tag == null)
                return false;

            return PlayerBroadcasts.TryGetValue(player.UserId, out List<StackedBroadcast> list) &&
                   list.Any(b => b.Tag == tag);
        }

        public static IReadOnlyList<StackedBroadcast> GetPlayerBroadcasts(Player player)
        {
            if (!IsValidTarget(player) || !PlayerBroadcasts.TryGetValue(player.UserId, out List<StackedBroadcast> list))
                return [];

            return list.ToArray();
        }

        public static void ClearPlayerBroadcasts(Player player)
        {
            if (player == null || string.IsNullOrEmpty(player.UserId))
                return;

            if (PlayerBroadcasts.TryGetValue(player.UserId, out List<StackedBroadcast> list))
            {
                foreach (StackedBroadcast broadcast in list)
                    KillCoroutine(broadcast);

                list.Clear();
                PlayerBroadcasts.Remove(player.UserId);
            }

            if (IsValidTarget(player))
                player.ClearBroadcasts();
        }

        public static void ClearAllBroadcasts()
        {
            foreach (List<StackedBroadcast> list in PlayerBroadcasts.Values)
            {
                foreach (StackedBroadcast broadcast in list)
                    KillCoroutine(broadcast);

                list.Clear();
            }

            PlayerBroadcasts.Clear();

            foreach (Player player in Player.List)
            {
                if (IsValidTarget(player))
                    player.ClearBroadcasts();
            }
        }

        private static IEnumerator<float> ExpireBroadcastCoroutine(StackedBroadcast broadcast)
        {
            yield return Timing.WaitForSeconds(broadcast.Duration);

            Player player = broadcast.Player;
            string userId = player?.UserId;

            if (!string.IsNullOrEmpty(userId) && PlayerBroadcasts.TryGetValue(userId, out List<StackedBroadcast> list))
            {
                if (list.Remove(broadcast))
                {
                    if (list.Count == 0)
                        PlayerBroadcasts.Remove(userId);

                    RefreshBroadcast(player);
                }
            }
        }

        private static void RefreshBroadcast(Player player)
        {
            if (!IsValidTarget(player))
                return;

            if (!PlayerBroadcasts.TryGetValue(player.UserId, out List<StackedBroadcast> list) || list.Count == 0)
            {
                player.ClearBroadcasts();
                return;
            }

            string writtenText = string.Join(
                "\n",
                list.OrderByDescending(b => b.Priority)
                    .ThenByDescending(b => b.Id)
                    .Select(b => b.Text));

            player.Broadcast(DisplayDuration, writtenText, global::Broadcast.BroadcastFlags.Normal, true);
        }

        private static void OnLeft(LeftEventArgs ev)
        {
            if (ev.Player == null || string.IsNullOrEmpty(ev.Player.UserId))
                return;

            if (PlayerBroadcasts.TryGetValue(ev.Player.UserId, out List<StackedBroadcast> list))
            {
                foreach (StackedBroadcast broadcast in list)
                    KillCoroutine(broadcast);

                list.Clear();
                PlayerBroadcasts.Remove(ev.Player.UserId);
            }
        }

        private static void OnRestarting()
        {
            foreach (List<StackedBroadcast> list in PlayerBroadcasts.Values)
            {
                foreach (StackedBroadcast broadcast in list)
                    KillCoroutine(broadcast);

                list.Clear();
            }

            PlayerBroadcasts.Clear();
            _nextId = 0;

            foreach (Player player in Player.List)
            {
                try
                {
                    if (IsValidTarget(player))
                        player.ClearBroadcasts();
                }
                catch (Exception e)
                {
                    Log.Debug($"[RGM] Failed to clear broadcasts on round restart: {e.Message}");
                }
            }
        }

        private static bool IsValidTarget(Player player) =>
            player != null && !player.IsNPC && player.IsConnected && !string.IsNullOrEmpty(player.UserId);

        private static void KillCoroutine(StackedBroadcast broadcast)
        {
            if (broadcast.CoroutineHandle.IsRunning)
                Timing.KillCoroutines(broadcast.CoroutineHandle);
        }
    }
}
