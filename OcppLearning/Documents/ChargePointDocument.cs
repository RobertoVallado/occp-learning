namespace OcppLearning.Documents;

// ---------------------------------------------------------------------------
// NoSQL document model.
//
// Unlike a relational design (separate ChargePoint / Connector tables joined by
// foreign keys), a document database stores an *aggregate*: one self-contained
// document with its related data EMBEDDED inside it. Here a charge point owns
// its connectors directly. Reading or writing a station is a single document
// operation - no joins. This is the core NoSQL modeling idea.
//
// Stored in the "chargePoints" collection. LiteDB maps the `Id` property to the
// document's "_id" (here a string: the chargePointId).
// ---------------------------------------------------------------------------

public class ChargePointDocument
{
    public string Id { get; set; } = default!;   // _id = chargePointId

    public string? Vendor { get; set; }
    public string? Model { get; set; }

    public DateTime FirstSeenAt { get; set; }
    public DateTime LastSeenAt { get; set; }
    public DateTime? LastBootAt { get; set; }

    // Embedded sub-documents (not a separate collection).
    public List<ConnectorState> Connectors { get; set; } = new();
}

/// <summary>A connector's latest status, embedded inside its charge point document.</summary>
public class ConnectorState
{
    public int ConnectorId { get; set; }          // 0 = whole station, 1..n = sockets
    public string Status { get; set; } = "Unknown";
    public string? ErrorCode { get; set; }
    public DateTime UpdatedAt { get; set; }
}
