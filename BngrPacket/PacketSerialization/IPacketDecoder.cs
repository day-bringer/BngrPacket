namespace BngrPacket.PacketSerialization;

public interface IPacketDecoder
{
    public Packet Decode(ReadOnlySpan<byte> data);
    public TPacket Decode<TPacket>(ReadOnlySpan<byte> data);
}