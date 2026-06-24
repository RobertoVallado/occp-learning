namespace OcppLearning.Documents;

// ---------------------------------------------------------------------------
// A charging session document (collection "transactions").
//
// Again an aggregate: the meter readings for the session are EMBEDDED as an
// array inside the transaction document, rather than living in a separate table.
// The whole session - start, stop, and every reading - is one document.
//
// `Id` is an int mapped to "_id"; LiteDB auto-assigns an incrementing value on
// insert, which becomes the OCPP "transactionId" we return to the charge point.
// ---------------------------------------------------------------------------

public class TransactionDocument
{
    public int Id { get; set; }                   // _id = OCPP transactionId (auto)

    public string ChargePointId { get; set; } = default!;
    public int ConnectorId { get; set; }
    public string? IdTag { get; set; }

    public int MeterStart { get; set; }
    public DateTime StartedAt { get; set; }

    public int? MeterStop { get; set; }           // null while the session is active
    public DateTime? StoppedAt { get; set; }
    public string? StopReason { get; set; }

    // Embedded readings reported during the session.
    public List<MeterSample> MeterValues { get; set; } = new();
}

/// <summary>One sampled measurement embedded in a transaction document.</summary>
public class MeterSample
{
    public DateTime Timestamp { get; set; }
    public string Value { get; set; } = default!;
    public string? Measurand { get; set; }        // e.g. "Energy.Active.Import.Register"
    public string? Unit { get; set; }             // e.g. "Wh"
}
