using System.Reflection;
using BngrPacket.Attributes;

namespace BngrPacket.PacketSerialization;

public static class PacketReflection
{
    public static MemberInfo[] GetSerializableMembers(Type type)
    {
        return type
            .GetMembers(BindingFlags.Public | BindingFlags.Instance)
            .Where(member =>
                member.IsDefined(typeof(PacketFieldAttribute), true))
            .OrderBy(member =>
                member.GetCustomAttribute<PacketFieldAttribute>()!.Order)
            .ToArray();
    }
    
    public static object? GetValue(MemberInfo member, object instance)
    {
        return member switch
        {
            PropertyInfo property => property.GetValue(instance),
            FieldInfo field => field.GetValue(instance),

            _ => throw new NotSupportedException()
        };
    }

    public static Type GetMemberType(MemberInfo member)
    {
        return member switch
        {
            PropertyInfo property => property.PropertyType,
            FieldInfo field => field.FieldType,

            _ => throw new NotSupportedException()
        };
    }
}