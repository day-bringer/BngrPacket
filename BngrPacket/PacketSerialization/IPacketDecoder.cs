namespace BngrPacket.PacketSerialization;

public interface IPacketDecoder
{
    public Packet Decode(ReadOnlySpan<byte> data);
}