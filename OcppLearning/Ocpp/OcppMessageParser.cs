using System.Text.Json;

namespace OcppLearning.Ocpp;

/// <summary>
/// Turns the raw JSON text on the WebSocket into <see cref="OcppMessage"/>
/// objects, and back again. This is the one place that knows the exact array
/// layout of OCPP-J frames, so the rest of the code can work with typed values.
/// </summary>
public static class OcppMessageParser
{
    // JsonSerializerDefaults.Web gives us camelCase property names (OCPP fields
    // look like "currentTime", "status") and case-insensitive reading.
    public static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    /// <summary>
    /// Parse one raw text frame into a typed message.
    /// Throws <see cref="OcppFramingException"/> if it isn't a valid OCPP frame.
    /// </summary>
    public static OcppMessage Parse(string raw)
    {
        JsonDocument doc;
        try
        {
            doc = JsonDocument.Parse(raw);
        }
        catch (JsonException ex)
        {
            throw new OcppFramingException(OcppErrorCodes.ProtocolError, "Message is not valid JSON", inner: ex);
        }

        using (doc)
        {
            var root = doc.RootElement;

            // Every OCPP frame is an array of at least [type, uniqueId, ...].
            if (root.ValueKind != JsonValueKind.Array || root.GetArrayLength() < 3)
                throw new OcppFramingException(OcppErrorCodes.ProtocolError,
                    "OCPP message must be a JSON array with at least 3 elements");

            // Slot 0: message type number (2/3/4).
            if (root[0].ValueKind != JsonValueKind.Number || !root[0].TryGetInt32(out var typeNumber))
                throw new OcppFramingException(OcppErrorCodes.ProtocolError,
                    "First array element must be a numeric message type");

            // Slot 1: uniqueId, always a string. Grab it early so we can echo it
            // back even in error replies.
            var uniqueId = root[1].ValueKind == JsonValueKind.String ? root[1].GetString()! : "";

            switch (typeNumber)
            {
                case (int)OcppMessageType.Call: // [2, id, action, payload]
                    if (root.GetArrayLength() < 4)
                        throw new OcppFramingException(OcppErrorCodes.ProtocolError,
                            "CALL must have 4 elements: [2, id, action, payload]", uniqueId);
                    if (root[2].ValueKind != JsonValueKind.String)
                        throw new OcppFramingException(OcppErrorCodes.FormationViolation,
                            "CALL action must be a string", uniqueId);
                    // Clone() detaches the element from the JsonDocument we're
                    // about to dispose, so callers can keep using it.
                    return new OcppCall(uniqueId, root[2].GetString()!, root[3].Clone());

                case (int)OcppMessageType.CallResult: // [3, id, payload]
                    return new OcppCallResult(uniqueId, root[2].Clone());

                case (int)OcppMessageType.CallError: // [4, id, code, description, details]
                    if (root.GetArrayLength() < 5)
                        throw new OcppFramingException(OcppErrorCodes.ProtocolError,
                            "CALLERROR must have 5 elements", uniqueId);
                    return new OcppCallError(
                        uniqueId,
                        root[2].ValueKind == JsonValueKind.String ? root[2].GetString()! : "",
                        root[3].ValueKind == JsonValueKind.String ? root[3].GetString()! : "",
                        root[4].Clone());

                default:
                    throw new OcppFramingException(OcppErrorCodes.ProtocolError,
                        $"Unknown OCPP message type '{typeNumber}'", uniqueId);
            }
        }
    }

    /// <summary>Build a CALLRESULT frame: <c>[3, "id", {payload}]</c>.</summary>
    public static string SerializeCallResult(string uniqueId, object payload)
        => JsonSerializer.Serialize(new object[] { (int)OcppMessageType.CallResult, uniqueId, payload }, JsonOptions);

    /// <summary>Build a CALLERROR frame: <c>[4, "id", "code", "desc", {details}]</c>.</summary>
    public static string SerializeCallError(string uniqueId, string errorCode, string description, object? details = null)
        => JsonSerializer.Serialize(
            new object[] { (int)OcppMessageType.CallError, uniqueId, errorCode, description, details ?? new { } },
            JsonOptions);

    /// <summary>Build a CALL frame: <c>[2, "id", "action", {payload}]</c> (used when WE call the charge point).</summary>
    public static string SerializeCall(string uniqueId, string action, object payload)
        => JsonSerializer.Serialize(new object[] { (int)OcppMessageType.Call, uniqueId, action, payload }, JsonOptions);
}
