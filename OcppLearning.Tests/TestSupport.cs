using LiteDB;
using Microsoft.Extensions.Logging.Abstractions;
using OcppLearning.Data;
using OcppLearning.Ocpp;
using OcppLearning.Ocpp.Handlers;

namespace OcppLearning.Tests;

/// <summary>
/// Shared helpers: an isolated in-memory LiteDB document store, and a fully wired
/// message processor (all real handlers sharing one store), so we can drive the
/// whole pipeline without a WebSocket or a real database file.
/// </summary>
internal static class TestSupport
{
    // A MemoryStream-backed LiteDB = a throwaway in-memory document database.
    public static DocumentStore NewStore() => new(new LiteDatabase(new MemoryStream()));

    public static OcppMessageProcessor NewProcessor(DocumentStore store, TimeProvider clock)
    {
        IOcppMessageHandler[] handlers =
        [
            new BootNotificationHandler(store, clock, NullLogger<BootNotificationHandler>.Instance),
            new HeartbeatHandler(clock),
            new StatusNotificationHandler(store, clock, NullLogger<StatusNotificationHandler>.Instance),
            new AuthorizeHandler(NullLogger<AuthorizeHandler>.Instance),
            new StartTransactionHandler(store, clock, NullLogger<StartTransactionHandler>.Instance),
            new StopTransactionHandler(store, clock, NullLogger<StopTransactionHandler>.Instance),
            new MeterValuesHandler(store, clock, NullLogger<MeterValuesHandler>.Instance),
            new DataTransferHandler(NullLogger<DataTransferHandler>.Instance),
        ];
        var router = new OcppMessageRouter(handlers, NullLogger<OcppMessageRouter>.Instance);
        return new OcppMessageProcessor(store, router, clock, NullLogger<OcppMessageProcessor>.Instance);
    }
}
