namespace OcppLearning.Ocpp;

/// <summary>
/// Helpers for OCPP timestamps. OCPP 1.6 uses ISO 8601 UTC strings (e.g.
/// "2026-06-28T12:00:00.000Z"). Keeping the format in one place means every
/// handler emits times the same way.
/// </summary>
public static class OcppTime
{
    private const string Iso8601Utc = "yyyy-MM-ddTHH:mm:ss.fffZ";

    public static string Format(DateTimeOffset moment) => moment.UtcDateTime.ToString(Iso8601Utc);
}
