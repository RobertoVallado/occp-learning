namespace OcppLearning.Api;

// DTOs are the *friendly* shapes the dashboard reads (with computed fields like
// `online` and `energyWh`). The NoSQL tab, by contrast, reads the RAW documents
// straight from the store - so the UI can show both "the app's view" and "how
// it's actually stored".

public record SummaryDto(int ChargePoints, int Online, int ActiveTransactions, long TotalEnergyWh);

public record ConnectorDto(int ConnectorId, string Status, string? ErrorCode, DateTime UpdatedAt);

public record ChargePointDto(
    string Id,
    string? Vendor,
    string? Model,
    DateTime? LastBootAt,
    DateTime LastSeenAt,
    bool Online,
    IReadOnlyList<ConnectorDto> Connectors);

public record TransactionDto(
    int Id,
    string ChargePointId,
    int ConnectorId,
    string? IdTag,
    DateTime StartedAt,
    DateTime? StoppedAt,
    int MeterStart,
    int? MeterStop,
    int? EnergyWh,
    bool Active);

public record LogDto(
    string Id,
    string ChargePointId,
    string Direction,
    int? MessageType,
    string? Action,
    DateTime Timestamp,
    string Payload);
