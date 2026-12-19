using System;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using Exiled.API.Enums;
using Exiled.API.Features;
using Exiled.Events.EventArgs.Player;
using Exiled.Events.EventArgs.Server;
using Exiled.Events.EventArgs.Warhead;
using MEC;
using Newtonsoft.Json;
using PlayerRoles;
using RGM.Discord.API.Databases;
using RGM.Discord.Variables;
using StringContent = System.Net.Http.StringContent;

namespace RGM.Discord.API.Discord
{
    public class Webhook
    {
        private static readonly HttpClient Client = new HttpClient();

        public static Webhook Instance;

        public static async void Send(string msg, string url = null, string filePath = null)
        {
            if (url == null)
                url = Protocol.WebhookURL;

            if (string.IsNullOrWhiteSpace(url) || !Uri.TryCreate(url, UriKind.Absolute, out _))
                return;

            try
            {
                await SendInternalAsync(msg, url, filePath).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                Log.Error($"[RGM.Discord] Failed to send webhook: {ex}");
            }
        }

        private static async Task SendInternalAsync(string message, string url, string filePath = null)
        {
            if (string.IsNullOrEmpty(filePath))
            {
                var payload = new { content = message };
                string json = JsonConvert.SerializeObject(payload);
                using (StringContent content = new StringContent(json, Encoding.UTF8, "application/json"))
                using (HttpResponseMessage response = await Client.PostAsync(url, content).ConfigureAwait(false))
                {
                    if (!response.IsSuccessStatusCode)
                        Log.Debug($"[RGM.Discord] Webhook returned {(int)response.StatusCode} {response.ReasonPhrase}");
                }
            }
            else
            {
                using (FileStream stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read))
                using (MultipartFormDataContent form = new MultipartFormDataContent())
                {
                    string fileName = Path.GetFileName(filePath);
                    StreamContent fileContent = new StreamContent(stream);
                    fileContent.Headers.ContentType = MediaTypeHeaderValue.Parse("application/octet-stream");
                    form.Add(fileContent, "file", fileName);
                    form.Add(new StringContent(message ?? string.Empty), "content");

                    using (HttpResponseMessage response = await Client.PostAsync(url, form).ConfigureAwait(false))
                    {
                        if (!response.IsSuccessStatusCode)
                            Log.Debug($"[RGM.Discord] Webhook file upload returned {(int)response.StatusCode} {response.ReasonPhrase}");
                    }
                }
            }
        }

        private static string GetRoleName(RoleTypeId roleType)
        {
            return Trans.Role.TryGetValue(roleType, out string roleName) ? roleName : roleType.ToString();
        }

        public string _time => DateTime.Now.ToString("hh:mm:ss tt").ToUpper();

        public void OnEnabled()
        {
            Instance = this;
            Send($"[{_time}] :white_check_mark: **라운드**: 라운드 준비 완료.");

            Exiled.Events.Handlers.Server.RoundStarted += OnRoundStarted;
            Exiled.Events.Handlers.Server.RoundEnded += OnRoundEnded;
            Exiled.Events.Handlers.Player.Dying += OnDying;
            Exiled.Events.Handlers.Player.Handcuffing += OnHandcuffing;
            Exiled.Events.Handlers.Player.Left += OnLeft;
            Exiled.Events.Handlers.Player.RemovingHandcuffs += OnRemovingHandcuffs;
            Exiled.Events.Handlers.Player.Verified += OnVerified;
            Exiled.Events.Handlers.Warhead.Detonating += OnWarheadDetonating;
            Exiled.Events.Handlers.Warhead.Starting += OnWarheadStarting;
            Exiled.Events.Handlers.Warhead.Stopping += OnWarheadStopping;
        }

        public void OnDisabled()
        {
            Exiled.Events.Handlers.Server.RoundStarted -= OnRoundStarted;
            Exiled.Events.Handlers.Server.RoundEnded -= OnRoundEnded;
            Exiled.Events.Handlers.Player.Dying -= OnDying;
            Exiled.Events.Handlers.Player.Handcuffing -= OnHandcuffing;
            Exiled.Events.Handlers.Player.Left -= OnLeft;
            Exiled.Events.Handlers.Player.RemovingHandcuffs -= OnRemovingHandcuffs;
            Exiled.Events.Handlers.Player.Verified -= OnVerified;
            Exiled.Events.Handlers.Warhead.Detonating -= OnWarheadDetonating;
            Exiled.Events.Handlers.Warhead.Starting -= OnWarheadStarting;
            Exiled.Events.Handlers.Warhead.Stopping -= OnWarheadStopping;

            if (Instance == this)
                Instance = null;
        }

