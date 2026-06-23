using System.Text.Json;
using OcppLearning.Ocpp;

namespace OcppLearning.Tests;

// Tests for the OCPP-J wire format: parsing raw frames into typed messages and
// serializing replies back to the exact [type, id, ...] array shape.
public class OcppMessageParserTests
{
    [Fact]
    public void Parse_Call_ExtractsIdActionAndPayload()
    {
        var raw = """[2, "abc123", "BootNotification", {"chargePointVendor": "Acme", "chargePointModel": "X1"}]""";

        var message = OcppMessageParser.Parse(raw);

        var call = Assert.IsType<OcppCall>(message);
        Assert.Equal("abc123", call.UniqueId);
        Assert.Equal("BootNotification", call.Action);
        Assert.Equal("Acme", call.Payload.GetProperty("chargePointVendor").GetString());
    }

    [Fact]
    public void Parse_CallResult_ExtractsPayload()
    {
        var raw = """[3, "abc123", {"status": "Accepted"}]""";

        var message = OcppMessageParser.Parse(raw);

        var result = Assert.IsType<OcppCallResult>(message);
        Assert.Equal("abc123", result.UniqueId);
        Assert.Equal("Accepted", result.Payload.GetProperty("status").GetString());
    }

    [Fact]
    public void Parse_CallError_ExtractsCodeAndDescription()
    {
        var raw = """[4, "abc123", "NotImplemented", "no handler", {}]""";

        var message = OcppMessageParser.Parse(raw);

        var error = Assert.IsType<OcppCallError>(message);
        Assert.Equal("NotImplemented", error.ErrorCode);
        Assert.Equal("no handler", error.ErrorDescription);
    }

    [Fact]
    public void SerializeCallResult_ProducesExactArrayShape()
    {
        var json = OcppMessageParser.SerializeCallResult("abc123", new { currentTime = "2026-06-28T12:00:00Z" });

        Assert.Equal("""[3,"abc123",{"currentTime":"2026-06-28T12:00:00Z"}]""", json);
    }

    [Fact]
    public void SerializeCallError_ProducesExactArrayShape()
    {
        var json = OcppMessageParser.SerializeCallError("abc123", "NotImplemented", "nope");

        Assert.Equal("""[4,"abc123","NotImplemented","nope",{}]""", json);
    }

    [Fact]
    public void SerializeThenParse_RoundTrips()
    {
        var json = OcppMessageParser.SerializeCallResult("id-1", new { status = "Accepted", interval = 60 });

        var result = Assert.IsType<OcppCallResult>(OcppMessageParser.Parse(json));
        Assert.Equal("id-1", result.UniqueId);
        Assert.Equal(60, result.Payload.GetProperty("interval").GetInt32());
    }

    // --- Malformed frames must raise OcppFramingException (so the handler can
    //     answer with a CALLERROR) rather than throwing something unexpected. ---

    [Fact]
    public void Parse_InvalidJson_ThrowsFraming()
    {
        var ex = Assert.Throws<OcppFramingException>(() => OcppMessageParser.Parse("not json at all"));
        Assert.Equal(OcppErrorCodes.ProtocolError, ex.ErrorCode);
    }

    [Fact]
    public void Parse_NotAnArray_ThrowsFraming()
    {
        Assert.Throws<OcppFramingException>(() => OcppMessageParser.Parse("""{"hello": "world"}"""));
    }

    [Fact]
    public void Parse_TooFewElements_ThrowsFraming()
    {
        Assert.Throws<OcppFramingException>(() => OcppMessageParser.Parse("""[2, "id"]"""));
    }

    [Fact]
    public void Parse_UnknownMessageType_ThrowsFramingAndKeepsId()
    {
        var ex = Assert.Throws<OcppFramingException>(() => OcppMessageParser.Parse("""[9, "id-42", "x"]"""));
        Assert.Equal("id-42", ex.UniqueId);
    }

    [Fact]
    public void Parse_CallWithoutPayload_ThrowsFraming()
    {
        Assert.Throws<OcppFramingException>(() => OcppMessageParser.Parse("""[2, "id", "Heartbeat"]"""));
    }
}
