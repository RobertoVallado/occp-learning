using OcppLearning.Data;
using OcppLearning.Documents;

namespace OcppLearning.Ocpp.Handlers;

/// <summary>
/// Handles StartTransaction - a charging session begins. We insert a new
/// transaction document; LiteDB assigns its auto-increment "_id", which becomes
/// the OCPP transactionId we return (the charge point quotes it back later).
/// Response: { transactionId, idTagInfo: { status } }.
/// </summary>
public class StartTransactionHandler : IOcppMessageHandler
{
    private readonly DocumentStore _store;
    private readonly TimeProvider _clock;
    private readonly ILogger<StartTransactionHandler> _logger;

    public StartTransactionHandler(DocumentStore store, TimeProvider clock, ILogger<StartTransactionHandler> logger)
    {
        _store = store;
        _clock = clock;
        _logger = logger;
    }

    public string Action => "StartTransaction";

    public Task<object> HandleAsync(string chargePointId, OcppCall call, CancellationToken ct)
    {
        var now = _clock.GetUtcNow().UtcDateTime;
        var idTag = call.Payload.GetStringOrNull("idTag");

        var transaction = new TransactionDocument
        {
            ChargePointId = chargePointId,
            ConnectorId = call.Payload.GetIntOrNull("connectorId") ?? 0,
            IdTag = idTag,
            MeterStart = call.Payload.GetIntOrNull("meterStart") ?? 0,
            StartedAt = call.Payload.GetDateTimeOrNull("timestamp") ?? now,
        };

        // Insert returns the generated _id (the transactionId).
        var id = _store.Transactions.Insert(transaction).AsInt32;

        _logger.LogInformation("StartTransaction from '{ChargePointId}': idTag={IdTag} -> transactionId={TransactionId}",
            chargePointId, idTag, id);

        return Task.FromResult<object>(new
        {
            transactionId = id,
            idTagInfo = new { status = "Accepted" },
        });
    }
}
