namespace BngrPacket.Serialization;

public interface IStaticDeserializable
{
    static abstract Packet? FromBytes(
        ReadOnlySpan<byte> packetData);
    
    
}