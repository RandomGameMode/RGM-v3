using System;
using System.Linq;
using System.Reflection;
using Exiled.API.Features;

namespace RGM.API.Features
{
    public static class DiscordWebhookManager
    {
        private sealed class WebhookTarget
        {
            public WebhookTarget(string assemblyName, string pluginTypeName, string webhookTypeName)
            {
                AssemblyName = assemblyName;
                PluginTypeName = pluginTypeName;
                WebhookTypeName = webhookTypeName;
            }

            public string AssemblyName { get; }
            public string PluginTypeName { get; }
            public string WebhookTypeName { get; }
        }

        private static readonly WebhookTarget[] Targets =
        {
            new("RGM.Discord", "RGM.Discord.Plugin", "RGM.Discord.API.Discord.Webhook"),
            new("DiscordInteraction", "DiscordInteraction.DiscordInteraction", "DiscordInteraction.Discord.Webhook"),
        };

        private const string SendMethodName = "Send";

        private static readonly object SyncRoot = new();
        private static bool _searched;
        private static bool _loggedUnavailable;
        private static Action<string, string, string> _sendDelegate;
        private static FieldInfo _pluginInstanceField;

        static DiscordWebhookManager()
        {
            AppDomain.CurrentDomain.AssemblyLoad += OnAssemblyLoad;
        }

        public static bool IsAvailable => TryResolve(out _);

        public static bool Send(string msg, string url = null, string filePath = null)
        {
            if (!TryResolve(out var send))
                return false;

            try
            {
                send(msg, url, filePath);
                return true;
            }
            catch (Exception e)
            {
                Log.Error($"[RGM] Discord webhook send failed: {e}");
                return false;
            }
        }

        private static void OnAssemblyLoad(object sender, AssemblyLoadEventArgs args)
        {
            string loadedName;
            try
            {
                loadedName = args?.LoadedAssembly?.GetName().Name;
            }
            catch
            {
                return;
            }

            if (!Targets.Any(t => string.Equals(loadedName, t.AssemblyName, StringComparison.OrdinalIgnoreCase)))
                return;

            lock (SyncRoot)
            {
                _searched = false;
                _sendDelegate = null;
                _pluginInstanceField = null;
            }
        }

        private static bool TryResolve(out Action<string, string, string> send)
        {
            Action<string, string, string> candidate;
            FieldInfo pluginInstanceField;

            lock (SyncRoot)
            {
                if (!_searched)
                {
                    _searched = true;
                    ResolveLocked();
                }

                candidate = _sendDelegate;
                pluginInstanceField = _pluginInstanceField;
            }

            if (candidate == null)
            {
                send = null;
                return false;
            }

            if (pluginInstanceField != null)
            {
                try
                {
                    if (pluginInstanceField.GetValue(null) == null)
                    {
                        send = null;
                        return false;
                    }
                }
                catch (Exception e)
                {
                    Log.Error($"[RGM] Failed to check Discord plugin state: {e}");
                    send = null;
                    return false;
                }
            }

            send = candidate;
            return true;
        }

        private static void ResolveLocked()
        {
            Assembly[] loadedAssemblies = AppDomain.CurrentDomain.GetAssemblies();

            foreach (WebhookTarget target in Targets)
            {
                Assembly assembly = loadedAssemblies.FirstOrDefault(a =>
                {
                    try
                    {
                        return string.Equals(a.GetName().Name, target.AssemblyName, StringComparison.OrdinalIgnoreCase);
                    }
                    catch
                    {
                        return false;
                    }
                });

                if (assembly == null)
                    continue;

                try
                {
                    Type webhookType = assembly.GetType(target.WebhookTypeName, throwOnError: false);
                    MethodInfo sendMethod = webhookType?.GetMethod(
                        SendMethodName,
                        BindingFlags.Public | BindingFlags.Static,
                        binder: null,
                        types: [typeof(string), typeof(string), typeof(string)],
                        modifiers: null);

                    if (sendMethod == null)
                    {
                        Log.Warn($"[RGM] Failed to locate {target.WebhookTypeName}.{SendMethodName}(string, string, string) in {assembly.FullName}.");
                        continue;
                    }

                    _sendDelegate = (Action<string, string, string>)Delegate.CreateDelegate(
                        typeof(Action<string, string, string>),
                        sendMethod);

                    Type pluginType = assembly.GetType(target.PluginTypeName, throwOnError: false);
                    _pluginInstanceField = pluginType?.GetField("Instance", BindingFlags.Public | BindingFlags.Static);
                    return;
                }
                catch (Exception e)
                {
                    Log.Error($"[RGM] Failed to bind {target.AssemblyName} webhook: {e}");
                    _sendDelegate = null;
                    _pluginInstanceField = null;
                }
            }

            if (!_loggedUnavailable)
            {
                _loggedUnavailable = true;
                Log.Debug("[RGM] RGM.Discord.dll / DiscordInteraction.dll is not loaded. Discord webhook calls will be skipped.");
            }
        }
    }
}
