namespace OcppLearning.Ocpp.Handlers;

/// <summary>
/// Handles Heartbeat - a periodic "I'm still here" ping the charge point sends
/// every `interval` seconds (the interval we gave it in BootNotification). The
/// only thing we return is the current server time so it can keep its clock in
/// sync. The request payload is empty.
/// </summary>
public class HeartbeatHandler : IOcppMessageHandler
{
    private readonly TimeProvider _clock;

    public HeartbeatHandler(TimeProvider clock) => _clock = clock;

    public string Action => "Heartbeat";

    public Task<object> HandleAsync(string chargePointId, OcppCall call, CancellationToken ct)
    {
        object response = new { currentTime = OcppTime.Format(_clock.GetUtcNow()) };
        return Task.FromResult(response);
    }
}
