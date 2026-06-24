using LiteDB;
using OcppLearning.Documents;

namespace OcppLearning.Data;

/// <summary>
/// Thin wrapper over the LiteDB NoSQL database. LiteDB is an embedded document
/// database (BSON documents, MongoDB-like API) - a single file, no server to
/// run. It's the simplest way to demonstrate document storage.
///
/// Each property exposes a strongly-typed *collection* (the NoSQL equivalent of
/// a table). LiteDB is thread-safe, so this can be a singleton shared by all
/// connections - which is why the rest of the app needs no per-request scoping.
/// </summary>
public class DocumentStore
{
    private readonly ILiteDatabase _db;

    public DocumentStore(ILiteDatabase db)
    {
        _db = db;

        // By default LiteDB converts stored UTC dates to LOCAL time on read,
        // which would make our UTC-based comparisons (e.g. "is it online?")
        // wrong. This pragma keeps dates in UTC end to end.
        _db.Pragma("UTC_DATE", true);

        // A couple of indexes for the queries the dashboard runs.
        Transactions.EnsureIndex(t => t.StartedAt);
        Messages.EnsureIndex(m => m.Timestamp);
    }

    public ILiteCollection<ChargePointDocument> ChargePoints => _db.GetCollection<ChargePointDocument>("chargePoints");
    public ILiteCollection<TransactionDocument> Transactions => _db.GetCollection<TransactionDocument>("transactions");
    public ILiteCollection<MessageLogDocument> Messages => _db.GetCollection<MessageLogDocument>("messageLog");
}
