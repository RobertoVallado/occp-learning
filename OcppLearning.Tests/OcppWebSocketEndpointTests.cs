using System.Net.WebSockets;
using System.Text;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using OcppLearning.Ocpp;

namespace OcppLearning.Tests;

// End-to-end tests for the /ocpp/{chargePointId} WebSocket endpoint, using
// ASP.NET Core's in-memory TestServer (no real network/port needed).
//
// This proves the whole pipe works end to end: WebSocket upgrade, subprotocol,
// frame read, parse, route to a handler, reply, frame write.
public class OcppWebSocketEndpointTests : IClassFixture<TestAppFactory>
{
    private readonly TestAppFactory _factory;

    public OcppWebSocketEndpointTests(TestAppFactory factory) => _factory = factory;

    [Fact]
    public async Task BootNotification_GetsAcceptedCallResult_WithSameUniqueId()
    {
        var wsClient = _factory.Server.CreateWebSocketClient();
        wsClient.SubProtocols.Add("ocpp1.6");

        var uri = new Uri(_factory.Server.BaseAddress, "ocpp/CP001");
        using var socket = await wsClient.ConnectAsync(uri, CancellationToken.None);

        await SendAsync(socket, """[2, "msg-1", "BootNotification", {"chargePointVendor": "Acme", "chargePointModel": "X1"}]""");
        var reply = await ReceiveAsync(socket);

        var result = Assert.IsType<OcppCallResult>(OcppMessageParser.Parse(reply));
        Assert.Equal("msg-1", result.UniqueId);                // reply echoes the request id
        Assert.Equal("Accepted", result.Payload.GetProperty("status").GetString());
    }

    [Fact]
    public async Task UnknownAction_GetsNotImplementedCallError()
    {
        var wsClient = _factory.Server.CreateWebSocketClient();
        wsClient.SubProtocols.Add("ocpp1.6");

        var uri = new Uri(_factory.Server.BaseAddress, "ocpp/CP001");
        using var socket = await wsClient.ConnectAsync(uri, CancellationToken.None);

        // "Reset" is a CS->CP command we don't accept inbound, so it stays unimplemented.
        await SendAsync(socket, """[2, "msg-2", "Reset", {"type": "Soft"}]""");
        var reply = await ReceiveAsync(socket);

        var error = Assert.IsType<OcppCallError>(OcppMessageParser.Parse(reply));
        Assert.Equal(OcppErrorCodes.NotImplemented, error.ErrorCode);
    }

    [Fact]
    public async Task MalformedFrame_GetsCallError_NotACrash()
    {
        var wsClient = _factory.Server.CreateWebSocketClient();
        wsClient.SubProtocols.Add("ocpp1.6");

        var uri = new Uri(_factory.Server.BaseAddress, "ocpp/CP001");
        using var socket = await wsClient.ConnectAsync(uri, CancellationToken.None);

        await SendAsync(socket, "this is not ocpp");
        var reply = await ReceiveAsync(socket);

        var error = Assert.IsType<OcppCallError>(OcppMessageParser.Parse(reply));
        Assert.Equal(OcppErrorCodes.ProtocolError, error.ErrorCode);
    }

    private static Task SendAsync(WebSocket socket, string text)
        => socket.SendAsync(Encoding.UTF8.GetBytes(text), WebSocketMessageType.Text, true, CancellationToken.None);

    private static async Task<string> ReceiveAsync(WebSocket socket)
    {
        var buffer = new byte[8192];
        var result = await socket.ReceiveAsync(buffer, CancellationToken.None);
        return Encoding.UTF8.GetString(buffer, 0, result.Count);
    }
}
