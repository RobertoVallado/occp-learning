using OcppLearning.Data;
using OcppLearning.Documents;

namespace OcppLearning.Ocpp.Handlers;

/// <summary>
/// Handles StatusNotification - a connector changed state (Available, Charging,
/// Faulted …). We update the connector ENTRY EMBEDDED in the charge point
/// document (adding it if it's the first time we hear about that connector).
/// StatusNotification.conf is empty.
/// </summary>
public class StatusNotificationHandler : IOcppMessageHandler
{
    private readonly DocumentStore _store;
    private readonly TimeProvider _clock;
    private readonly ILogger<StatusNotificationHandler> _logger;

    public StatusNotificationHandler(DocumentStore store, TimeProvider clock, ILogger<StatusNotificationHandler> logger)
    {
        _store = store;
        _clock = clock;
        _logger = logger;
    }

    public string Action => "StatusNotification";

    public Task<object> HandleAsync(string chargePointId, OcppCall call, CancellationToken ct)
    {
        var connectorId = call.Payload.GetIntOrNull("connectorId") ?? 0;
        var status = call.Payload.GetStringOrNull("status") ?? "Unknown";
        var errorCode = call.Payload.GetStringOrNull("errorCode");
        _logger.LogInformation("StatusNotification from '{ChargePointId}' connector {ConnectorId}: {Status}",
            chargePointId, connectorId, status);

        var col = _store.ChargePoints;
        var cp = col.FindById(chargePointId);
        if (cp is not null)
        {
            var connector = cp.Connectors.FirstOrDefault(c => c.ConnectorId == connectorId);
            if (connector is null)
            {
                connector = new ConnectorState { ConnectorId = connectorId };
                cp.Connectors.Add(connector);
            }
            connector.Status = status;
            connector.ErrorCode = errorCode;
            connector.UpdatedAt = _clock.GetUtcNow().UtcDateTime;
            col.Update(cp); // save the whole document, embedded connectors and all
        }

        return Task.FromResult<object>(new { });
    }
}
