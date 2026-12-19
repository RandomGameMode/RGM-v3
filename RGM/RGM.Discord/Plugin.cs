using System;
using Exiled.API.Features;
using MEC;
using RGM.Discord.API.Discord;
using RGM.Discord.IEnumerators;
using RGM.Discord.Variables;

namespace RGM.Discord
{
    public class Plugin : Plugin<Config>
    {
        public static Plugin Instance;

        public override string Name => nameof(DiscordInteraction);

        public override string Author => "GoldenPig1205, Edited by babycat_offical";

        public override Version Version => new Version(1, 1, 4);

        public override Version RequiredExiledVersion => new Version(9, 15, 4, 0);

        public override void OnEnabled()
        {
            Instance = this;
            base.OnEnabled();
            Protocol.WebhookURL = this.Config.WebhookURL;
            Protocol.BotAPIServer = this.Config.BotAPIServer;
            Protocol.NewReleaseUpdateMessage = this.Config.NewReleaseUpdateMessage;
            new Webhook().OnEnabled();
            new Command().OnEnabled();
            Timing.RunCoroutine(ServerManagers.SendHeartbeat());
        }
        public override void OnDisabled()
        {
            base.OnDisabled();
            DiscordInteraction.DiscordInteraction.Instance = null;
        }
    }
}