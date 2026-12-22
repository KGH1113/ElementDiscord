using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace ElementDiscord.Discord.Ipc;

// Discord's RPC over one pipe, on the connection's worker: commands that wait for their own answer, and the events
// that come in between. Every answer is checked: an error becomes an RpcError.
internal sealed class RpcClient : IDisposable
{
  private const int CommandTimeoutMs = 10000;
  private const int StepMs = 20;

  private readonly IIpcPipe _pipe;
  private readonly Action<string, JToken> _event;
  private readonly Func<bool> _stopping;
  private readonly FrameCodec _codec = new();
  private readonly byte[] _buffer = new byte[16 * 1024];
  private int _nonce;

  // arrived: an event's name and data, during any call here.
  public RpcClient(IIpcPipe pipe, Action<string, JToken> arrived, Func<bool> stopping)
  {
    _pipe = pipe;
    _event = arrived;
    _stopping = stopping;
  }

  // Discord greets an app it knows with READY and closes on any other.
  public void Handshake(string clientId)
  {
    Send(IpcFrame.Handshake, new JObject { ["v"] = 1, ["client_id"] = clientId });
    Await("HANDSHAKE", message => Text(message, "evt") == "READY");
  }

  // The answer's data; never null.
  public JToken Command(string command, JObject args = null, string subject = null)
  {
    string nonce = (++_nonce).ToString(CultureInfo.InvariantCulture);
    var request = new JObject
    {
      ["cmd"] = command,
      ["nonce"] = nonce,
      ["args"] = args ?? new JObject(),
    };
    if (subject != null)
      request["evt"] = subject;
    Send(IpcFrame.Message, request);
    JObject answer = Await(command, message => Text(message, "nonce") == nonce);
    return answer["data"] ?? new JObject();
  }

  // Hands over the events that have come, waiting a moment for the first.
  public void Pump(int waitMs = StepMs)
  {
    Receive(waitMs);
    while (Next() is { } message)
      Dispatch(message);
  }

  public void Dispose() => _pipe.Dispose();

  private JObject Await(string what, Func<JObject, bool> isAnswer)
  {
    var clock = Stopwatch.StartNew();
    while (true)
    {
      while (Next() is { } message)
      {
        bool answer = isAnswer(message);
        // An error without a nonce, as a failed handshake gives, also answers what is being waited for.
        if (Text(message, "evt") == "ERROR" && (answer || Text(message, "nonce").Length == 0))
          throw Error(what, message["data"]);
        if (answer)
          return message;
        Dispatch(message);
      }
      if (_stopping())
        throw new OperationCanceledException();
      if (clock.ElapsedMilliseconds > CommandTimeoutMs)
        throw new IOException("Discord did not answer " + what + ".");
      Receive(StepMs);
    }
  }

  // The next message already received; pings are answered on the way. Null when there is none.
  private JObject Next()
  {
    while (_codec.TryTake(out IpcFrame frame))
    {
      if (frame.Kind == IpcFrame.Ping)
      {
        Write(new IpcFrame(IpcFrame.Pong, frame.Json));
        continue;
      }
      if (frame.Kind == IpcFrame.Pong)
        continue;
      JObject message = Parse(frame.Json);
      if (frame.Kind == IpcFrame.Close)
        throw new RpcError("CLOSE", Code(message), Text(message, "message"), closed: true);
      return message;
    }
    return null;
  }

  private void Dispatch(JObject message)
  {
    if (Text(message, "cmd") == "DISPATCH")
      _event(Text(message, "evt"), message["data"] ?? new JObject());
  }

  private void Receive(int waitMs)
  {
    int count = _pipe.Read(_buffer, waitMs);
    if (count > 0)
      _codec.Add(_buffer, count);
  }

  private void Send(int kind, JObject message) => Write(new IpcFrame(kind, message.ToString(Formatting.None)));

  private void Write(IpcFrame frame)
  {
    byte[] data = FrameCodec.Encode(frame);
    _pipe.Write(data, data.Length);
  }

  private static JObject Parse(string json)
  {
    try
    {
      // Dates stay text: a message may be nothing but one.
      using var reader = new JsonTextReader(new StringReader(json)) { DateParseHandling = DateParseHandling.None };
      return JObject.Load(reader);
    }
    catch (JsonException error)
    {
      throw new IOException("Discord sent something that is not JSON.", error);
    }
  }

  private static RpcError Error(string what, JToken data) => new(what, Code(data), Text(data, "message"));

  private static int Code(JToken data) =>
    (data as JObject)?["code"] is JValue { Type: JTokenType.Integer } code ? (int)code : 0;

  private static string Text(JToken data, string name) =>
    (data as JObject)?[name] is JValue { Type: JTokenType.String } value ? (string)value : "";
}
