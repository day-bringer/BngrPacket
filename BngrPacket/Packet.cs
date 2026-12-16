using System.Text.Json.Serialization;

namespace BngrPacket;

public abstract class Packet
{
    public abstract PacketId PacketId { get; }
    public abstract byte[] ToBytes();
    
}