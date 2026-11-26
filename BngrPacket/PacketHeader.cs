using System.Buffers.Binary;
using BngrPacket.Codec;

namespace BngrPacket;

public readonly record struct PacketHeader(uint PacketSize,
    CodecId CodecId,
    PacketId PacketId)
{
    public const int PACKET_LENGTH_SIZE = sizeof(uint);
    public const int CODEC_ID_SIZE = sizeof(ushort);
    public const int PACKET_ID_SIZE = sizeof(ushort);
    
    public const int SIZE =
        PACKET_LENGTH_SIZE +
        CODEC_ID_SIZE +
        PACKET_ID_SIZE;
    
    public void Write(Span<byte> destination)
    {
        if (destination.Length < SIZE)
            throw new ArgumentException(
                "Destination is too small.");

        BinaryPrimitives.WriteUInt32LittleEndian(
            destination, PacketSize);

        BinaryPrimitives.WriteUInt16LittleEndian(
            destination[4..], CodecId);

        BinaryPrimitives.WriteUInt16LittleEndian(
            destination[6..], PacketId);
    }

    public static PacketHeader Read(ReadOnlySpan<byte> source)
    {
        if (source.Length < SIZE)
            throw new InvalidDataException(
                "Incomplete packet header.");

        return new PacketHeader(
            BinaryPrimitives.ReadUInt32LittleEndian(source),
            BinaryPrimitives.ReadUInt16LittleEndian(source[4..]),
            BinaryPrimitives.ReadUInt16LittleEndian(source[6..])
        );
    }
}