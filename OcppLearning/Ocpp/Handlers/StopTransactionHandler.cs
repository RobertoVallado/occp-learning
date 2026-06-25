using OcppLearning.Data;

namespace OcppLearning.Ocpp.Handlers;

/// <summary>
/// Handles StopTransaction - a session ends. We load the matching transaction
/// document and fill in the final meter reading, stop time, and reason.
/// Response: { idTagInfo: { status } }.
/// </summary>
public class StopTransactionHandler : IOcppMessageHandler
{
    private readonly DocumentStore _store;
    private readonly TimeProvider _clock;
    private readonly ILogger<StopTransactionHandler> _logger;

    public StopTransactionHandler(DocumentStore store, TimeProvider clock, ILogger<StopTransactionHandler> logger)
    {
        _store = store;
        _clock = clock;
        _logger = logger;
    }

    public string Action => "StopTransaction";

    public Task<object> HandleAsync(string chargePointId, OcppCall call, CancellationToken ct)
    {
        var transactionId = call.Payload.GetIntOrNull("transactionId");
        _logger.LogInformation("StopTransaction from '{ChargePointId}': transactionId={TransactionId}",
            chargePointId, transactionId);

        if (transactionId is not null)
        {
            var col = _store.Transactions;
            var tx = col.FindById(transactionId.Value);
            if (tx is not null)
            {
                tx.MeterStop = call.Payload.GetIntOrNull("meterStop");
                tx.StoppedAt = call.Payload.GetDateTimeOrNull("timestamp") ?? _clock.GetUtcNow().UtcDateTime;
                tx.StopReason = call.Payload.GetStringOrNull("reason");
                col.Update(tx);
            }
        }

        return Task.FromResult<object>(new { idTagInfo = new { status = "Accepted" } });
    }
}
