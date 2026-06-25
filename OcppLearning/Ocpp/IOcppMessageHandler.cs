namespace OcppLearning.Ocpp;

/// <summary>
/// One handler per OCPP action (BootNotification, Heartbeat, …).
///
/// A handler receives the incoming CALL and returns the object that becomes the
/// CALLRESULT payload. The router (see <see cref="OcppMessageRouter"/>) picks
/// the right handler by matching <see cref="Action"/> to the call's action name.
///
/// This is a common .NET pattern: define a small interface, register many
/// implementations, and let dependency injection hand you all of them.
/// </summary>
public interface IOcppMessageHandler
{
    /// <summary>The OCPP action this handler answers, e.g. "BootNotification".</summary>
    string Action { get; }

    /// <summary>Produce the reply payload for one call from a charge point.</summary>
    Task<object> HandleAsync(string chargePointId, OcppCall call, CancellationToken ct);
}
