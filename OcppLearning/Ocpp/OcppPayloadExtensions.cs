using System.Text.Json;

namespace OcppLearning.Ocpp;

/// <summary>
/// Small helpers for safely reading fields out of an OCPP payload (a JsonElement).
/// Each returns null when the field is missing or the wrong type, so handlers
/// can read optional fields without defensive boilerplate.
/// </summary>
public static class OcppPayloadExtensions
{
    public static string? GetStringOrNull(this JsonElement e, string property)
        => e.ValueKind == JsonValueKind.Object
           && e.TryGetProperty(property, out var v)
           && v.ValueKind == JsonValueKind.String
            ? v.GetString()
            : null;

    public static int? GetIntOrNull(this JsonElement e, string property)
        => e.ValueKind == JsonValueKind.Object
           && e.TryGetProperty(property, out var v)
           && v.ValueKind == JsonValueKind.Number
           && v.TryGetInt32(out var i)
            ? i
            : null;

    /// <summary>Reads an OCPP ISO-8601 timestamp as a UTC DateTime (for SQLite storage).</summary>
    public static DateTime? GetDateTimeOrNull(this JsonElement e, string property)
        => e.ValueKind == JsonValueKind.Object
           && e.TryGetProperty(property, out var v)
           && v.ValueKind == JsonValueKind.String
           && DateTimeOffset.TryParse(v.GetString(), out var d)
            ? d.UtcDateTime
            : null;
}
