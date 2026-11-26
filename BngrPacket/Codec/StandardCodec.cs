using System.Buffers.Binary;
using System.Text.Json;

namespace BngrPacket.Codec;

public sealed class StandardCodec : IPacketCodec
{
    public static StandardCodec Instance { get; } = new();
    
    public const int PACKET_LENGTH_SIZE = sizeof(uint);
    public const int PACKET_ID_SIZE = sizeof(ushort);

    public const int PACKET_HEADER_SIZE =
        PACKET_LENGTH_SIZE + PACKET_ID_SIZE;

    public const int MAX_PACKET_SIZE = 1024 * 1024;
    
   
    
    private readonly JsonSerializerOptions _options;
    
    public string Description => "Default Packet Codec for BngrPacket";
    public CodecId Id => 1;
    
    private StandardCodec()
    {
        _options = new JsonSerializerOptions();
    }
    
    public byte[] ToBytes(Packet packet)
    {
        ArgumentNullException.ThrowIfNull(packet);

        byte[] payload = JsonSerializer.SerializeToUtf8Bytes(
            packet,
            packet.GetType(),
            _options);

        int packetSize = checked(
            PacketHeader.SIZE + payload.Length);

        if (packetSize > MAX_PACKET_SIZE)
            throw new InvalidDataException(
                "Packet exceeds maximum size.");

        byte[] bytes = new byte[packetSize];

        var header = new PacketHeader(
            (uint)packetSize,
            Id,
            packet.Id);

        header.Write(bytes);

        payload.AsSpan().CopyTo(
            bytes.AsSpan(PacketHeader.SIZE));

        return bytes;
    }

    public Packet FromBytes(byte[] bytes)
    {
        ValidatePacket(bytes);

        PacketId packetId = PacketHeader.Read(bytes).PacketId;



        ReadOnlySpan<byte> payload =
            bytes.AsSpan(PACKET_HEADER_SIZE);

        Packet packet = JsonSerializer.Deserialize(
                            payload,
                            typeof(Packet),
                            _options) as Packet
                        ?? throw new JsonException(
                            "Failed to deserialize packet.");

        if (packet.Id != packetId)
            throw new InvalidDataException(
                "Packet ID does not match header.");

        return packet;
    }

    public TPacket FromBytes<TPacket>(byte[] bytes) where TPacket : Packet
    {
        ValidatePacket(bytes);

        ReadOnlySpan<byte> payload =
            bytes.AsSpan(PACKET_HEADER_SIZE);

        TPacket packet = JsonSerializer.Deserialize<TPacket>(
                             payload,
                             _options)
                         ?? throw new JsonException(
                             "Failed to deserialize packet.");

        if (packet.Id != PacketHeader.Read(bytes).PacketId)
            throw new InvalidDataException(
                "Packet ID does not match requested type.");

        return packet;
    }

    public bool IsValid(byte[]? packet)
    {
        if (packet is null ||
            packet.Length < PacketHeader.SIZE ||
            packet.Length > MAX_PACKET_SIZE)
        {
            return false;
        }

        PacketHeader header = PacketHeader.Read(packet);

        return header.PacketSize == (uint)packet.Length
               && header.CodecId == Id;
    }
    
    private void ValidatePacket(byte[]? packet)
    {
        if (!IsValid(packet))
            throw new InvalidDataException(
                "Invalid packet structure.");
    }
}