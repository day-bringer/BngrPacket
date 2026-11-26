namespace BngrPacket.Codec;

public interface IPacketCodec
{
    public string Description { get; }
    public CodecId Id { get; }
    
    public byte[] ToBytes(Packet packet);

    public Packet FromBytes(byte[] bytes);
    public TPacket FromBytes<TPacket>(byte[] bytes) where TPacket : Packet;
    public bool IsValid(byte[]? packet);
    
}