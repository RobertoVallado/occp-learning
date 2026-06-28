# OCPP 1.6 - a practical primer

A focused tour of the parts of **OCPP 1.6** that matter for this project, with
pointers to where each idea lives in the code. It is not the full specification -
it's the mental model you need to read and extend this server.

> **OCPP** = Open Charge Point Protocol. It standardises how an EV **charge
> point** (the physical charging station, "CP") talks to a **Central System**
> (the backend, also called **CSMS**). This repo implements a barebones Central
> System.

---

## 1. The two flavours: SOAP vs JSON

OCPP 1.6 comes in two transport variants:

- **1.6-SOAP** - XML over HTTP. Legacy. Both sides must run an HTTP server, which
  is awkward behind NAT/firewalls.
- **1.6-J (JSON)** - JSON over a **WebSocket**. The charge point opens one
  persistent connection to the server. This is the modern default.

**This project implements 1.6-J only.** See `Program.cs` (the `/ocpp/{id}`
WebSocket endpoint) and `Ocpp/OcppWebSocketHandler.cs`.

---

## 2. The connection

A charge point connects to:

```
ws://<host>/ocpp/<chargePointId>          (wss:// with TLS in production)
```

Two important details, both handled in `Program.cs`:

1. **The charge point id is in the URL path.** That's how the station identifies
   itself (e.g. `/ocpp/CP001`). We capture it as a route parameter.
2. **The WebSocket subprotocol must be `ocpp1.6`.** The client offers it in the
   handshake (`Sec-WebSocket-Protocol`), and the server must echo it back. If the
   server doesn't, strict clients abort the connection.

The connection is **full-duplex and persistent**: either side may send a request
at any time. (A charge point sends BootNotification; a Central System might send
RemoteStartTransaction.) Per the spec, only **one outstanding request per
direction** is allowed at a time.

---

## 3. The message framing (the most important part)

Every message is a **JSON array**. The first element is a number - the
*MessageTypeId* - that tells you what kind of frame it is:

| Type | Name        | Shape                                                   | Meaning              |
| ---- | ----------- | ------------------------------------------------------- | -------------------- |
| `2`  | **CALL**       | `[2, "<uniqueId>", "<action>", {payload}]`           | a request            |
| `3`  | **CALLRESULT** | `[3, "<uniqueId>", {payload}]`                       | a success response   |
| `4`  | **CALLERROR**  | `[4, "<uniqueId>", "<code>", "<desc>", {details}]`   | an error response    |

The **`uniqueId`** correlates a response to its request: when you answer a CALL,
you reuse its `uniqueId` in your CALLRESULT/CALLERROR.

Example exchange (charge point → us, then us → charge point):

```jsonc
// CALL from the charge point
[2, "abc-1", "BootNotification", {"chargePointVendor": "Acme", "chargePointModel": "X1"}]

// CALLRESULT from us (note the same "abc-1")
[3, "abc-1", {"status": "Accepted", "interval": 60, "currentTime": "2026-06-28T12:00:00.000Z"}]
```

**Where in the code:** `Ocpp/OcppMessage.cs` (the typed model), and
`Ocpp/OcppMessageParser.cs` (parse text → typed message, and serialize replies).
Malformed frames become a `CALLERROR` instead of crashing the connection
(`OcppFramingException`).

### CALLERROR codes

Standard RPC error codes include `NotImplemented`, `NotSupported`,
`ProtocolError`, `FormationViolation`, `InternalError`, `GenericError`. We use a
subset in `Ocpp/OcppMessage.cs` (`OcppErrorCodes`). A practical gotcha: some
charge-point UIs show a generic "JSON not accepted" message for *any* CALLERROR -
the real reason is in the error code/description, which they may hide.

---

## 4. The core profile messages

These are the messages a basic Central System must understand. Direction is from
the charge point's perspective (CP→CS means the charge point sends it to us).

