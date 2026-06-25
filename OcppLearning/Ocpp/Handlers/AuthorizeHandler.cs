namespace OcppLearning.Ocpp.Handlers;

/// <summary>
/// Handles Authorize - "is this RFID tag (idTag) allowed to charge?". Barebones
/// policy: accept every tag. The response is an idTagInfo with status Accepted.
/// (A real system would check an allow/block list.)
/// </summary>
public class AuthorizeHandler : IOcppMessageHandler
{
    private readonly ILogger<AuthorizeHandler> _logger;

    public AuthorizeHandler(ILogger<AuthorizeHandler> logger) => _logger = logger;

    public string Action => "Authorize";

    public Task<object> HandleAsync(string chargePointId, OcppCall call, CancellationToken ct)
    {
        var idTag = call.Payload.GetStringOrNull("idTag");
        _logger.LogInformation("Authorize from '{ChargePointId}': idTag={IdTag}", chargePointId, idTag);
        return Task.FromResult<object>(new { idTagInfo = new { status = "Accepted" } });
    }
}
