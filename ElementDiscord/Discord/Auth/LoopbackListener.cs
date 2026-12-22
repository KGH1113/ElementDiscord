using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using ElementDiscord.Chat;

namespace ElementDiscord.Discord.Auth;

// Waits on this device for the browser to come back from Discord's page, for one sign-in. Listens on 127.0.0.1
// only, and takes nothing but an answer that carries this sign-in's own state.
internal sealed class LoopbackListener : IDisposable
{
  private const int MaxHead = 16 * 1024;
  private const int ClientTimeoutMs = 2000;
  private const int StepMs = 40;
  private readonly TcpListener _listener;

  public LoopbackListener(int port = DiscordApp.Port)
  {
    _listener = new TcpListener(IPAddress.Loopback, port);
    try
    {
      _listener.Start();
    }
    catch (SocketException error)
    {
      throw new DiscordFailure(ConnectionState.PortBusy, "Port " + port + " is taken: " + error.SocketErrorCode);
    }
  }

  public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;

  // The sign-in's code.
  public string WaitForCode(string state, int timeoutMs, CancellationToken cancel)
  {
    var clock = Stopwatch.StartNew();
    while (clock.ElapsedMilliseconds < timeoutMs)
    {
      cancel.ThrowIfCancellationRequested();
      if (!_listener.Pending())
      {
        cancel.WaitHandle.WaitOne(StepMs);
        continue;
      }
      try
      {
        using TcpClient client = _listener.AcceptTcpClient();
        client.ReceiveTimeout = client.SendTimeout = ClientTimeoutMs;
        if (Serve(client.GetStream(), state) is { } code)
          return code;
      }
      catch (Exception error) when (error is IOException or SocketException)
      {
        // A browser may open a connection it never uses.
      }
    }
    throw new DiscordFailure(ConnectionState.SignInTimedOut, "Nobody finished signing in.");
  }

  public void Dispose() => _listener.Stop();

  // Null when this was not the answer.
  private static string Serve(Stream stream, string state)
  {
    string head = ReadHead(stream);
    bool korean = head.IndexOf("\nAccept-Language: ko", StringComparison.OrdinalIgnoreCase) >= 0;
    string[] request = head.Split(new[] { ' ' }, 3);
    int mark = request.Length == 3 ? request[1].IndexOf('?') : -1;
    if (mark < 0 || request[0] != "GET" || request[1].Substring(0, mark) != DiscordApp.RedirectPath)
    {
      Respond(stream, "404 Not Found", "");
      return null;
    }
    Dictionary<string, string> query = Query(request[1].Substring(mark + 1));
    query.TryGetValue("state", out string returned);
    if (returned != state)
    {
      Respond(stream, "400 Bad Request", SignInPage.Stale(korean));
      return null;
    }
    if (query.TryGetValue("code", out string code) && code.Length != 0)
    {
      Respond(stream, "200 OK", SignInPage.Done(korean));
      return code;
    }
    Respond(stream, "200 OK", SignInPage.Denied(korean));
    query.TryGetValue("error", out string error);
    throw new DiscordFailure(
      error == "access_denied" ? ConnectionState.SignInDenied : ConnectionState.BadApp,
      "Discord refused the sign-in: " + ChatText.Clean(error, 80)
    );
  }

  private static string ReadHead(Stream stream)
  {
    var buffer = new byte[MaxHead];
    int count = 0;
    while (count < buffer.Length)
    {
      int read = stream.Read(buffer, count, buffer.Length - count);
      if (read <= 0)
        break;
      count += read;
      string head = Encoding.ASCII.GetString(buffer, 0, count);
      if (head.Contains("\r\n\r\n"))
        return head;
    }
    return "";
  }

  private static Dictionary<string, string> Query(string text)
  {
    var result = new Dictionary<string, string>();
    foreach (string pair in text.Split('&'))
    {
      int equals = pair.IndexOf('=');
      if (equals > 0)
        result[WebUtility.UrlDecode(pair.Substring(0, equals))] = WebUtility.UrlDecode(pair.Substring(equals + 1));
    }
    return result;
  }

  private static void Respond(Stream stream, string status, string html)
  {
    byte[] body = Encoding.UTF8.GetBytes(html);
    byte[] head = Encoding.ASCII.GetBytes(
      "HTTP/1.1 " + status + "\r\nContent-Type: text/html; charset=utf-8\r\nCache-Control: no-store\r\n"
        + "Referrer-Policy: no-referrer\r\nConnection: close\r\nContent-Length: " + body.Length + "\r\n\r\n"
    );
    stream.Write(head, 0, head.Length);
    stream.Write(body, 0, body.Length);
    stream.Flush();
  }
}
