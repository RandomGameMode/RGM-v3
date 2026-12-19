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

        private Webhook _webhook;
        private Command _command;
        private CoroutineHandle _heartbeatCoroutine;

        public override string Name => "DiscordInteraction";

        public override string Author => "GoldenPig1205, Edited by babycat_offical";

        public override Version Version => new Version(1, 1, 4);

        public override Version RequiredExiledVersion => new Version(10, 0, 0, 0);

        public override void OnEnabled()
        {
            Instance = this;
            base.OnEnabled();

            Protocol.WebhookURL = Config.WebhookURL;
            Protocol.BotAPIServer = Config.BotAPIServer;
            Protocol.NewReleaseUpdateMessage = Config.NewReleaseUpdateMessage;

            _webhook = new Webhook();
            _webhook.OnEnabled();

            _command = new Command();
            _command.OnEnabled();

            _heartbeatCoroutine = Timing.RunCoroutine(ServerManagers.SendHeartbeat());
        }

        public override void OnDisabled()
        {
            if (_heartbeatCoroutine.IsRunning)
                Timing.KillCoroutines(_heartbeatCoroutine);

            _command?.OnDisabled();
            _command = null;

            _webhook?.OnDisabled();
            _webhook = null;

            Instance = null;
            base.OnDisabled();
        }
    }
}