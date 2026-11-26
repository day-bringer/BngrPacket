namespace BngrPacket;

public readonly record struct PacketId(ushort Value)
{
    public static implicit operator PacketId(ushort value) => new(value);
    
    public static implicit operator ushort(PacketId id) => id.Value;
    
    public override string ToString()
        =>  $"{Value}"; 
    
}