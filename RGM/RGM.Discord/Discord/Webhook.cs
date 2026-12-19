using System;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using RGM.Discord.Variables;
using RGM.Discord.API.Databases;
using Exiled.API.Enums;	
using Exiled.Events.EventArgs.Player;
using Exiled.Events.EventArgs.Server;
using Exiled.Events.EventArgs.Warhead;
using Exiled.Events.Features;
using MEC;
using Mirror;
using Newtonsoft.Json;
using StringContent = System.Net.Http.StringContent;

namespace RGM.Discord.API.Discord
{
    public class Webhook
    {
          public static Webhook Instance;

  public static async void Send(string msg, string url = null, string filePath = null)
  {
    if (url == null)
      url = Protocol.WebhookURL;
    await Webhook._send(msg, url, filePath);
  }

  private static async Task _send(string message, string url, string filePath = null)
  {
    using (HttpClient client = new HttpClient())
    {
      if (string.IsNullOrEmpty(filePath))
      {
        var payload = new{ content = message };
        string json = JsonConvert.SerializeObject((object) payload);
        StringContent content = new StringContent(json, Encoding.UTF8, "application/json");
        HttpResponseMessage httpResponseMessage = await client.PostAsync(url, (HttpContent) content);
        payload = null;
        json = (string) null;
        content = (StringContent) null;
      }
      else
      {
        using (FileStream stream = new FileStream(filePath, FileMode.Open, FileAccess.Read))
        {
          using (MultipartFormDataContent form = new MultipartFormDataContent())
          {
            string fileName = Path.GetFileName(filePath);
            StreamContent fileContent = new StreamContent((Stream) stream);
            fileContent.Headers.ContentType = MediaTypeHeaderValue.Parse("application/octet-stream");
            form.Add((HttpContent) fileContent, "file", fileName);
            form.Add((HttpContent) new StringContent(message), "content");
            HttpResponseMessage httpResponseMessage = await client.PostAsync(url, (HttpContent) form);
            fileName = (string) null;
            fileContent = (StreamContent) null;
          }
        }
      }
    }
  }

  public string _time
  {
    get
    {
      DateTime dateTime = DateTime.Now;
      dateTime = dateTime.AddHours(0.0);
      return dateTime.ToString("hh:mm:ss tt").ToUpper();
    }
  }

  public void OnEnabled()
  {
    Webhook.Send($"[{this._time}] :white_check_mark: **라운드**: 라운드 준비 완료.");
    Exiled.Events.Handlers.Server.RoundStarted += new CustomEventHandler(this.OnRoundStarted);
    Exiled.Events.Handlers.Server.RoundEnded += new CustomEventHandler<RoundEndedEventArgs>(this.OnRoundEnded);
    Exiled.Events.Handlers.Player.Dying += new CustomEventHandler<DyingEventArgs>(this.OnDying);
    Exiled.Events.Handlers.Player.Handcuffing += new CustomEventHandler<HandcuffingEventArgs>(this.OnHandcuffing);
    Exiled.Events.Handlers.Player.Left += new CustomEventHandler<LeftEventArgs>(this.OnLeft);
    Exiled.Events.Handlers.Player.RemovingHandcuffs += new CustomEventHandler<RemovingHandcuffsEventArgs>(this.OnRemovingHandcuffs);
    Exiled.Events.Handlers.Player.Verified += new CustomEventHandler<VerifiedEventArgs>(this.OnVerified);
    Exiled.Events.Handlers.Warhead.Detonating += new CustomEventHandler<DetonatingEventArgs>(this.OnWarheadDetonating);
    Exiled.Events.Handlers.Warhead.Starting += new CustomEventHandler<StartingEventArgs>(this.OnWarheadStarting);
    Exiled.Events.Handlers.Warhead.Stopping += new CustomEventHandler<StoppingEventArgs>(this.OnWarheadStopping);
  }

  public void OnRoundStarted()
  {
    Timing.CallDelayed(0.5f, (Action) (() => Webhook.Send($"[{this._time}] :play_pause: **라운드**: 라운드 시작")));
  }

  public void OnRoundEnded(RoundEndedEventArgs ev)
  {
    Webhook.Send($"[{this._time}] :end: **라운드**: 라운드 종료. - {ev.LeadingTeam.ToString()}의 승리.");
  }

