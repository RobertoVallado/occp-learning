using OcppLearning.Data;

namespace OcppLearning.Ocpp.Handlers;

/// <summary>
/// Handles BootNotification - the first thing a charge point sends after it
/// connects. It introduces itself (vendor/model); we record those details on the
/// charge point document and answer with:
///   - status: "Accepted"  (we admit every station - this is a POC)
///   - interval: how often it should Heartbeat, in seconds
///   - currentTime: our clock, so it can sync its time
/// </summary>
public class BootNotificationHandler : IOcppMessageHandler
{
    public const int HeartbeatIntervalSeconds = 60;

    private readonly DocumentStore _store;
    private readonly TimeProvider _clock;
    private readonly ILogger<BootNotificationHandler> _logger;

    public BootNotificationHandler(DocumentStore store, TimeProvider clock, ILogger<BootNotificationHandler> logger)
    {
        _store = store;
        _clock = clock;
        _logger = logger;
    }

    public string Action => "BootNotification";

    public Task<object> HandleAsync(string chargePointId, OcppCall call, CancellationToken ct)
    {
        var now = _clock.GetUtcNow();
        var vendor = call.Payload.GetStringOrNull("chargePointVendor");
        var model = call.Payload.GetStringOrNull("chargePointModel");
        _logger.LogInformation("BootNotification from '{ChargePointId}': vendor={Vendor}, model={Model}",
            chargePointId, vendor, model);

        // The processor already created the charge point document; update its
        // details. (Load → modify → save: a document store has no change tracking.)
        var col = _store.ChargePoints;
        var cp = col.FindById(chargePointId);
        if (cp is not null)
        {
            cp.Vendor = vendor;
            cp.Model = model;
            cp.LastBootAt = now.UtcDateTime;
            col.Update(cp);
        }

        object response = new
        {
            status = "Accepted",
            interval = HeartbeatIntervalSeconds,
            currentTime = OcppTime.Format(now),
        };
        return Task.FromResult(response);
    }
}
