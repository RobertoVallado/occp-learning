# occp-learning

A **barebones OCPP 1.6-J Central System** - built to learn the
[OCPP 1.6](https://openchargealliance.org/protocols/open-charge-point-protocol/) protocol,
.NET/C#, Angular, and document (NoSQL) data modeling. It's a learning / proof-of-concept
project, kept deliberately simple.

**OCPP** (Open Charge Point Protocol) is how EV charge points talk to a backend ("Central
System" / CSMS). In **OCPP 1.6-J** a charge point opens a **WebSocket** to the server and the
two sides exchange JSON messages. This project is that server, plus a single-screen Angular app
to drive and inspect it.

```
[Angular app]                         [.NET Central System]
  ① Simulator  ──WebSocket /ocpp/{id}──▶  OCPP handlers ──▶ LiteDB (NoSQL documents)
  ② Dashboard  ──REST /api───────────────▶  read views          │
  ③ NoSQL view ──REST /api/db────────────▶  raw documents ◀──────┘
```

## Why this shape

It mirrors a common EV smart-charging backend stack:
**C# / .NET + Angular + NoSQL + AWS + REST**, with OCPP as the device protocol.

## Tech stack

| Concern   | Choice                                                        |
| --------- | ------------------------------------------------------------ |
| Runtime   | .NET 10 (ASP.NET Core)                                       |
| Protocol  | OCPP 1.6-J (JSON over WebSocket) only                        |
| Database  | **LiteDB** - embedded NoSQL document store (no server)       |
| Frontend  | Angular 22 (standalone + signals), single screen / 3 tabs   |
| Tests     | xUnit (`OcppLearning.Tests`)                                 |

## Project layout

```
OcppLearning.slnx              solution (.slnx format)
OcppLearning/                  the Central System (one ASP.NET Core app)
  Program.cs                   startup: WebSocket + REST + serves the SPA
  Ocpp/                        OCPP framing, the message router, one handler per action
  Documents/                   NoSQL document model (embedded sub-documents)
  Data/DocumentStore.cs        thin LiteDB wrapper (collections)
  Api/                         REST endpoints (dashboard views + raw /db documents)
  wwwroot/                     the built Angular app is served from here
OcppLearning.Tests/            xUnit tests (in-memory LiteDB)
web/                           Angular app - Simulator / Dashboard / NoSQL tabs
docs/                          OCPP + NoSQL study notes
```

## Running it

The .NET SDK lives under `~/.dotnet`, and Node under nvm. Put both on your PATH:

```bash
export PATH="$HOME/.dotnet:$PATH"
export NVM_DIR="$HOME/.nvm" && . "$NVM_DIR/nvm.sh"
```

### Backend

```bash
dotnet run --project OcppLearning      # http://localhost:5083  (health: /health, API: /api)
```

### Frontend (hot reload, recommended for dev)

```bash
cd web && npm start                    # http://localhost:4200, proxies /api → :5083
```

Open `http://localhost:4200`, go to the **Simulator** tab, click **Connect**, then send messages
and watch the **Dashboard** and **NoSQL** tabs update.

### One-process mode (no separate frontend server)

```bash
cd web && npm run build
cp -r dist/web/browser/* ../OcppLearning/wwwroot/
dotnet run --project OcppLearning      # everything at http://localhost:5083
```

### Tests

```bash
dotnet test
```

## REST API

| Endpoint                  | Returns                                              |
| ------------------------- | --------------------------------------------------- |
| `GET /api/summary`        | dashboard counters + total energy                   |
| `GET /api/chargepoints`   | charge points + connector status + `online` flag    |
| `GET /api/transactions`   | recent transactions (friendly view)                 |
| `GET /api/messages`       | the audit log (every frame), newest first           |
| `GET /api/db/chargepoints`| **raw** charge-point documents (embedded connectors)|
| `GET /api/db/transactions`| **raw** transaction documents (embedded meter values)|
| `GET /api/db/messageLog`  | **raw** audit documents                             |

## Screenshots

### Simulator
![Alt text](screenshots/simulator_1.png?raw=true "Simulator screen")
![Alt text](screenshots/simulator_2.png?raw=true "Simulator screen 2")

### Dashboard
![Alt text](screenshots/dashboard_1.png?raw=true "Simulator screen")
![Alt text](screenshots/dashboard_2.png?raw=true "Simulator screen 2")

### Storage (No-SQL - LiteDB)
![Alt text](screenshots/storage1.png?raw=true "Simulator screen")


## Learn more

- [`docs/OCPP-1.6-primer.md`](docs/OCPP-1.6-primer.md) - the protocol, mapped to the code.
- [`docs/NoSQL-notes.md`](docs/NoSQL-notes.md) - the document model and NoSQL concepts.
- [`web/README.md`](web/README.md) - the Angular app.

## Credits

This project was inspired by these open-source OCPP projects (listed in `references.txt`).
Thanks to their authors:

- [kubarskii/OCPP-J-CP-Simulator](https://github.com/kubarskii/OCPP-J-CP-Simulator) - a
  browser-based OCPP 1.6-J charge-point simulator. It inspired the in-app **Simulator** tab and
  was the original tool used to test the server.
- [dallmann-consulting/OCPP.Core](https://github.com/dallmann-consulting/OCPP.Core) - a
  full-featured .NET OCPP server and management UI. Its management screens inspired the
  **Dashboard** tab (this project is a much simpler take).
- [steve-community/steve](https://github.com/steve-community/steve) - a mature, production-grade
  OCPP server (Java). A reference for how a complete implementation is structured.

This is an independent learning project and is not affiliated with any of the above.
