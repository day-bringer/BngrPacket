using System.Text.Json;
using BngrPacket.Serialization;

namespace BngrPacket.Test.Packet;

internal class TestPacket : BngrPacket, IDeserializable<TestPacket>
{
    
    public override PacketId Id => 1;
    
    public Guid RandomId { get; init; } = Guid.NewGuid();
    protected override ReadOnlySpan<byte> PayloadToBytes()
    {
        return JsonSerializer.SerializeToUtf8Bytes(this, GetType());
    }

    public TestPacket? FromBytes(ReadOnlySpan<byte> packetData)
    {
        if(!ValidateRawPacket(packetData, Id))
            return null;
        
        return JsonSerializer.Deserialize<TestPacket>(packetData[HEADER_BYTES_SIZE..]) ?? null;
    }
}