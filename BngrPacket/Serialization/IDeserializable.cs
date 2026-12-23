namespace BngrPacket.Serialization;

public interface IDeserializable<out TPacket> : IDeserializable
    where TPacket : Packet
{
    new TPacket? FromBytes(ReadOnlySpan<byte> packetData);
    
    Packet? IDeserializable.FromBytes(ReadOnlySpan<byte> packetData)
    {
        return FromBytes(packetData);
    }
}
public interface IDeserializable
{
    Packet? FromBytes(ReadOnlySpan<byte> packetData);
}