| Message               | Dir   | Why it exists                              | Key request fields                          | Our response                          |
| --------------------- | ----- | ------------------------------------------ | ------------------------------------------- | ------------------------------------- |
| **BootNotification**  | CP→CS | Station announces itself on connect        | `chargePointVendor`, `chargePointModel`     | `status`, `interval`, `currentTime`   |
| **Heartbeat**         | CP→CS | "I'm still alive" keep-alive               | *(none)*                                    | `currentTime`                         |
| **StatusNotification**| CP→CS | A connector changed state                  | `connectorId`, `status`, `errorCode`        | `{}` (empty)                          |
| **Authorize**         | CP→CS | "Is this RFID tag allowed?"                | `idTag`                                      | `idTagInfo.status`                    |
| **StartTransaction**  | CP→CS | A charging session began                   | `connectorId`, `idTag`, `meterStart`, `timestamp` | `transactionId`, `idTagInfo.status` |
| **MeterValues**       | CP→CS | Periodic energy/power readings             | `connectorId`, `transactionId`, `meterValue[]` | `{}` (empty)                       |
| **StopTransaction**   | CP→CS | The session ended                          | `transactionId`, `meterStop`, `timestamp`, `reason` | `idTagInfo.status`            |

There are also **CS→CP** commands (the server tells the station to do something):
`RemoteStartTransaction`, `RemoteStopTransaction`, `Reset`, `UnlockConnector`,
`ChangeConfiguration`, etc. **This barebones server does not implement these** -
inbound ones get a `NotImplemented` CALLERROR.

**Where in the code:** one class per action under `Ocpp/Handlers/`, each
implementing `IOcppMessageHandler`. `Ocpp/OcppMessageRouter.cs` dispatches a CALL
to the handler whose `Action` matches.

### Field-name gotcha

The BootNotification **response** field for the heartbeat period is `interval`
(not `heartbeatInterval`, which is a common mistake). See
`BootNotificationHandler`.

---

## 5. A full charging session (the happy path)

```
CP ── BootNotification ─────────────▶ CS   (Accepted, interval=60, currentTime)
CP ── StatusNotification(Available) ─▶ CS
CP ── Heartbeat ────────────────────▶ CS   (every `interval` seconds)
        … user taps RFID card …
CP ── Authorize(idTag) ─────────────▶ CS   (idTagInfo: Accepted)
CP ── StartTransaction ─────────────▶ CS   (returns transactionId)
CP ── StatusNotification(Charging) ─▶ CS
CP ── MeterValues (repeated) ───────▶ CS   (energy readings over time)
        … user stops charging …
CP ── StopTransaction(transactionId)▶ CS
CP ── StatusNotification(Available) ─▶ CS
```

Our handlers persist this whole story as NoSQL documents: a charge-point document
(with its connectors embedded), a transaction document (with its meter readings
embedded), and an append-only **message-log** collection that records **every
single frame** in and out - see `Ocpp/OcppMessageProcessor.cs` and
[`NoSQL-notes.md`](NoSQL-notes.md).

---

## 6. transactionId - who assigns it?

The **Central System** assigns `transactionId` in its StartTransaction response;
the charge point then quotes it in MeterValues and StopTransaction. In this
project the id is the transaction document's `_id` - LiteDB auto-assigns an
incrementing value on insert (`StartTransactionHandler`).

---

## 7. Timestamps

OCPP uses **ISO-8601 UTC** strings, e.g. `2026-06-28T12:00:00.000Z`. We format
outgoing times in `Ocpp/OcppTime.cs`, and store timestamps as UTC `DateTime`
(LiteDB's `UTC_DATE` pragma keeps them UTC end to end - see `Data/DocumentStore.cs`).

---

## 8. What we deliberately left out

To stay a barebones learning project, we skip: TLS / OCPP security profiles,
authentication of charge points, CS→CP remote commands, smart-charging profiles,
reservations, firmware management, and OCPP 2.0.x. Each is a natural next step.

---

## 9. Going deeper

- The official spec (OCPP 1.6 Edition 2) from the Open Charge Alliance.
- Reference implementations: SteVe (Java) and OCPP.Core (.NET) - heavier and
  production-oriented; this project is a simplified learning version.
