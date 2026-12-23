using BngrPacket.Serialization;

namespace BngrPacket.Management;

/// <summary>
/// Provides a base implementation for resolving packet deserializers
/// and converting raw packet data into packet instances.
/// </summary>
/// <param name="packetDeserializers">
/// A read-only dictionary mapping packet identifiers to their
/// associated deserialization implementations.
/// </param>
/// <remarks>
/// Packet deserializers are resolved using the packet identifier
/// extracted from the raw packet data.
///
/// Deserialization is delegated to the corresponding
/// <see cref="IDeserializable"/> implementation.
///
/// Thread safety depends on the underlying dictionary and the
/// registered deserializer implementations. The read-only dictionary
/// interface does not guarantee that the underlying collection
/// is immutable.
/// </remarks>
public abstract class PacketDeserializer(
    IReadOnlyDictionary<PacketId, IDeserializable> packetDeserializers)
{
    /// <summary>
    /// Retrieves the deserializer associated with the specified
    /// packet identifier.
    /// </summary>
    /// <param name="packetId">
    /// The identifier of the packet whose deserializer is requested.
    /// </param>
    /// <returns>
    /// The associated <see cref="IDeserializable"/> implementation
    /// if one is registered; otherwise, <see langword="null"/>.
    /// </returns>
    public IDeserializable? GetDeserializer(PacketId packetId)
    {
        packetDeserializers.TryGetValue(packetId, out var deserializer);
        return deserializer;
    }

    /// <summary>
    /// Deserializes raw packet data into its corresponding
    /// <see cref="Packet"/> instance.
    /// </summary>
    /// <param name="rawPacket">
    /// A read-only span containing the raw packet data, including
    /// the information required to extract its packet identifier.
    /// </param>
    /// <returns>
    /// The deserialized <see cref="Packet"/> instance, or
    /// <see langword="null"/> if the packet identifier cannot be
    /// extracted, no corresponding deserializer is registered,
    /// or the deserializer returns <see langword="null"/>.
    /// </returns>
    /// <remarks>
    /// The packet identifier is extracted from the raw packet data
    /// and used to resolve the appropriate deserializer.
    ///
    /// The complete raw packet is passed to the resolved
    /// deserializer without creating an intermediate byte array.
    ///
    /// Packet validation and reconstruction are delegated to
    /// the resolved deserializer. Exceptions encountered during
    /// identifier extraction or deserialization are not intercepted
    /// and propagate to the caller.
    /// </remarks>
    public Packet? DeserializePacket(ReadOnlySpan<byte> rawPacket)
    {
        PacketId? packetId =
            BngrPacket.PacketIdFromRawPacket(rawPacket);

        if (packetId == null)
            return null;

        bool hasDeserializer = packetDeserializers.TryGetValue(
            packetId.Value, out var deserializer);

        return hasDeserializer
            ? deserializer!.FromBytes(rawPacket)
            : null;
    }

    /// <summary>
    /// Deserializes raw packet data contained within a read-only
    /// memory region into its corresponding <see cref="Packet"/>
    /// instance.
    /// </summary>
    /// <param name="rawPacket">
    /// A read-only memory region containing the raw packet data,
    /// including the information required to extract its packet
    /// identifier.
    /// </param>
    /// <returns>
    /// The deserialized <see cref="Packet"/> instance, or
    /// <see langword="null"/> if the packet identifier cannot be
    /// extracted, no corresponding deserializer is registered,
    /// or the deserializer returns <see langword="null"/>.
    /// </returns>
    /// <remarks>
    /// The underlying memory is accessed through its read-only
    /// span without creating an intermediate byte array.
    ///
    /// Packet validation and reconstruction are delegated to
    /// the resolved deserializer. Exceptions encountered during
    /// identifier extraction or deserialization are not intercepted
    /// and propagate to the caller.
    /// </remarks>
    public Packet? DeserializePacket(ReadOnlyMemory<byte> rawPacket)
    {
        PacketId? packetId =
            BngrPacket.PacketIdFromRawPacket(rawPacket.Span);

        if (packetId == null)
            return null;

        bool hasDeserializer = packetDeserializers.TryGetValue(
            packetId.Value, out var deserializer);

        return hasDeserializer
            ? deserializer!.FromBytes(rawPacket.Span)
            : null;
    }
}