using OcppLearning.Data;
using OcppLearning.Documents;

namespace OcppLearning.Ocpp;

/// <summary>
/// Processes one inbound frame: writes the audit log (inbound + outbound), keeps
/// the charge point's "last seen" fresh, and routes the call to a handler.
///
/// Because LiteDB is a thread-safe singleton (no change-tracking, no unit-of-work
/// to scope), this whole class is a plain singleton - far simpler than the
/// per-request scoping a relational ORM typically needs.
/// </summary>
public class OcppMessageProcessor
{
    private readonly DocumentStore _store;
    private readonly OcppMessageRouter _router;
    private readonly TimeProvider _clock;
    private readonly ILogger<OcppMessageProcessor> _logger;

    public OcppMessageProcessor(DocumentStore store, OcppMessageRouter router, TimeProvider clock,
        ILogger<OcppMessageProcessor> logger)
    {
        _store = store;
        _router = router;
        _clock = clock;
        _logger = logger;
    }

    /// <summary>Handle one raw inbound frame; returns the reply to send (or null).</summary>
    public async Task<string?> ProcessAsync(string chargePointId, string raw, CancellationToken ct)
    {
        var now = _clock.GetUtcNow().UtcDateTime;

        // Understand the frame (even malformed frames are still audited).
        OcppMessage? message = null;
        OcppFramingException? framingError = null;
        try { message = OcppMessageParser.Parse(raw); }
        catch (OcppFramingException ex) { framingError = ex; }

        TouchChargePoint(chargePointId, now);
        WriteLog(chargePointId, "In", message, raw, now);

        // Decide the reply.
        string? reply;
        if (framingError is not null)
            reply = OcppMessageParser.SerializeCallError(framingError.UniqueId, framingError.ErrorCode, framingError.Message);
        else if (message is OcppCall call)
            reply = await _router.HandleCallAsync(chargePointId, call, ct);
        else
            reply = null; // a CALLRESULT/CALLERROR from the charge point - nothing to answer

        if (reply is not null)
        {
            var replyMessage = OcppMessageParser.Parse(reply); // our replies are always valid
            WriteLog(chargePointId, "Out", replyMessage, reply, _clock.GetUtcNow().UtcDateTime);
        }

        return reply;
    }

    /// <summary>Upsert the charge point document and bump its LastSeenAt.</summary>
    private void TouchChargePoint(string chargePointId, DateTime now)
    {
        var col = _store.ChargePoints;
        var cp = col.FindById(chargePointId);
        if (cp is null)
        {
            col.Insert(new ChargePointDocument { Id = chargePointId, FirstSeenAt = now, LastSeenAt = now });
        }
        else
        {
            cp.LastSeenAt = now;
            col.Update(cp);
        }
    }

    /// <summary>Append one audit-log document for a frame.</summary>
    private void WriteLog(string chargePointId, string direction, OcppMessage? message, string raw, DateTime at)
    {
        _store.Messages.Insert(new MessageLogDocument
        {
            ChargePointId = chargePointId,
            Direction = direction,
            MessageType = message is null ? null : (int)message.MessageType,
            Action = (message as OcppCall)?.Action,
            UniqueId = message?.UniqueId,
            Payload = raw,
            Timestamp = at,
        });
    }
}
