using System.Buffers.Binary;
using System.Text.Json.Serialization;
using BngrPacket.Serialization;

namespace BngrPacket;

/// <summary>
/// Represents the base implementation of a BngrPacket, providing
/// standardized packet serialization, header construction, and
/// raw packet validation.
/// </summary>
/// <remarks>
/// All packets consist of a fixed-size, 6-byte header followed by
/// a variable-length payload.
///
/// The header contains:
/// <list type="bullet">
///     <item>A 4-byte unsigned integer representing the total packet length.</item>
///     <item>A 2-byte unsigned short representing the packet identifier.</item>
/// </list>
///
/// All header fields are encoded using little-endian byte ordering.
/// Derived classes are responsible for providing their packet identifier
/// and implementing payload serialization.
/// </remarks>
public abstract class BngrPacket : Packet, ISerializable
{
    /// <summary>
    /// Represents the fixed size, in bytes, of the packet header.
    /// </summary>
    /// <remarks>
    /// Consists of a 4-byte packet length and a 2-byte packet identifier.
    /// </remarks>
    [JsonIgnore]
    public const int HEADER_BYTES_SIZE = 6;
    
    
    /// <summary>
    /// Gets the identifier associated with this packet type.
    /// </summary>
    /// <remarks>
    /// Used to identify the packet type during packet processing
    /// and deserialization.
    /// </remarks>
    [JsonIgnore]
    public abstract PacketId Id { get; }
    /// <summary>
    /// Serializes the packet-specific payload into a sequence of bytes.
    /// </summary>
    /// <returns>
    /// A read-only span containing the serialized packet payload,
    /// excluding the packet header.
    /// </returns>
    /// <remarks>
    /// Derived classes must implement this method to define how their
    /// packet-specific data is serialized. Implementations should return
    /// consistent data across calls when the packet state is unchanged.
    /// </remarks>
    protected abstract ReadOnlySpan<byte> PayloadToBytes();
    
    /// <summary>
    /// Serializes the complete packet, including its header and payload,
    /// into a read-only sequence of bytes.
    /// </summary>
    /// <returns>
    /// A <see cref="ReadOnlySpan{T}"/> of bytes containing the complete
    /// serialized packet in the format defined by <see cref="PacketFormat"/>.
    /// </returns>
    /// <remarks>
    /// The packet header is constructed automatically using the packet
    /// identifier and the total serialized packet length. The serialized
    /// payload is appended immediately after the header.
    /// 
    /// All header fields are encoded using little-endian byte ordering.
    /// The returned span provides read-only access to the serialized packet.
    /// </remarks>
    public ReadOnlySpan<byte> ToBytes()
    {
        ReadOnlySpan<byte> payload = PayloadToBytes();
        Span<byte> buffer = GetBufferWithHeader(payload.Length);
        
        payload.CopyTo(buffer[HEADER_BYTES_SIZE..]);

        return buffer;
    }

    /// <summary>
    /// Creates a buffer sized to accommodate the complete serialized
    /// packet and initializes its header.
    /// </summary>
    /// <returns>
    /// A byte span containing the initialized packet header and
    /// reserved space for the serialized payload.
    /// </returns>
    /// <remarks>
    /// The packet length includes both the header and payload.
    /// Header fields are written using little-endian byte ordering.
    /// The payload region remains uninitialized with packet data.
    /// </remarks>
    /// <exception cref="OverflowException">
    /// Thrown if the calculated packet length cannot be represented
    /// as an unsigned 32-bit integer during checked conversion.
    /// </exception>
    private Span<byte> GetBufferWithHeader(int payloadSize)
    {
        uint packetLength = uint.CreateChecked(payloadSize + HEADER_BYTES_SIZE);
        Span<byte> buffer = new byte[packetLength];
        
        BinaryPrimitives.WriteUInt32LittleEndian(buffer, packetLength);
        BinaryPrimitives.WriteUInt16LittleEndian(buffer[sizeof(uint)..], Id);
        return buffer.ToArray();
    }
    /// <summary>
    /// Determines whether a raw byte sequence conforms to the
    /// structural requirements of a serialized BngrPacket.
    /// </summary>
    /// <param name="rawPacket">
    /// A read-only span containing the complete raw packet,
    /// including its header and payload.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if the packet contains a complete header,
    /// its declared length matches its actual length, and its header
    /// fields can be read successfully; otherwise,
    /// <see langword="false"/>.
    /// </returns>
    /// <remarks>
    /// This method performs structural validation only. It does not
    /// verify whether the packet identifier corresponds to a known
    /// packet type, whether the payload can be deserialized, or
    /// whether the packet has been corrupted or modified.
    ///
    /// This method does not modify the supplied buffer.
    /// </remarks>
    public static bool ValidateRawPacket(ReadOnlySpan<byte> rawPacket)
    {
        // Ensure the packet contains a complete header.
        if (rawPacket.Length < HEADER_BYTES_SIZE)
            return false;

        // Read the declared packet length.
        bool packetLengthValid = BinaryPrimitives.TryReadUInt32LittleEndian(rawPacket, out var packetLength);

        if (!packetLengthValid)
            return false;
        
        // Ensure the declared length matches the actual length.
        if (packetLength != (uint)rawPacket.Length)
            return false;

        // Read and validate the packet ID.
        bool packetIdValid = BinaryPrimitives.TryReadUInt16LittleEndian(rawPacket[sizeof(uint)..], out _);
        
        return packetIdValid;
    }
    
