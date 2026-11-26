namespace BngrPacket.Codec;

public readonly record struct CodecId(ushort Value)
{
    public static implicit operator CodecId(ushort value) => new(value);
    public static implicit operator ushort(CodecId id) => id.Value;

    public override string ToString()
        => $"{Value}";
}