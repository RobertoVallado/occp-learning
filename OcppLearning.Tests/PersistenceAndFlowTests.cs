using System.Linq;
using System.Text.Json;
using OcppLearning.Ocpp;

namespace OcppLearning.Tests;

// Drives the whole pipeline (processor + router + handlers + LiteDB document
// store) against an in-memory database: persistence, the audit log, and the
// transaction happy path.
public class PersistenceAndFlowTests
{
    private static string Call(string action, string payloadJson)
        => OcppMessageParser.SerializeCall("id-1", action, JsonSerializer.Deserialize<object>(payloadJson)!);

    // --- persistence + audit log --------------------------------------------

    [Fact]
    public async Task BootNotification_PersistsChargePointDocument_AndAuditsBothFrames()
    {
        var store = TestSupport.NewStore();
        var processor = TestSupport.NewProcessor(store, TimeProvider.System);

        await processor.ProcessAsync("CP001",
            Call("BootNotification", """{"chargePointVendor":"Acme","chargePointModel":"X1"}"""),
            CancellationToken.None);

        var cp = store.ChargePoints.FindAll().Single();
        Assert.Equal("CP001", cp.Id);
        Assert.Equal("Acme", cp.Vendor);
        Assert.NotNull(cp.LastBootAt);

        var logs = store.Messages.FindAll().OrderBy(m => m.Timestamp).ToList();
        Assert.Equal(2, logs.Count);                 // inbound CALL + outbound CALLRESULT
        Assert.Equal("In", logs[0].Direction);
        Assert.Equal("BootNotification", logs[0].Action);
        Assert.Equal(3, logs[1].MessageType);        // CALLRESULT
    }

    [Fact]
    public async Task SecondBoot_UpdatesDocument_DoesNotDuplicate()
    {
        var store = TestSupport.NewStore();
        var processor = TestSupport.NewProcessor(store, TimeProvider.System);

        await processor.ProcessAsync("CP001", Call("BootNotification", """{"chargePointVendor":"Acme","chargePointModel":"X1"}"""), default);
        await processor.ProcessAsync("CP001", Call("BootNotification", """{"chargePointVendor":"Acme","chargePointModel":"X2"}"""), default);

        Assert.Equal(1, store.ChargePoints.Count());
        Assert.Equal("X2", store.ChargePoints.FindAll().Single().Model);
    }

    [Fact]
    public async Task MalformedFrame_IsStillAudited_AndAnsweredWithCallError()
    {
        var store = TestSupport.NewStore();
        var processor = TestSupport.NewProcessor(store, TimeProvider.System);

        var reply = await processor.ProcessAsync("CP001", "this is not ocpp", default);

        var error = Assert.IsType<OcppCallError>(OcppMessageParser.Parse(reply!));
        Assert.Equal(OcppErrorCodes.ProtocolError, error.ErrorCode);

        var logs = store.Messages.FindAll().OrderBy(m => m.Timestamp).ToList();
        Assert.Equal(2, logs.Count);
        Assert.Null(logs[0].MessageType);            // unparseable inbound frame
        Assert.Equal(4, logs[1].MessageType);        // CALLERROR
    }

    [Fact]
    public async Task StatusNotification_EmbedsConnectorInChargePointDocument()
    {
        var store = TestSupport.NewStore();
        var processor = TestSupport.NewProcessor(store, TimeProvider.System);

        await processor.ProcessAsync("CP001", Call("BootNotification", """{"chargePointVendor":"A","chargePointModel":"B"}"""), default);
        await processor.ProcessAsync("CP001", Call("StatusNotification", """{"connectorId":1,"status":"Charging","errorCode":"NoError"}"""), default);

        var cp = store.ChargePoints.FindAll().Single();
        var connector = Assert.Single(cp.Connectors);     // embedded in the document
        Assert.Equal(1, connector.ConnectorId);
        Assert.Equal("Charging", connector.Status);
    }

    // --- full charging session ----------------------------------------------

    [Fact]
    public async Task FullSession_RecordsTransaction_WithEmbeddedMeterValues()
    {
        var store = TestSupport.NewStore();
        var processor = TestSupport.NewProcessor(store, TimeProvider.System);

        await processor.ProcessAsync("CP001", Call("BootNotification", """{"chargePointVendor":"A","chargePointModel":"B"}"""), default);
        await processor.ProcessAsync("CP001", Call("Authorize", """{"idTag":"TAG-1"}"""), default);

        var startReply = await processor.ProcessAsync("CP001",
            Call("StartTransaction", """{"connectorId":1,"idTag":"TAG-1","meterStart":1000,"timestamp":"2026-06-28T12:00:00Z"}"""),
            default);
        var txId = ((OcppCallResult)OcppMessageParser.Parse(startReply!)).Payload.GetProperty("transactionId").GetInt32();
        Assert.True(txId > 0);

        await processor.ProcessAsync("CP001",
            Call("MeterValues", $$"""{"connectorId":1,"transactionId":{{txId}},"meterValue":[{"timestamp":"2026-06-28T12:10:00Z","sampledValue":[{"value":"1500","measurand":"Energy.Active.Import.Register","unit":"Wh"}]}]}"""),
            default);

        await processor.ProcessAsync("CP001",
            Call("StopTransaction", $$"""{"transactionId":{{txId}},"meterStop":2000,"timestamp":"2026-06-28T12:30:00Z","reason":"Local"}"""),
            default);

        var tx = store.Transactions.FindAll().Single();
        Assert.Equal(1000, tx.MeterStart);
        Assert.Equal(2000, tx.MeterStop);
        Assert.NotNull(tx.StoppedAt);
        Assert.Equal("Local", tx.StopReason);
        Assert.Single(tx.MeterValues);                    // embedded reading
        Assert.Equal("TAG-1", tx.IdTag);
    }
}
