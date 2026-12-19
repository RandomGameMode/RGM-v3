using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using RGM.Discord.Variables;
using Exiled.API.Features;
using Newtonsoft.Json;
using RGM.API.Features;
using RGM.Variables;

namespace RGM.Discord.API.Discord
{
    internal class Command
    {
          public void OnEnabled() => Task.WhenAll(Command.Main());

  private static async Task Main()
  {
    try
    {
      HttpListener listener = new HttpListener();
      listener.Prefixes.Add(Protocol.BotAPIServer);
      listener.Start();
      Log.Info("Listening on " + Protocol.BotAPIServer);
      while (true)
      {
        HttpListenerContext context = await listener.GetContextAsync();
        Task.Run((Func<Task>) (() => Command.HandleRequest(context)));
      }
    }
    catch (Exception ex)
    {
      Log.Error(ex.ToString());
    }
  }

  public static string GetUserId(string discordId)
  {
    return Variable.DiscordIdToUserId.ContainsKey(discordId) ? Variable.DiscordIdToUserId[discordId] : "";
  }

  public static async void Request(string requestBody, HttpListenerResponse response)
  {
    string Content = WebUtility.UrlDecode(requestBody.Replace("data=", ""));
    string[] Value = Content.Split('/');
    string result = "null";
    if (Content.StartsWith("print"))
      result = Value[1];
    else if (Content.StartsWith("consolecommand"))
      result = Server.ExecuteCommand(Value[1] ?? "");
    else if (Content.StartsWith("servercommand"))
      result = Server.ExecuteCommand("/" + Value[1]);
    else if (Content.StartsWith("status"))
    {
      if (Value[1] == "players")
        result = $"{Server.PlayerCount} / {Server.MaxPlayerCount}";
    }
    else if (Content.StartsWith("update"))
    {
      try
      {
        string pattern = "\\)\\s(.*?)\\s-";
        List<string> matches = new List<string>();
        foreach (Match match in Regex.Matches(Value[1], pattern))
          matches.Add(match.Value);
        result = string.Join("\n", (IEnumerable<string>) matches);
        foreach (Player player in (IEnumerable<Player>) Player.List)
          player.AddBroadcast((ushort) 10, Protocol.NewReleaseUpdateMessage);
        pattern = (string) null;
        matches = (List<string>) null;
      }
      catch (Exception ex)
      {
        result = "Error: " + ex.Message;
      }
    }
    else if (Content.StartsWith("currentmode"))
      result = Variable.CurrentMode == 0 ? "?" : Variable.CurrentMode.GetModeData().Name + (Variable.CurrentSubMode == ModeType.None ? "" : " + " + Variable.CurrentSubMode.GetModeData().Name);
    else if (Content.StartsWith("uc"))
    {
      string userId = Value[1];
      int index = int.Parse(Value[2]);
      string value = Value[3];
      if (value == "")
      {
        result = UsersManager.UsersCache[userId][index] ?? "";
      }
      else
      {
        UsersManager.UsersCache[userId][index] = value;
        UsersManager.SaveUsers();
        result = UsersManager.UsersCache[userId][index] ?? "";
      }
      userId = (string) null;
      value = (string) null;
    }
    else if (Content.StartsWith("id"))
    {
      string discordId = Value[1];
      int index = int.Parse(Value[2]);
      string value = Value[3];
      string userId = Command.GetUserId(discordId);
      if (value == "")
      {
        result = UsersManager.UsersCache[userId][index] ?? "";
      }
      else
      {
        UsersManager.UsersCache[userId][index] = value;
        UsersManager.SaveUsers();
        result = UsersManager.UsersCache[userId][index] ?? "";
      }
      discordId = (string) null;
      value = (string) null;
      userId = (string) null;
    }
    else if (Content.StartsWith("steamid"))
      result = Command.GetUserId(Value[1]);
    response.ContentLength64 = (long) Encoding.UTF8.GetByteCount(result);
    response.ContentType = "application/json";
    await response.OutputStream.WriteAsync(Encoding.UTF8.GetBytes(result), 0, Encoding.UTF8.GetByteCount(result));
  }

  private static async Task HandleRequest(HttpListenerContext context)
  {
    HttpListenerRequest request = context.Request;
    HttpListenerResponse response = context.Response;
    if (request.HttpMethod == "POST")
    {
      using (StreamReader reader = new StreamReader(request.InputStream, request.ContentEncoding))
      {
        string requestBody = await reader.ReadToEndAsync();
        Command.Request(requestBody, response);
        requestBody = (string) null;
      }
    }
    else if (request.HttpMethod == "GET")
    {
      string responseString = "<html><body><h1>Server is running</h1></body></html>";
      byte[] buffer = Encoding.UTF8.GetBytes(responseString);
      response.ContentLength64 = (long) buffer.Length;
      response.ContentType = "text/html";
      await response.OutputStream.WriteAsync(buffer, 0, buffer.Length);
      responseString = (string) null;
      buffer = (byte[]) null;
    }
    else
      response.StatusCode = 405;
    response.Close();
  }

  private static string SimpleJsonSerializer(object obj)
  {
    if (obj == null)
      return "null";
    Type type = obj.GetType();
    if (type == typeof (string))
      return $"\"{obj}\"";
    if (type.IsPrimitive)
      return obj.ToString();
    if (type.IsArray)
    {
      Array array = (Array) obj;
      List<string> values = new List<string>();
      foreach (object obj1 in array)
        values.Add(Command.SimpleJsonSerializer(obj1));
      return $"[{string.Join(",", (IEnumerable<string>) values)}]";
    }
    PropertyInfo[] properties = type.GetProperties();
    List<string> values1 = new List<string>();
    foreach (PropertyInfo propertyInfo in properties)
    {
      object obj2 = propertyInfo.GetValue(obj);
      values1.Add($"\"{propertyInfo.Name}\":{Command.SimpleJsonSerializer(obj2)}");
    }
    return $"{{{string.Join(",", (IEnumerable<string>) values1)}}}";
  }

  private static Dictionary<string, object> DeserializeJson(string jsonData)
  {
    return JsonConvert.DeserializeObject<Dictionary<string, object>>(jsonData);
  }
    }
}