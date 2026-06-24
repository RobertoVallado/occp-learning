using LiteDB;

namespace OcppLearning.Documents;

// ---------------------------------------------------------------------------
// The audit log (collection "messageLog") - one document per OCPP frame, in or
// out. This is an append-only collection: a great fit for a document store,
// since each entry is independent and self-describing.
//
// The `_id` is a LiteDB ObjectId - the same 12-byte, time-ordered id style that
// MongoDB uses - so this reads like a real document-database collection.
// ---------------------------------------------------------------------------

public class MessageLogDocument
{
    public ObjectId Id { get; set; } = ObjectId.NewObjectId(); // _id (Mongo-style)

    public string ChargePointId { get; set; } = default!;
    public string Direction { get; set; } = default!;          // "In" (from CP) or "Out" (to CP)

    public int? MessageType { get; set; }                      // 2=CALL, 3=CALLRESULT, 4=CALLERROR
    public string? Action { get; set; }                        // CALLs only
    public string? UniqueId { get; set; }

    public string Payload { get; set; } = default!;            // raw JSON frame
    public DateTime Timestamp { get; set; }
}
