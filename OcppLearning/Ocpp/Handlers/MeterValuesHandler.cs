using System.Text.Json;
using OcppLearning.Data;
using OcppLearning.Documents;

namespace OcppLearning.Ocpp.Handlers;

/// <summary>
/// Handles MeterValues - periodic readings during a session. The payload nests
/// samples: meterValue[] each with a timestamp and a sampledValue[]. We flatten
/// every sample and APPEND it to the transaction document's embedded MeterValues
/// array. Response is empty {}.
/// </summary>
public class MeterValuesHandler : IOcppMessageHandler
{
    private readonly DocumentStore _store;
    private readonly TimeProvider _clock;
    private readonly ILogger<MeterValuesHandler> _logger;

    public MeterValuesHandler(DocumentStore store, TimeProvider clock, ILogger<MeterValuesHandler> logger)
    {
        _store = store;
        _clock = clock;
        _logger = logger;
    }

    public string Action => "MeterValues";

    public Task<object> HandleAsync(string chargePointId, OcppCall call, CancellationToken ct)
    {
        var transactionId = call.Payload.GetIntOrNull("transactionId");
        var samples = new List<MeterSample>();

        if (call.Payload.TryGetProperty("meterValue", out var meterValues)
            && meterValues.ValueKind == JsonValueKind.Array)
        {
            foreach (var mv in meterValues.EnumerateArray())
            {
                var timestamp = mv.GetDateTimeOrNull("timestamp") ?? _clock.GetUtcNow().UtcDateTime;
                if (mv.TryGetProperty("sampledValue", out var sampled) && sampled.ValueKind == JsonValueKind.Array)
                {
                    foreach (var s in sampled.EnumerateArray())
                    {
                        samples.Add(new MeterSample
                        {
                            Timestamp = timestamp,
                            Value = s.GetStringOrNull("value") ?? "",
                            Measurand = s.GetStringOrNull("measurand"),
                            Unit = s.GetStringOrNull("unit"),
                        });
                    }
                }
            }
        }

        _logger.LogInformation("MeterValues from '{ChargePointId}': {Count} sample(s) for transaction {TransactionId}",
            chargePointId, samples.Count, transactionId);

        // Append the samples to the owning transaction document.
        if (transactionId is not null && samples.Count > 0)
        {
            var col = _store.Transactions;
            var tx = col.FindById(transactionId.Value);
            if (tx is not null)
            {
                tx.MeterValues.AddRange(samples);
                col.Update(tx);
            }
        }

        return Task.FromResult<object>(new { });
    }
}
