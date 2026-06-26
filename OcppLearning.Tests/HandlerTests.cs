using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using OcppLearning.Ocpp;
using OcppLearning.Ocpp.Handlers;

namespace OcppLearning.Tests;

// Tests for individual handlers' reply payloads. Handlers that persist use an
// isolated in-memory document store.
public class HandlerTests
{
    private static OcppCall CallWith(string action, string payloadJson = "{}")
    {
        using var doc = JsonDocument.Parse(payloadJson);
        return new OcppCall("msg-1", action, doc.RootElement.Clone());
    }

    private static JsonElement ReplyOf(object payload)
        => JsonSerializer.SerializeToElement(payload, OcppMessageParser.JsonOptions);

    [Fact]
    public async Task BootNotification_IsAccepted_WithIntervalAndCurrentTime()
    {
        var handler = new BootNotificationHandler(TestSupport.NewStore(), TimeProvider.System,
            NullLogger<BootNotificationHandler>.Instance);
        var call = CallWith("BootNotification",
            """{"chargePointVendor": "Acme", "chargePointModel": "X1"}""");

        var reply = ReplyOf(await handler.HandleAsync("CP001", call, CancellationToken.None));

        Assert.Equal("Accepted", reply.GetProperty("status").GetString());
        Assert.True(reply.GetProperty("interval").GetInt32() > 0);
        Assert.True(DateTimeOffset.TryParse(reply.GetProperty("currentTime").GetString(), out _));
    }

    [Fact]
    public async Task Heartbeat_ReturnsCurrentTime()
    {
        var handler = new HeartbeatHandler(TimeProvider.System);
        var reply = ReplyOf(await handler.HandleAsync("CP001", CallWith("Heartbeat"), CancellationToken.None));

        Assert.True(DateTimeOffset.TryParse(reply.GetProperty("currentTime").GetString(), out _));
    }

    [Fact]
    public async Task Authorize_AcceptsTheTag()
    {
        var handler = new AuthorizeHandler(NullLogger<AuthorizeHandler>.Instance);
        var call = CallWith("Authorize", """{"idTag": "ABC123"}""");

        var reply = ReplyOf(await handler.HandleAsync("CP001", call, CancellationToken.None));

        Assert.Equal("Accepted", reply.GetProperty("idTagInfo").GetProperty("status").GetString());
    }

    [Fact]
    public async Task StartTransaction_AssignsAPositiveTransactionId()
    {
        var handler = new StartTransactionHandler(TestSupport.NewStore(), TimeProvider.System,
            NullLogger<StartTransactionHandler>.Instance);
        var call = CallWith("StartTransaction",
            """{"connectorId": 1, "idTag": "ABC123", "meterStart": 0, "timestamp": "2026-06-28T12:00:00Z"}""");

        var reply = ReplyOf(await handler.HandleAsync("CP001", call, CancellationToken.None));

        Assert.True(reply.GetProperty("transactionId").GetInt32() > 0);
        Assert.Equal("Accepted", reply.GetProperty("idTagInfo").GetProperty("status").GetString());
    }

    [Fact]
    public async Task StatusNotification_ReturnsEmptyObject()
    {
        var handler = new StatusNotificationHandler(TestSupport.NewStore(), TimeProvider.System,
            NullLogger<StatusNotificationHandler>.Instance);
        var call = CallWith("StatusNotification",
            """{"connectorId": 1, "status": "Available", "errorCode": "NoError"}""");

        var reply = ReplyOf(await handler.HandleAsync("CP001", call, CancellationToken.None));

        Assert.Equal(JsonValueKind.Object, reply.ValueKind);
        Assert.Empty(reply.EnumerateObject());
    }
}
