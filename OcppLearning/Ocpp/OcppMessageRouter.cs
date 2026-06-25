namespace OcppLearning.Ocpp;

/// <summary>
/// Routes an incoming CALL to the handler registered for its action and turns
/// the result into a serialized reply frame (CALLRESULT, or CALLERROR if there
/// is no handler or the handler throws).
/// </summary>
public class OcppMessageRouter
{
    private readonly IReadOnlyDictionary<string, IOcppMessageHandler> _handlers;
    private readonly ILogger<OcppMessageRouter> _logger;

    public OcppMessageRouter(IEnumerable<IOcppMessageHandler> handlers, ILogger<OcppMessageRouter> logger)
    {
        // Build a lookup of action name -> handler. Action names are matched
        // case-insensitively to be forgiving of minor client differences.
        _handlers = handlers.ToDictionary(h => h.Action, StringComparer.OrdinalIgnoreCase);
        _logger = logger;
    }

    /// <summary>Handle one CALL and return the serialized reply frame to send back.</summary>
    public async Task<string> HandleCallAsync(string chargePointId, OcppCall call, CancellationToken ct)
    {
        if (!_handlers.TryGetValue(call.Action, out var handler))
        {
            _logger.LogWarning("No handler for action '{Action}' from '{ChargePointId}'", call.Action, chargePointId);
            return OcppMessageParser.SerializeCallError(
                call.UniqueId, OcppErrorCodes.NotImplemented, $"Action '{call.Action}' is not implemented");
        }

        try
        {
            var payload = await handler.HandleAsync(chargePointId, call, ct);
            return OcppMessageParser.SerializeCallResult(call.UniqueId, payload);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Handler for '{Action}' failed", call.Action);
            return OcppMessageParser.SerializeCallError(
                call.UniqueId, OcppErrorCodes.InternalError, "The server failed to handle the request");
        }
    }
}
