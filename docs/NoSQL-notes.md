# NoSQL notes - how this project models data as documents

Study notes for the document/NoSQL side of the project. The goal is to *grasp the
mindset* a document database asks for, using this OCPP server as a concrete example.

## Why NoSQL here

This project uses **LiteDB**, an embedded .NET document database (BSON documents,
a MongoDB-like API, a single file, no server). It's the simplest way to work with
real documents; the *modeling ideas* below transfer directly to MongoDB, DynamoDB,
or Cosmos DB.

## Relational vs document - the core difference

A relational design normalizes data into tables joined by keys:

```
ChargePoints ──1:N──▶ Connectors
Transactions ──1:N──▶ MeterValues
```

A document design stores **aggregates**: one self-contained document holds the
thing *and its closely-owned data, embedded*. No joins to read or write it.

```jsonc
// chargePoints collection - connectors EMBEDDED
{ "_id": "CP001", "vendor": "VendorX", "model": "ModelY",
  "lastSeenAt": "2026-06-29T16:17:00.7Z",
  "connectors": [ { "connectorId": 1, "status": "Available", "updatedAt": "…" } ] }

// transactions collection - meter readings EMBEDDED
{ "_id": 1, "chargePointId": "CP001", "idTag": "ABC123",
  "meterStart": 0, "meterStop": 1500, "stoppedAt": "…",
  "meterValues": [ { "timestamp": "…", "value": "750", "unit": "Wh" } ] }
```

In code these are `Documents/ChargePointDocument.cs` and `TransactionDocument.cs`.

## Embed vs reference - the key modeling decision

- **Embed** when the child data is owned by, and read with, the parent and doesn't
  grow without bound. Connectors belong to a charge point; meter values belong to a
  transaction → embed. One read returns the whole aggregate; one write updates it
  atomically (a document write is atomic).
- **Reference** (store an id, look it up separately) when data is shared, queried
  independently, or unbounded. Here, a transaction stores `chargePointId` (a
  reference) rather than embedding the whole station, because the station lives on
  its own and outlives any one session.

Rule of thumb: *"What do I read/write together?"* → that's an aggregate → one document.

## The collections in this project

| Collection   | `_id`             | Shape                                            |
| ------------ | ----------------- | ------------------------------------------------ |
| `chargePoints` | string (CP id)   | station + embedded `connectors[]`                |
| `transactions` | int (auto)       | session + embedded `meterValues[]`               |
| `messageLog`   | ObjectId (Mongo-style) | one document per OCPP frame (append-only)  |

See them live in the app's **NoSQL** tab, or via `GET /api/db/...`.

## Things to be ready to talk about

- **No schema enforcement.** Documents in a collection can differ; the app code is
  responsible for shape. Flexible, but you must be disciplined.
- **No joins / no transactions across documents.** You model so that one business
  operation touches one document. (We update one charge-point doc, or one
  transaction doc, per message.)
- **Atomicity is per-document.** Embedding keeps related updates in a single atomic
  write; that's a reason to embed.
- **Denormalization & duplication** are normal - you optimize for read patterns,
  sometimes storing data more than once, and keep copies in sync in code.
- **Ids.** Document stores happily generate ids: LiteDB auto-increments an `int`
  `_id` (we use that as the OCPP `transactionId`) and offers Mongo-style `ObjectId`
  (we use that for the append-only audit log).
- **Indexes still matter.** We index `transactions.StartedAt` and
  `messageLog.Timestamp` for the dashboard's "newest first" queries
  (`Data/DocumentStore.cs`).

## Mapping LiteDB → MongoDB (for the interview)

| Concept            | LiteDB                              | MongoDB                         |
| ------------------ | ----------------------------------- | ------------------------------- |
| database           | one file (`ocpp.db`)                | a server / Atlas cluster        |
| collection         | `db.GetCollection<T>("name")`       | `db.collection('name')`         |
| document id        | `_id` (auto int / ObjectId)         | `_id` (ObjectId)                |
| insert/upsert      | `col.Insert / Upsert`               | `insertOne / updateOne(upsert)` |
| query              | `col.FindById / FindAll / Query()`  | `findOne / find`                |
| embedded arrays    | nested POCO lists                   | nested arrays                   |

The API would look very similar against MongoDB via the official C# driver; only
the connection and the collection-access call change.
