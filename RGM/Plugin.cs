using Exiled.API.Features;
using HarmonyLib;
using MapGeneration.Holidays;
using Respawning.Waves;
using RGM.API.Features;
using RGM.Patches;
using RGM.UserSettings;
using System;
using System.Collections.Generic;
using System.Reflection;
using static RGM.Events.MEREvents;
using static RGM.Events.PlayerEvents;
using static RGM.Events.Scp079Events;
using static RGM.Events.Scp1509Events;
using static RGM.Events.Scp244Events;
using static RGM.Events.Scp330Events;
using static RGM.Events.ServerEvents;
using static RGM.Events.WarheadEvents;
using static RGM.Variables.Variable;
using Exiled.Events.EventArgs.Player;
using System.Linq;

namespace RGM
{
    public class Main : Plugin<Config>
    {
        public static Main Instance;

        public override string Name => "RGM";
        public override string Author => "GoldenPig1205";
        public override Version Version { get; } = new(4, 0, 0);
        public override Version RequiredExiledVersion { get; } = new(10, 0, 0, 0);

        public override void OnEnabled()
        {
            Instance = this;
            base.OnEnabled();

            // ------------------------------------------------------------------------------------------------------

            ModeList = new Dictionary<ModeType, ModeData>();

            foreach (var type in Assembly.GetExecutingAssembly().GetTypes())
            {
                var modeAttribute = type.GetCustomAttribute<ModeAttribute>();

                if (modeAttribute == null)
                    continue;

                // 게임 이벤트 전용 감지 코드이므로 수정 금지
                switch (modeAttribute.Holiday)
                {
                    case ModeHoliday.Halloween when !HolidayUtils.IsHolidayActive(HolidayType.Halloween):
                    case ModeHoliday.Christmas when !HolidayUtils.IsHolidayActive(HolidayType.Christmas):
                        continue;
                    case ModeHoliday.None:
                    case ModeHoliday.Halloween:
                    case ModeHoliday.Christmas:
                        break;
                    default:
                        throw new ArgumentOutOfRangeException();
                }

                if (!typeof(Mode).IsAssignableFrom(type))
                    continue;

                try
                {
                    var mode = (Mode)Activator.CreateInstance(type);

                    ModeList.Add(modeAttribute.Type, new ModeData
                    {
                        Category = modeAttribute.Category,
                        Info = modeAttribute.Info,
                        Type = modeAttribute.Type,
                        Author = mode.Author,
                        Name = mode.Name,
                        Description = mode.Description,
                        Detail = mode.Detail,
                        Color = mode.Color,
                        Suggester = mode.Suggester,
                        Map = mode.Map,
                        Holiday = modeAttribute.Holiday
                    });
                }
                catch (Exception ex)
                {
                    Log.Error($"Failed to create an instance of mode {type.Name}: {ex}");
                }
            }

            // ------------------------------------------------------------------------------------------------------

            if (!Instance.Config.FixedModes.Any())
            {
                Exiled.Events.Handlers.Server.WaitingForPlayers += OnWaitingForPlayers;
                Exiled.Events.Handlers.Server.RoundStarted += OnRoundStarted;
                Exiled.Events.Handlers.Server.RoundEnded += OnRoundEnded;
                Exiled.Events.Handlers.Server.RespawnedTeam += OnRespawnedTeam;

                Exiled.Events.Handlers.Player.Verified += OnVerified;
                Exiled.Events.Handlers.Player.Left += OnLeft;
                Exiled.Events.Handlers.Player.SpawningRagdoll += OnSpawningRagdoll;
                Exiled.Events.Handlers.Player.SpawnedRagdoll += OnSpawnedRagdoll;
                Exiled.Events.Handlers.Player.ChangingRole += OnChangingRole;
                Exiled.Events.Handlers.Player.Spawned += OnSpawned;
                Exiled.Events.Handlers.Player.InteractingDoor += OnInteractingDoor;
                Exiled.Events.Handlers.Player.Hurting += OnHurting;
                Exiled.Events.Handlers.Player.Dying += OnDying;
                Exiled.Events.Handlers.Player.Died += OnDied;
                Exiled.Events.Handlers.Player.ItemAdded += OnItemAdded;
                Exiled.Events.Handlers.Player.UsingItem += OnUsingItem;
                Exiled.Events.Handlers.Player.DroppingItem += OnDroppingItem;
                Exiled.Events.Handlers.Player.DroppingAmmo += OnDroppingAmmo;
                Exiled.Events.Handlers.Player.DroppedItem += OnDroppedItem;
                Exiled.Events.Handlers.Player.DroppedAmmo += OnDroppedAmmo;
                Exiled.Events.Handlers.Player.Shooting += OnShooting;
                Exiled.Events.Handlers.Player.Kicking += OnKicking;
                Exiled.Events.Handlers.Player.Banning += OnBanning;
                Exiled.Events.Handlers.Player.ChangingGroup += OnChangingGroup;
                Exiled.Events.Handlers.Player.VoiceChatting += OnVoiceChatting;
                Exiled.Events.Handlers.Player.Escaping += OnEscaping;

                Exiled.Events.Handlers.Warhead.Detonating += OnDetonating;

                Exiled.Events.Handlers.Scp1509.Resurrecting += OnResurrecting;

                Exiled.Events.Handlers.Scp330.InteractingScp330 += OnInteractingScp330;
                Exiled.Events.Handlers.Scp330.EatingScp330 += OnEatingScp330;

                Exiled.Events.Handlers.Scp244.UsingScp244 += OnUsingScp244;
                Exiled.Events.Handlers.Scp244.OpeningScp244 += OnOpeningScp244;

                Exiled.Events.Handlers.Scp079.Recontained += OnRecontained;

                ProjectMER.Events.Handlers.Schematic.SchematicSpawned += OnSchematicSpawned;
                //ProjectMER.Events.Handlers.Schematic.SchematicDestroyed += OnSchematicDestroyed;

                // ------------------------------------------------------------------------------------------------------

                SettingManager.Init();
                
                // ------------------------------------------------------------------------------------------------------

                // TranslationManager.ApiKey = Tools.ReadTextFile(Path.Combine(Paths.Configs, "RGM"), "GoogleAPIKey.txt");
                // TranslationManager.IsEnabled = true;
                // TranslationManager.Debug = true;
                //
                // TranslationManager.StartWorker();

                // ------------------------------------------------------------------------------------------------------

                Harmony harmony = new Harmony($"Harmony - {DateTime.Now.Ticks}");

                // Postfix
                harmony.Patch(AccessTools.Method(typeof(Map), nameof(Map.Broadcast), [typeof(ushort), typeof(string), typeof(Broadcast.BroadcastFlags), typeof(bool)]),
                    postfix: new HarmonyMethod(AccessTools.Method(typeof(BroadcastPatch), nameof(BroadcastPatch.MapBroadcastPostfix))));
                harmony.Patch(AccessTools.Method(typeof(WaveSpawner), nameof(WaveSpawner.CanBeSpawned), [typeof(ReferenceHub)]),
                    postfix: new HarmonyMethod(AccessTools.Method(typeof(WavePatch), nameof(WavePatch.Postfix))));

                WaveTimerPatch.Apply(harmony);
                Exiled.Events.Handlers.Server.WaitingForPlayers += WaveTimerPatch.ApplyWaveFieldOverrides;
                Exiled.Events.Handlers.Server.RoundStarted += WaveTimerPatch.OnRoundStarted;
            }
            else
            {
                Exiled.Events.Handlers.Server.WaitingForPlayers += OnFixedModeWaitingForPlayers;
                Exiled.Events.Handlers.Server.RoundStarted += OnFixedModeRoundStarted;

                Exiled.Events.Handlers.Player.Verified += OnFixedModeVerified;
                Exiled.Events.Handlers.Player.Left += OnFixedModeLeft;
            }

            // ------------------------------------------------------------------------------------------------------

            // SCP·무기 동작 보정은 고정 모드 서버에서도 모드가 설치되므로 항상 적용합니다.
            Harmony scpHarmony = new Harmony($"Harmony.Scp - {DateTime.Now.Ticks}");
            Harmony weaponHarmony = new Harmony($"Harmony.Weapon - {DateTime.Now.Ticks}");
            Harmony seedHarmony = new Harmony($"Harmony.Seed - {DateTime.Now.Ticks}");
            Harmony statHarmony = new Harmony($"Harmony.Stats - {DateTime.Now.Ticks}");
            Harmony settingsHarmony = new Harmony($"Harmony.Settings - {DateTime.Now.Ticks}");

            LoadoutPatch.Apply();
            Scp049Patch.Apply(scpHarmony);
            Scp173Patch.Apply(scpHarmony);
            WeaponPatch.Apply(weaponHarmony);
            HpAndShieldLimit.Apply(statHarmony);
            ServerSpecificSettingsPatch.Apply(settingsHarmony);
            seedHarmony.CreateClassProcessor(typeof(SeedSynchronizerAwakePatch)).Patch();
            seedHarmony.CreateClassProcessor(typeof(SeedSynchronizerNewPlayerPatch)).Patch();
        }

        private static void OnFixedModeWaitingForPlayers()
        {
            ServerManager.Setup();
        }

        private static void OnFixedModeRoundStarted()
        {
            foreach (var mode in Instance.Config.FixedModes)
                Tools.TryInstallMode(mode);
        }

        private static void OnFixedModeVerified(VerifiedEventArgs ev)
        {
            ev.Player.Setup();
        }

        private static void OnFixedModeLeft(LeftEventArgs ev)
        {
            if (ev.Player == null)
                return;

            TranslatorPlayers.Remove(ev.Player);
            Chats.Remove(ev.Player);
            if (Texts.ContainsKey(ev.Player))
            {
                Texts[ev.Player].Destroy();
                Texts.Remove(ev.Player);
            }
            if (!string.IsNullOrEmpty(ev.Player.UserId))
                OnGround.Remove(ev.Player.UserId);
            EffectIntensities.Remove(ev.Player);
            if (PlayersAudio.TryGetValue(ev.Player, out var playerAudio))
            {
                if (playerAudio != null)
                    playerAudio.Destroy();

                PlayersAudio.Remove(ev.Player);
            }
        }
    }
}
