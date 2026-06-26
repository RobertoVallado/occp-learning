using System.Net.WebSockets;
using System.Text;

namespace OcppLearning.Ocpp;

/// <summary>
/// Handles the lifetime of a single charge-point WebSocket connection: read a
/// frame, process it, send any reply, repeat until the charge point disconnects.
///
/// This object is a singleton (it holds no per-connection state - the socket and
/// id are passed in). It just hands each inbound frame to the singleton
/// <see cref="OcppMessageProcessor"/>; LiteDB being thread-safe means no
/// per-message scoping is required.
/// </summary>
public class OcppWebSocketHandler
{
    private readonly OcppMessageProcessor _processor;
    private readonly ILogger<OcppWebSocketHandler> _logger;

    public OcppWebSocketHandler(OcppMessageProcessor processor, ILogger<OcppWebSocketHandler> logger)
    {
        _processor = processor;
        _logger = logger;
    }

    /// <summary>Pump messages for one connected charge point until it closes.</summary>
    public async Task HandleConnectionAsync(string chargePointId, WebSocket socket, CancellationToken ct)
    {
        _logger.LogInformation("Charge point '{ChargePointId}' connected", chargePointId);

        while (socket.State == WebSocketState.Open && !ct.IsCancellationRequested)
        {
            string? raw;
            try
            {
                raw = await ReceiveFullTextAsync(socket, ct);
            }
            catch (WebSocketException ex)
            {
                _logger.LogWarning(ex, "WebSocket error for '{ChargePointId}'", chargePointId);
                break;
            }

            if (raw is null)
                break; // charge point sent a close frame

            _logger.LogInformation("<= {ChargePointId}  {Frame}", chargePointId, raw);

            var reply = await _processor.ProcessAsync(chargePointId, raw, ct);

            if (reply is not null)
            {
                _logger.LogInformation("=> {ChargePointId}  {Frame}", chargePointId, reply);
                await SendTextAsync(socket, reply, ct);
            }
        }

        if (socket.State is WebSocketState.Open or WebSocketState.CloseReceived)
            await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "bye", CancellationToken.None);

        _logger.LogInformation("Charge point '{ChargePointId}' disconnected", chargePointId);
    }

    /// <summary>Read one complete text message, reassembling WebSocket fragments.</summary>
    private static async Task<string?> ReceiveFullTextAsync(WebSocket socket, CancellationToken ct)
    {
        var buffer = new byte[4096];
        using var ms = new MemoryStream();
        WebSocketReceiveResult result;
        do
        {
            result = await socket.ReceiveAsync(buffer, ct);
            if (result.MessageType == WebSocketMessageType.Close)
                return null;
            ms.Write(buffer, 0, result.Count);
        }
        while (!result.EndOfMessage);

        return Encoding.UTF8.GetString(ms.GetBuffer(), 0, (int)ms.Length);
    }

    private static Task SendTextAsync(WebSocket socket, string text, CancellationToken ct)
        => socket.SendAsync(Encoding.UTF8.GetBytes(text), WebSocketMessageType.Text, endOfMessage: true, ct);
}
