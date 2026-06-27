using OcppLearning.Data;
using OcppLearning.Documents;

namespace OcppLearning.Api;

/// <summary>
/// The read-only REST API. Two groups of endpoints:
///   /api/...     friendly views for the dashboard (computed fields)
///   /api/db/...  the RAW documents straight from LiteDB, for the "NoSQL" tab
///
/// LiteDB is synchronous and the data is tiny, so we just FindAll() and shape the
/// results in memory - no async, no query builders. Simple on purpose.
/// </summary>
public static class ApiEndpoints
{
    // "Online" = seen within twice the heartbeat interval.
    private static readonly TimeSpan OnlineWindow = TimeSpan.FromSeconds(120);

    public static void MapApiEndpoints(this WebApplication app)
    {
        var api = app.MapGroup("/api");

        // --- Dashboard views ------------------------------------------------

        api.MapGet("/summary", (DocumentStore store, TimeProvider clock) =>
        {
            var threshold = clock.GetUtcNow().UtcDateTime - OnlineWindow;
            var points = store.ChargePoints.FindAll().ToList();
            var transactions = store.Transactions.FindAll().ToList();

            return new SummaryDto(
                ChargePoints: points.Count,
                Online: points.Count(p => p.LastSeenAt >= threshold),
                ActiveTransactions: transactions.Count(t => t.StoppedAt == null),
                TotalEnergyWh: transactions.Where(t => t.MeterStop != null).Sum(t => (long)(t.MeterStop!.Value - t.MeterStart)));
        });

        api.MapGet("/chargepoints", (DocumentStore store, TimeProvider clock) =>
        {
            var threshold = clock.GetUtcNow().UtcDateTime - OnlineWindow;
            return store.ChargePoints.FindAll()
                .OrderBy(c => c.Id)
                .Select(c => ToDto(c, threshold))
                .ToList();
        });

        api.MapGet("/transactions", (DocumentStore store, int? take) =>
            store.Transactions.FindAll()
                .OrderByDescending(t => t.StartedAt)
                .Take(Math.Clamp(take ?? 100, 1, 500))
                .Select(ToDto)
                .ToList());

        api.MapGet("/messages", (DocumentStore store, int? take) =>
            store.Messages.FindAll()
                .OrderByDescending(m => m.Timestamp)
                .Take(Math.Clamp(take ?? 80, 1, 1000))
                .Select(m => new LogDto(m.Id.ToString(), m.ChargePointId, m.Direction, m.MessageType, m.Action, m.Timestamp, m.Payload))
                .ToList());

        // --- Raw documents for the "NoSQL" tab ------------------------------
        // These return the stored documents almost verbatim, so the UI can show
        // exactly how data lives in the document database.
        var db = api.MapGroup("/db");

        db.MapGet("/chargepoints", (DocumentStore store) =>
            store.ChargePoints.FindAll().OrderBy(c => c.Id).ToList());

        db.MapGet("/transactions", (DocumentStore store) =>
            store.Transactions.FindAll().OrderByDescending(t => t.Id).ToList());

        db.MapGet("/messageLog", (DocumentStore store, int? take) =>
            store.Messages.FindAll()
                .OrderByDescending(m => m.Timestamp)
                .Take(Math.Clamp(take ?? 50, 1, 500))
                // ObjectId -> string so it reads like a normal "_id" field.
                .Select(m => new
                {
                    _id = m.Id.ToString(),
                    chargePointId = m.ChargePointId,
                    direction = m.Direction,
                    messageType = m.MessageType,
                    action = m.Action,
                    uniqueId = m.UniqueId,
                    payload = m.Payload,
                    timestamp = m.Timestamp,
                })
                .ToList());
    }

    private static ChargePointDto ToDto(ChargePointDocument c, DateTime onlineThreshold) => new(
        c.Id, c.Vendor, c.Model, c.LastBootAt, c.LastSeenAt,
        Online: c.LastSeenAt >= onlineThreshold,
        Connectors: c.Connectors
            .OrderBy(x => x.ConnectorId)
            .Select(x => new ConnectorDto(x.ConnectorId, x.Status, x.ErrorCode, x.UpdatedAt))
            .ToList());

    private static TransactionDto ToDto(TransactionDocument t) => new(
        t.Id, t.ChargePointId, t.ConnectorId, t.IdTag, t.StartedAt, t.StoppedAt,
        t.MeterStart, t.MeterStop,
        EnergyWh: t.MeterStop is null ? null : t.MeterStop - t.MeterStart,
        Active: t.StoppedAt is null);
}