        public void OnRoundStarted()
        {
            Timing.CallDelayed(0.5f, () => Send($"[{_time}] :play_pause: **라운드**: 라운드 시작"));
        }

        public void OnRoundEnded(RoundEndedEventArgs ev)
        {
            Send($"[{_time}] :end: **라운드**: 라운드 종료. - {ev.LeadingTeam}의 승리.");
        }

        public void OnDying(DyingEventArgs ev)
        {
            if (ev.Player == null || ev.Player.ReferenceHub.isLocalPlayer)
                return;

            if (ev.Attacker == null || ev.Player == ev.Attacker)
            {
                Send($"[{_time}] :skull: **자살**: `{ev.Player.Nickname}` ({GetRoleName(ev.Player.Role.Type)}) | {ev.DamageHandler.Type}");
            }
            else if (ev.Player.IsCuffed && !ev.Player.IsScp)
            {
                string cufferName = ev.Player.Cuffer?.Nickname ?? "알 수 없음";
                Send($"[{_time}] :exclamation: **체포킬**: `{ev.Attacker.Nickname}` ({GetRoleName(ev.Attacker.Role.Type)}) -> `{ev.Player.Nickname}` ({GetRoleName(ev.Player.Role.Type)}) | {ev.DamageHandler.Type}\n체포자: `{cufferName}`");
            }
            else
            {
                Send($"[{_time}] :skull: **사살**: `{ev.Attacker.Nickname}` ({GetRoleName(ev.Attacker.Role.Type)}) -> `{ev.Player.Nickname}` ({GetRoleName(ev.Player.Role.Type)}) | {ev.DamageHandler.Type}");
            }
        }

        public void OnHandcuffing(HandcuffingEventArgs ev)
        {
            if (ev.Target == null || ev.Target.ReferenceHub.isLocalPlayer)
                return;

            Send($"[{_time}] :lock: **체포**: `{ev.Player.Nickname}` ({GetRoleName(ev.Player.Role.Type)}) -> `{ev.Target.Nickname}` ({GetRoleName(ev.Target.Role.Type)})");
        }

        public void OnLeft(LeftEventArgs ev)
        {
            if (ev.Player == null || ev.Player.ReferenceHub.isLocalPlayer)
                return;

            Send($"[{_time}] :busts_in_silhouette: **퇴장**: `{ev.Player.Nickname}` ({ev.Player.UserId} | {ev.Player.IPAddress})");
        }

        public void OnRemovingHandcuffs(RemovingHandcuffsEventArgs ev)
        {
            if (ev.Target == null || ev.Target.ReferenceHub.isLocalPlayer)
                return;

            Send($"[{_time}] :unlock: **체포**: `{ev.Player.Nickname}` ({GetRoleName(ev.Player.Role.Type)}) -> `{ev.Target.Nickname}` ({GetRoleName(ev.Target.Role.Type)})");
        }

        public void OnVerified(VerifiedEventArgs ev)
        {
            if (ev.Player == null || ev.Player.ReferenceHub.isLocalPlayer)
                return;

            Send($"[{_time}] :busts_in_silhouette: **접속**: `{ev.Player.Nickname}` ({ev.Player.UserId} | {ev.Player.IPAddress})");
        }

        public void OnSelectingRespawnTeam(SelectingRespawnTeamEventArgs ev)
        {
            Send($"[{_time}] {(ev.Team == SpawnableFaction.ChaosWave ? ":red_car:" : ":helicopter:")} **지원**: {ev.Team}");
        }

        public void OnWarheadDetonating(DetonatingEventArgs ev)
        {
            Send($"[{_time}] :boom: **핵**: 폭발");
        }

        public void OnWarheadStarting(StartingEventArgs ev)
        {
            Send($"[{_time}] :boom: **핵**: 가동 시작 {(ev.Player != null ? $"- {ev.Player.Nickname}에 의해." : string.Empty)}");
        }

        public void OnWarheadStopping(StoppingEventArgs ev)
        {
            if (Warhead.IsLocked)
                return;

            Send($"[{_time}] :boom: **핵**: 가동 중지 {(ev.Player != null ? $"- {ev.Player.Nickname}에 의해." : string.Empty)}");
        }
    }
}