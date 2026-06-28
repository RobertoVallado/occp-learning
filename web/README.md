# OCPP Dashboard (Angular)

A single-screen Angular app with three tabs that together demonstrate the whole system.

## The three tabs

1. **Simulator** (`simulator/`) - acts as a charge point. Opens a real browser WebSocket to the
   .NET server (`ws://.../ocpp/{id}`, subprotocol `ocpp1.6`) and sends the core OCPP messages
   (BootNotification, Heartbeat, StatusNotification, Authorize, Start/Stop/MeterValues,
   DataTransfer). Shows every frame sent/received. No external tool needed.
2. **Dashboard** (`dashboard/`) - checks functionality. Polls the REST API every 2s: summary
   cards, charge-point tiles with live connector status, recent transactions, and a live OCPP log.
3. **NoSQL** (`nosql/`) - shows how the data is actually stored: the raw LiteDB documents per
   collection (charge points with embedded connectors, transactions with embedded meter values,
   and the message-log collection), as formatted JSON.

You can deep-link a tab with `?tab=dashboard` or `?tab=nosql`.

## Tech

- Angular 22 (standalone components, signals, `@if`/`@for`)
- No UI framework - a small hand-rolled SCSS dark theme (`src/styles.scss`)
- `api.service.ts` wraps the REST API; the simulator uses the native `WebSocket`

## Structure

```
src/app/
  app.ts / app.html / app.scss   shell + tab switching
  api.service.ts / models.ts     REST client + types
  simulator/                     embedded OCPP charge-point client (WebSocket)
  dashboard/                     live functionality dashboard (polls /api)
  nosql/                         raw document viewer (/api/db/*)
```

## Running

```bash
export NVM_DIR="$HOME/.nvm" && . "$NVM_DIR/nvm.sh"
npm start        # ng serve on http://localhost:4200, proxies /api → :5083
```

Run the .NET backend (`dotnet run --project OcppLearning`) first.

### Build (to be served by the .NET app)

```bash
npm run build                                  # outputs to dist/web/browser
cp -r dist/web/browser/* ../OcppLearning/wwwroot/
# then `dotnet run --project OcppLearning` serves everything at http://localhost:5083
```
