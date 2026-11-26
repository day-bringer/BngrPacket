namespace BngrPacket.Attributes;

[AttributeUsage(
    AttributeTargets.Property | AttributeTargets.Field,
    AllowMultiple = false,
    Inherited = true)]
public sealed class PacketFieldAttribute : Attribute
{
    public int Order { get; }

    public PacketFieldAttribute(int order)
    {
        Order = order;
    }
}