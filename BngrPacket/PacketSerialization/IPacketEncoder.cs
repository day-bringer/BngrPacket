namespace BngrPacket.PacketSerialization;

public interface IPacketEncoder
{
    public byte[] Encode(Packet packet);
}