    /// <summary>
    /// Determines whether a raw packet conforms to the structural
    /// requirements of a serialized BngrPacket and matches the specified
    /// target packet identifier.
    /// </summary>
    /// <param name="rawPacket">
    /// A read-only span containing the complete raw packet, including
    /// its header and payload.
    /// </param>
    /// <param name="targetId">
    /// The expected <see cref="PacketId"/> against which the packet's
    /// identifier is compared.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if the packet contains a complete header,
    /// its declared length matches its actual length, and its packet
    /// identifier matches <paramref name="targetId"/>; otherwise,
    /// <see langword="false"/>.
    /// </returns>
    /// <remarks>
    /// This method performs structural and packet type validation by
    /// verifying the following conditions:
    /// <list type="bullet">
    ///     <item>The packet contains a complete 6-byte header.</item>
    ///     <item>The declared packet length can be read successfully.</item>
    ///     <item>The declared packet length matches the actual buffer length.</item>
    ///     <item>The packet identifier can be read successfully.</item>
    ///     <item>The packet identifier matches the expected identifier.</item>
    /// </list>
    ///
    /// All header fields are interpreted using little-endian byte ordering.
    ///
    /// Unlike <see cref="ValidateRawPacket(ReadOnlySpan{byte})"/>, this
    /// overload additionally verifies that the packet identifier matches
    /// the specified target identifier.
    ///
    /// This method does not validate payload integrity, payload
    /// deserializability, or whether the packet identifier corresponds
    /// to a registered packet type.
    ///
    /// This method does not modify the supplied buffer or allocate
    /// additional memory.
    /// </remarks>
    public static bool ValidateRawPacket(ReadOnlySpan<byte> rawPacket, PacketId targetId)
    {
        // Ensure the packet contains a complete header.
        if (rawPacket.Length < HEADER_BYTES_SIZE)
            return false;

        // Read the declared packet length.
        bool packetLengthValid = BinaryPrimitives.TryReadUInt32LittleEndian(rawPacket, out var packetLength);

        if (!packetLengthValid)
            return false;
        
        // Ensure the declared length matches the actual length.
        if (packetLength != (uint)rawPacket.Length)
            return false;

        // Read and validate the packet ID.
        bool packetIdValid = BinaryPrimitives.TryReadUInt16LittleEndian(rawPacket[sizeof(uint)..], out var testId);
        
        //If couldnt read packetId return false
        if(!packetIdValid)
            return false;
        
        //ensure testId and target id are same
        return testId == targetId;
    }
    /// <summary>
    /// Determines whether the packet identifier contained within a raw
    /// packet's header matches the specified target packet type.
    /// </summary>
    /// <param name="rawPacket">
    /// A read-only span containing the raw packet, including its header
    /// and optional payload.
    /// </param>
    /// <param name="targetType">
    /// The expected <see cref="PacketId"/> against which the packet's
    /// identifier is compared.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if the raw packet contains a complete header
    /// and its packet identifier matches <paramref name="targetType"/>;
    /// otherwise, <see langword="false"/>.
    /// </returns>
    /// <remarks>
    /// The packet identifier is read as a 2-byte unsigned integer using
    /// little-endian byte ordering, immediately following the 4-byte
    /// packet length field.
    ///
    /// This method validates only the packet identifier and minimum header
    /// size. It does not validate the declared packet length, payload
    /// integrity, or whether the packet identifier corresponds to a
    /// registered packet type.
    ///
    /// Use <see cref="ValidateRawPacket"/> to perform additional
    /// structural validation of the raw packet.
    ///
    /// This method does not modify the supplied buffer or allocate
    /// additional memory.
    /// </remarks>
    public static bool ValidatePacketType(ReadOnlySpan<byte> rawPacket, PacketId targetType)
    {
        if(rawPacket.Length < HEADER_BYTES_SIZE)
            return false;
        
        bool validTestId = BinaryPrimitives.TryReadUInt16LittleEndian(rawPacket[sizeof(uint)..], out var testId);
        
        if(!validTestId)
            return false;
        
        return targetType == testId;
    }
    /// <summary>
    /// Extracts the declared packet length from the header of a raw packet.
    /// </summary>
    /// <param name="rawPacket">
    /// A read-only span containing the raw packet, including its header
    /// and optional payload.
    /// </param>
    /// <returns>
    /// The declared packet length as an unsigned 32-bit integer if the
    /// packet contains a complete header and the length field can be read
    /// successfully; otherwise, <see langword="null"/>.
    /// </returns>
    /// <remarks>
    /// The packet length is read from the first 4 bytes of the header
    /// using little-endian byte ordering. The declared length represents
    /// the total packet size, including both the header and payload.
    ///
    /// This method does not verify that the declared packet length matches
    /// the actual buffer length, nor does it validate the packet identifier
    /// or payload.
    ///
    /// Use <see cref="ValidateRawPacket(ReadOnlySpan{byte})"/> to perform
    /// structural validation of the raw packet.
    ///
    /// This method does not modify the supplied buffer or allocate
    /// additional memory.
    /// </remarks>
    public static uint? PacketLengthFromRawPacket(ReadOnlySpan<byte> rawPacket)
    {
        if(rawPacket.Length < HEADER_BYTES_SIZE)
            return null;
        
        bool packetLengthValid = BinaryPrimitives.TryReadUInt32LittleEndian(rawPacket, out var packetLength);
        
        if (!packetLengthValid)
            return null;
        
        return packetLength;
    }
    /// <summary>
    /// Extracts the packet identifier from the header of a raw packet.
    /// </summary>
    /// <param name="rawPacket">
    /// A read-only span containing the raw packet, including its header
    /// and optional payload.
    /// </param>
    /// <returns>
    /// The <see cref="PacketId"/> contained within the packet header if
    /// the header is complete and the identifier can be read successfully;
    /// otherwise, <see langword="null"/>.
    /// </returns>
    /// <remarks>
    /// The packet identifier is read as a 2-byte unsigned integer using
    /// little-endian byte ordering, immediately following the 4-byte
    /// packet length field.
    ///
    /// This method does not verify that the packet identifier corresponds
    /// to a registered packet type, that the declared packet length
    /// matches the actual buffer length, or that the payload is valid.
    ///
    /// Use <see cref="ValidateRawPacket(ReadOnlySpan{byte})"/> to perform
    /// structural validation of the raw packet.
    ///
    /// This method does not modify the supplied buffer or allocate
    /// additional memory.
    /// </remarks>
    public static PacketId? PacketIdFromRawPacket(ReadOnlySpan<byte> rawPacket)
    {
        if(rawPacket.Length < HEADER_BYTES_SIZE)
            return null;
        
        bool packetIdValid = BinaryPrimitives.TryReadUInt16LittleEndian(rawPacket[sizeof(uint)..], out var id);
        
        if (!packetIdValid)
            return null;
        
        return id;
    }
    /// <summary>
    /// Gets a human-readable representation of the serialized
    /// packet's binary format.
    /// </summary>
    /// <value>
    /// A string describing the order and size of the packet length,
    /// packet identifier, and variable-length payload.
    /// </value>
    [JsonIgnore]
    public static string PacketFormat => $"[PacketLength (4 bytes)] + PacketId (4 bytes) + [Payload (n bytes)]";
    
}