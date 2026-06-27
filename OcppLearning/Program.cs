// ---------------------------------------------------------------------------
// OcppLearning - application entry point.
//
// A barebones OCPP 1.6-J Central System:
//   - a WebSocket endpoint charge points connect to (/ocpp/{id})
//   - a NoSQL document store (LiteDB) that records everything
//   - a small REST API the Angular dashboard reads
//   - it also serves that Angular SPA in production
//
// Because LiteDB is a thread-safe embedded document database, every service
// here is a simple singleton - there is no per-request scoping to manage.
// ---------------------------------------------------------------------------

using System.Net.WebSockets;
using LiteDB;
using OcppLearning.Api;
using OcppLearning.Data;
using OcppLearning.Ocpp;
using OcppLearning.Ocpp.Handlers;

var builder = WebApplication.CreateBuilder(args);

// CORS so the Angular dev server (ng serve on :4200) can call the API during
// development. In production the SPA is served by this app, so it's a no-op then.
const string DevCors = "DevCors";
builder.Services.AddCors(o => o.AddPolicy(DevCors, p => p
    .WithOrigins("http://localhost:4200")
    .AllowAnyHeader()
    .AllowAnyMethod()));

// --- NoSQL document database (LiteDB) --------------------------------------
// One embedded database file. The connection string can be overridden via
// configuration (ConnectionStrings:Default) - e.g. to a Docker volume path.
var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? "Filename=ocpp.db;Connection=shared";
builder.Services.AddSingleton<ILiteDatabase>(_ => new LiteDatabase(connectionString));
builder.Services.AddSingleton<DocumentStore>();

// --- OCPP services (all singletons) ----------------------------------------
builder.Services.AddSingleton(TimeProvider.System);

// One handler per OCPP action, all registered under the shared interface. The
// router gets them injected as a collection and indexes them by action name.
builder.Services.AddSingleton<IOcppMessageHandler, BootNotificationHandler>();
builder.Services.AddSingleton<IOcppMessageHandler, HeartbeatHandler>();
builder.Services.AddSingleton<IOcppMessageHandler, StatusNotificationHandler>();
builder.Services.AddSingleton<IOcppMessageHandler, AuthorizeHandler>();
builder.Services.AddSingleton<IOcppMessageHandler, StartTransactionHandler>();
builder.Services.AddSingleton<IOcppMessageHandler, StopTransactionHandler>();
builder.Services.AddSingleton<IOcppMessageHandler, MeterValuesHandler>();
builder.Services.AddSingleton<IOcppMessageHandler, DataTransferHandler>();
builder.Services.AddSingleton<OcppMessageRouter>();
builder.Services.AddSingleton<OcppMessageProcessor>();
builder.Services.AddSingleton<OcppWebSocketHandler>();

var app = builder.Build();

app.UseCors(DevCors);

// Serve the built Angular SPA from wwwroot (populated by `ng build`). In dev you
// instead run `ng serve`; if wwwroot is empty these are simply no-ops.
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseWebSockets();

// Liveness/health check (the SPA owns "/").
app.MapGet("/health", () => "OcppLearning Central System is running.");

// The read-only REST API consumed by the Angular dashboard / NoSQL view.
app.MapApiEndpoints();

// The OCPP endpoint. A charge point connects to ws://host/ocpp/<its-id>.
app.Map("/ocpp/{chargePointId}", async (HttpContext context, string chargePointId, OcppWebSocketHandler handler) =>
{
    if (!context.WebSockets.IsWebSocketRequest)
    {
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        await context.Response.WriteAsync("This endpoint expects a WebSocket connection.");
        return;
    }

    // OCPP 1.6-J requires the "ocpp1.6" WebSocket subprotocol; echo it back if offered.
    const string subProtocol = "ocpp1.6";
    var requested = context.WebSockets.WebSocketRequestedProtocols;
    using WebSocket socket = requested.Contains(subProtocol)
        ? await context.WebSockets.AcceptWebSocketAsync(subProtocol)
        : await context.WebSockets.AcceptWebSocketAsync();

    await handler.HandleConnectionAsync(chargePointId, socket, context.RequestAborted);
});

// SPA fallback so Angular's client-side routes resolve to index.html. Only
// active once the SPA has been built into wwwroot.
app.MapFallbackToFile("index.html");

app.Run();

// Exposed so the test project (WebApplicationFactory) can reference the entry point.
public partial class Program { }
