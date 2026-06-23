using System.Text.Json;

namespace OcppLearning.Ocpp;

// ---------------------------------------------------------------------------
// The OCPP 1.6-J "wire format".
//
// Every message on the WebSocket is a JSON ARRAY whose first element is a
// number telling you what kind of message it is:
//
//   CALL        [2, "<uniqueId>", "<action>", {payload}]      a request
//   CALLRESULT  [3, "<uniqueId>", {payload}]                  a success reply
//   CALLERROR   [4, "<uniqueId>", "<code>", "<desc>", {...}]  an error reply
//
// The "uniqueId" ties a reply back to the request that caused it. When a
// charge point sends us a CALL, we answer with a CALLRESULT (or CALLERROR)
// that carries the SAME uniqueId.
// ---------------------------------------------------------------------------

/// <summary>The number in slot 0 of every OCPP message array.</summary>
public enum OcppMessageType
{
    Call = 2,
    CallResult = 3,
    CallError = 4,
}

/// <summary>
/// Standard OCPP RPC error codes (used in the CALLERROR frame). We only need a
/// few of these for a barebones server.
/// </summary>
public static class OcppErrorCodes
{
    public const string NotImplemented = "NotImplemented";   // action we don't support
    public const string NotSupported = "NotSupported";
    public const string InternalError = "InternalError";
    public const string ProtocolError = "ProtocolError";     // message couldn't be parsed
    public const string FormationViolation = "FormationViolation"; // wrong shape/types
    public const string GenericError = "GenericError";
}

// A parsed message. We model the three kinds as separate records and use a
// common base so callers can switch on the concrete type.
public abstract record OcppMessage(OcppMessageType MessageType, string UniqueId);

/// <summary>A request from the charge point, e.g. BootNotification.</summary>
public sealed record OcppCall(string UniqueId, string Action, JsonElement Payload)
    : OcppMessage(OcppMessageType.Call, UniqueId);

/// <summary>A success reply (in response to a request we sent the charge point).</summary>
public sealed record OcppCallResult(string UniqueId, JsonElement Payload)
    : OcppMessage(OcppMessageType.CallResult, UniqueId);

/// <summary>An error reply from the charge point.</summary>
public sealed record OcppCallError(
    string UniqueId,
    string ErrorCode,
    string ErrorDescription,
    JsonElement ErrorDetails)
    : OcppMessage(OcppMessageType.CallError, UniqueId);
