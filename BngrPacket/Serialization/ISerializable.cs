namespace BngrPacket.Serialization;

public interface ISerializable
{
    public ReadOnlySpan<Byte> ToBytes();
}