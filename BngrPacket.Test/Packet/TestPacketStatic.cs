using System.Text.Json.Serialization;
using BngrPacket.Serialization;
using JsonSerializer = System.Text.Json.JsonSerializer;

namespace BngrPacket.Test.Packet;

internal class TestPacketStatic : BngrPacket, IStaticDeserializable
{
    public static PacketId PacketId => 1;
    [JsonIgnore]
    public override PacketId Id => PacketId;
    
    public Guid RandomId { get; init; } = Guid.NewGuid();
    protected override ReadOnlySpan<byte> PayloadToBytes()
    {
        return JsonSerializer.SerializeToUtf8Bytes(this, GetType());
    }

    public static TestPacketStatic? FromBytes(ReadOnlySpan<byte> packetData)
    {
        if(!ValidateRawPacket(packetData, PacketId))
            return null;
        
        return JsonSerializer.Deserialize<TestPacketStatic>(packetData[HEADER_BYTES_SIZE..]) ?? null;
    }

    static global::BngrPacket.Packet? IStaticDeserializable.FromBytes(ReadOnlySpan<byte> packetData)
    {
        return FromBytes(packetData);
    }
}