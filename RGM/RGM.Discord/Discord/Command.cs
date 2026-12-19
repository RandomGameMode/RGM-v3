using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Exiled.API.Features;
using RGM.API.Features;
using RGM.Discord.Variables;
using RGM.Variables;

namespace RGM.Discord.API.Discord
{
    internal class Command
    {
        private HttpListener _listener;
        private CancellationTokenSource _cts;

        public void OnEnabled()
        {
            OnDisabled();

            string prefix = Protocol.BotAPIServer?.Trim();
            if (string.IsNullOrWhiteSpace(prefix) || prefix.Contains("?"))
            {
                Log.Error($"[RGM.Discord] Invalid BotAPIServer prefix: '{Protocol.BotAPIServer}'. HttpListener will not start.");
                return;
            }

            if (!prefix.EndsWith("/", StringComparison.Ordinal))
                prefix += "/";

            try
            {
                _cts = new CancellationTokenSource();
                _listener = new HttpListener();
                _listener.Prefixes.Add(prefix);
                _listener.Start();

                Log.Info($"Listening on {prefix}");

                HttpListener listener = _listener;
                CancellationToken token = _cts.Token;
                _ = Task.Run(() => ListenLoopAsync(listener, token), token);
            }
            catch (Exception ex)
            {
                Log.Error($"[RGM.Discord] Failed to start HttpListener on '{prefix}': {ex}");
                OnDisabled();
            }
        }

        public void OnDisabled()
        {
            try
            {
                _cts?.Cancel();
            }
            catch (Exception ex)
            {
                Log.Error($"[RGM.Discord] Failed to cancel HttpListener token: {ex}");
            }

            try
            {
                if (_listener != null)
                {
                    if (_listener.IsListening)
                        _listener.Stop();

                    _listener.Close();
                }
            }
            catch (Exception ex)
            {
                Log.Error($"[RGM.Discord] Failed to close HttpListener: {ex}");
            }
            finally
            {
                _listener = null;
                _cts?.Dispose();
                _cts = null;
            }
        }

        private static async Task ListenLoopAsync(HttpListener listener, CancellationToken token)
        {
            while (!token.IsCancellationRequested && listener.IsListening)
            {
                try
                {
                    HttpListenerContext context = await listener.GetContextAsync().ConfigureAwait(false);
                    _ = Task.Run(() => HandleRequestAsync(context));
                }
                catch (ObjectDisposedException)
                {
                    break;
                }
                catch (HttpListenerException ex)
                {
                    if (token.IsCancellationRequested || !listener.IsListening)
                        break;

                    Log.Error($"[RGM.Discord] HttpListener error: {ex}");
                }
                catch (Exception ex)
                {
                    if (token.IsCancellationRequested || !listener.IsListening)
                        break;

                    Log.Error($"[RGM.Discord] Unexpected error in HttpListener loop: {ex}");
                }
            }

            if (!token.IsCancellationRequested)
                Log.Warn("[RGM.Discord] HttpListener loop stopped unexpectedly.");
        }

        public static string GetUserId(string discordId)
        {
            if (string.IsNullOrEmpty(discordId))
                return string.Empty;

            return Variable.DiscordIdToUserId.TryGetValue(discordId, out string userId) ? userId : string.Empty;
        }