  public void OnDying(DyingEventArgs ev)
  {
    if (ev.Player == (Exiled.API.Features.Player) null || ((NetworkBehaviour) ev.Player.ReferenceHub).isLocalPlayer)
      return;
    if (ev.Attacker == (Exiled.API.Features.Player) null || ev.Player == ev.Attacker)
      Webhook.Send($"[{this._time}] :skull: **자살**: `{ev.Player.Nickname}` ({Trans.Role[ev.Player.Role.Type]}) | {ev.DamageHandler.Type}");
    else if (ev.Player.IsCuffed && !ev.Player.IsScp)
      Webhook.Send($"[{this._time}] :exclamation: **체포킬**: `{ev.Attacker.Nickname}` ({Trans.Role[ev.Attacker.Role.Type]}) -> `{ev.Player.Nickname}` ({Trans.Role[ev.Player.Role.Type]}) | {ev.DamageHandler.Type}\n체포자: `{ev.Player.Cuffer.Nickname}`");
    else
      Webhook.Send($"[{this._time}] :skull: **사살**: `{ev.Attacker.Nickname}` ({Trans.Role[ev.Attacker.Role.Type]}) -> `{ev.Player.Nickname}` ({Trans.Role[ev.Player.Role.Type]}) | {ev.DamageHandler.Type}");
  }

  public void OnHandcuffing(HandcuffingEventArgs ev)
  {
    if (((NetworkBehaviour) ev.Target.ReferenceHub).isLocalPlayer)
      return;
    Webhook.Send($"[{this._time}] :lock: **체포**: `{ev.Player.Nickname}` ({Trans.Role[ev.Player.Role.Type]}) -> `{ev.Target.Nickname}` ({Trans.Role[ev.Target.Role.Type]})");
  }

  public void OnLeft(LeftEventArgs ev)
  {
    if (ev.Player == (Exiled.API.Features.Player) null || ((NetworkBehaviour) ev.Player.ReferenceHub).isLocalPlayer)
      return;
    Webhook.Send($"[{this._time}] :busts_in_silhouette: **퇴장**: `{ev.Player.Nickname}` ({ev.Player.UserId} | {ev.Player.IPAddress})");
  }

  public void OnRemovingHandcuffs(RemovingHandcuffsEventArgs ev)
  {
    if (((NetworkBehaviour) ev.Target.ReferenceHub).isLocalPlayer)
      return;
    Webhook.Send($"[{this._time}] :unlock: **체포**: `{ev.Player.Nickname}` ({Trans.Role[ev.Player.Role.Type]}) -> `{ev.Target.Nickname}` ({Trans.Role[ev.Target.Role.Type]})");
  }

  public void OnVerified(VerifiedEventArgs ev)
  {
    if (((NetworkBehaviour) ev.Player.ReferenceHub).isLocalPlayer)
      return;
    Webhook.Send($"[{this._time}] :busts_in_silhouette: **접속**: `{ev.Player.Nickname}` ({ev.Player.UserId} | {ev.Player.IPAddress})");
  }

  public void OnSelectingRespawnTeam(SelectingRespawnTeamEventArgs ev)
  {
    Webhook.Send($"[{this._time}] {(ev.Team == SpawnableFaction.ChaosWave ? (object) ":red_car:" : (object) ":helicopter:")} **지원**: {ev.Team}");
  }

  public void OnWarheadDetonating(DetonatingEventArgs ev)
  {
    Webhook.Send($"[{this._time}] :boom: **핵**: 폭발");
  }

  public void OnWarheadStarting(StartingEventArgs ev)
  {
    Webhook.Send($"[{this._time}] :boom: **핵**: 가동 시작 {(ev.Player != (Exiled.API.Features.Player) null ? $"- {ev.Player.Nickname}에 의해." : string.Empty)}");
  }

  public void OnWarheadStopping(StoppingEventArgs ev)
  {
    if (Exiled.API.Features.Warhead.IsLocked)
      return;
    Webhook.Send($"[{this._time}] :boom: **핵**: 가동 중지 {(ev.Player != (Exiled.API.Features.Player) null ? $"- {ev.Player.Nickname}에 의해." : string.Empty)}");
  }
    }
}