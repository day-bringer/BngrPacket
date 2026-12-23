using BngrPacket.Serialization;

namespace BngrPacket.Management;

public abstract class PacketDeserializer(IReadOnlyDictionary<PacketId, IDeserializable> packetDeserializers)
{
    public IDeserializable? GetDeserializer(PacketId packetId)
    {
        packetDeserializers.TryGetValue(packetId, out var deserializer);
        return deserializer;
    }

    public Packet? DeserializePacket(ReadOnlySpan<byte> rawPacket)
    {
        PacketId? packetId = BngrPacket.PacketIdFromRawPacket(rawPacket);
        
        if (packetId == null)
            return null;
        
        bool hasDeserializer = packetDeserializers.TryGetValue(packetId.Value, out var deserializer);
        
        return hasDeserializer ? deserializer!.FromBytes(rawPacket) : null;
    }
    
    public Packet? DeserializePacket(ReadOnlyMemory<byte> rawPacket)
    {
        PacketId? packetId = BngrPacket.PacketIdFromRawPacket(rawPacket.Span);
        
        if (packetId == null)
            return null;
        
        bool hasDeserializer = packetDeserializers.TryGetValue(packetId.Value, out var deserializer);
        
        return hasDeserializer ? deserializer!.FromBytes(rawPacket.Span) : null;
    }
}