        public static async Task RequestAsync(string requestBody, HttpListenerResponse response)
        {
            string content = WebUtility.UrlDecode((requestBody ?? string.Empty).Replace("data=", string.Empty));
            string[] values = content.Split(new[] { '/' });
            string result = "null";

            if (content.StartsWith("print", StringComparison.Ordinal))
            {
                if (values.Length > 1)
                    result = values[1];
            }
            else if (content.StartsWith("consolecommand", StringComparison.Ordinal))
            {
                result = Server.ExecuteCommand(values.Length > 1 ? values[1] ?? string.Empty : string.Empty);
            }
            else if (content.StartsWith("servercommand", StringComparison.Ordinal))
            {
                result = Server.ExecuteCommand("/" + (values.Length > 1 ? values[1] : string.Empty));
            }
            else if (content.StartsWith("status", StringComparison.Ordinal))
            {
                if (values.Length > 1 && values[1] == "players")
                    result = $"{Server.PlayerCount} / {Server.MaxPlayerCount}";
            }
            else if (content.StartsWith("update", StringComparison.Ordinal))
            {
                try
                {
                    const string pattern = @"\)\s(.*?)\s-";
                    List<string> matches = new List<string>();
                    string updateText = values.Length > 1 ? values[1] : string.Empty;

                    foreach (Match match in Regex.Matches(updateText, pattern))
                        matches.Add(match.Value);

                    result = string.Join("\n", matches);
                    foreach (Player player in Player.List)
                        player.AddBroadcast(10, Protocol.NewReleaseUpdateMessage);
                }
                catch (Exception ex)
                {
                    result = "Error: " + ex.Message;
                }
            }
            else if (content.StartsWith("currentmode", StringComparison.Ordinal))
            {
                result = Variable.CurrentMode == ModeType.None
                    ? "?"
                    : Variable.CurrentMode.GetModeData().Name +
                      (Variable.CurrentSubMode == ModeType.None ? string.Empty : " + " + Variable.CurrentSubMode.GetModeData().Name);
            }
            else if (content.StartsWith("uc", StringComparison.Ordinal))
            {
                if (values.Length > 3 && int.TryParse(values[2], out int index))
                {
                    string userId = values[1];
                    string value = values[3];

                    if (UsersManager.UsersCache.TryGetValue(userId, out List<string> userData) &&
                        index >= 0 && index < userData.Count)
                    {
                        if (!string.IsNullOrEmpty(value))
                        {
                            userData[index] = value;
                            UsersManager.SaveUsers();
                        }

                        result = userData[index] ?? string.Empty;
                    }
                }
            }
            else if (content.StartsWith("id", StringComparison.Ordinal))
            {
                if (values.Length > 3 && int.TryParse(values[2], out int index))
                {
                    string discordId = values[1];
                    string value = values[3];
                    string userId = GetUserId(discordId);

                    if (!string.IsNullOrEmpty(userId) &&
                        UsersManager.UsersCache.TryGetValue(userId, out List<string> userData) &&
                        index >= 0 && index < userData.Count)
                    {
                        if (!string.IsNullOrEmpty(value))
                        {
                            userData[index] = value;
                            UsersManager.SaveUsers();
                        }

                        result = userData[index] ?? string.Empty;
                    }
                }
            }
            else if (content.StartsWith("steamid", StringComparison.Ordinal))
            {
                if (values.Length > 1)
                    result = GetUserId(values[1]);
            }

            byte[] buffer = Encoding.UTF8.GetBytes(result ?? string.Empty);
            response.ContentLength64 = buffer.Length;
            response.ContentType = "application/json";
            await response.OutputStream.WriteAsync(buffer, 0, buffer.Length).ConfigureAwait(false);
        }

        private static async Task HandleRequestAsync(HttpListenerContext context)
        {
            HttpListenerRequest request = context.Request;
            HttpListenerResponse response = context.Response;

            try
            {
                if (request.HttpMethod == "POST")
                {
                    using (StreamReader reader = new StreamReader(request.InputStream, request.ContentEncoding ?? Encoding.UTF8))
                    {
                        string requestBody = await reader.ReadToEndAsync().ConfigureAwait(false);
                        await RequestAsync(requestBody, response).ConfigureAwait(false);
                    }
                }
                else if (request.HttpMethod == "GET")
                {
                    const string responseString = "<html><body><h1>Server is running</h1></body></html>";
                    byte[] buffer = Encoding.UTF8.GetBytes(responseString);
                    response.ContentLength64 = buffer.Length;
                    response.ContentType = "text/html";
                    await response.OutputStream.WriteAsync(buffer, 0, buffer.Length).ConfigureAwait(false);
                }
                else
                {
                    response.StatusCode = 405;
                }
            }
            catch (Exception ex)
            {
                Log.Error($"[RGM.Discord] Failed to handle HTTP request ({request.HttpMethod} {request.RawUrl}): {ex}");
                try
                {
                    response.StatusCode = 500;
                }
                catch
                {
                    // Response stream may already be closed or headers already sent.
                }
            }
            finally
            {
                try
                {
                    response.Close();
                }
                catch
                {
                    // Ignore close errors if client disconnected early.
                }
            }
        }
    }
}