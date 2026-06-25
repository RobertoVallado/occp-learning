namespace OcppLearning.Ocpp.Handlers;

/// <summary>
/// Handles DataTransfer - an escape hatch in OCPP for vendor-specific messages.
/// The simulator has a "Data Transfer" button. We simply accept it so the demo
/// doesn't error. Response status enum: Accepted / Rejected / UnknownMessageId /
/// UnknownVendorId.
/// </summary>
public class DataTransferHandler : IOcppMessageHandler
{
    private readonly ILogger<DataTransferHandler> _logger;

    public DataTransferHandler(ILogger<DataTransferHandler> logger) => _logger = logger;

    public string Action => "DataTransfer";

    public Task<object> HandleAsync(string chargePointId, OcppCall call, CancellationToken ct)
    {
        _logger.LogInformation("DataTransfer from '{ChargePointId}': {Payload}",
            chargePointId, call.Payload.GetRawText());

        return Task.FromResult<object>(new { status = "Accepted" });
    }
}
