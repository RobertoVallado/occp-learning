namespace OcppLearning.Ocpp;

/// <summary>
/// Thrown when an incoming message can't be understood as a valid OCPP frame
/// (bad JSON, wrong array shape, unknown message type, …).
///
/// It carries the OCPP error code and (best effort) the uniqueId of the
/// offending message so the WebSocket handler can answer with a proper
/// CALLERROR instead of crashing the connection.
/// </summary>
public sealed class OcppFramingException : Exception
{
    public string ErrorCode { get; }
    public string UniqueId { get; }

    public OcppFramingException(string errorCode, string description, string uniqueId = "", Exception? inner = null)
        : base(description, inner)
    {
        ErrorCode = errorCode;
        UniqueId = uniqueId;
    }
}
