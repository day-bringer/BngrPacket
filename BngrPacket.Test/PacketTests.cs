using System.Buffers.Binary;
using System.Text;
using System.Text.Json;
using BngrPacket.Serialization;
using BngrPacket.Test.Packet;
using Xunit.Abstractions;

namespace BngrPacket.Test;

public class PacketTests
{
    private readonly ITestOutputHelper _output;
    
    public PacketTests(ITestOutputHelper output)
    {
        _output = output;
    }
    
    [Fact]
    public void ToBytes_ShouldReturnNonEmptyPacket()
    {
        // Arrange
        var packet = new TestPacketStatic();

        // Act
        ReadOnlySpan<byte> bytes = packet.ToBytes();

        // Assert
        Assert.True(bytes.Length > BngrPacket.HEADER_BYTES_SIZE);
    }

    [Fact]
    public void ToBytes_ShouldContainCorrectPacketLength()
    {
        // Arrange
        var packet = new TestPacketStatic();

        // Act
        ReadOnlySpan<byte> bytes = packet.ToBytes();

        uint packetLength =
            BinaryPrimitives.ReadUInt32LittleEndian(bytes);

        // Assert
        Assert.Equal((uint)bytes.Length, packetLength);
    }

    [Fact]
    public void ToBytes_ShouldContainCorrectPacketId()
    {
        // Arrange
        var packet = new TestPacketStatic();

        // Act
        ReadOnlySpan<byte> bytes = packet.ToBytes();

        ushort packetId =
            BinaryPrimitives.ReadUInt16LittleEndian(
                bytes[sizeof(uint)..]);

        // Assert
        Assert.Equal((ushort)TestPacketStatic.PacketId, packetId);
    }

    [Fact]
    public void ToBytes_ShouldContainCorrectPayload()
    {
        // Arrange
        var packet = new TestPacketStatic();

        // Act
        ReadOnlySpan<byte> bytes = packet.ToBytes();

        ReadOnlySpan<byte> payload =
            bytes[BngrPacket.HEADER_BYTES_SIZE..];

        var deserialized =
            JsonSerializer.Deserialize<TestPacketStatic>(payload);

        // Assert
        Assert.NotNull(deserialized);
        Assert.Equal(packet.RandomId, deserialized.RandomId);
    }

    [Fact]
    public void FromBytes_ShouldReturnCorrectPacketType()
    {
        // Arrange
        var packet = new TestPacketStatic();

        // Act
        var deserialized = TestPacketStatic.FromBytes(packet.ToBytes());

        // Assert
        Assert.NotNull(deserialized);
        Assert.IsType<TestPacketStatic>(deserialized);
    }

    [Fact]
    public void FromBytes_ShouldPreservePacketData()
    {
        // Arrange
        var packet = new TestPacketStatic();

        // Act
        var deserialized = TestPacketStatic.FromBytes(packet.ToBytes());

        // Assert
        Assert.NotNull(deserialized);
        Assert.Equal(packet.Id, deserialized.Id);
        Assert.Equal(packet.RandomId, deserialized.RandomId);
    }

    [Fact]
    public void FromBytes_ShouldReturnNewPacketInstance()
    {
        // Arrange
        var packet = new TestPacketStatic();

        // Act
        var deserialized = TestPacketStatic.FromBytes(packet.ToBytes());

        // Assert
        Assert.NotNull(deserialized);
        Assert.NotSame(packet, deserialized);
    }

    [Fact]
    public void FromBytes_ShouldReturnNull_WhenPacketIdIsIncorrect()
    {
        // Arrange
        var packet = new TestPacketStatic();
        byte[] bytes = packet.ToBytes().ToArray();

        BinaryPrimitives.WriteUInt16LittleEndian(
            bytes.AsSpan(sizeof(uint)),
            2);

        // Act
        var deserialized = TestPacketStatic.FromBytes(bytes);

        // Assert
        Assert.Null(deserialized);
    }

    [Fact]
    public void FromBytes_ShouldReturnNull_WhenPacketLengthIsIncorrect()
    {
        // Arrange
        var packet = new TestPacketStatic();
        byte[] bytes = packet.ToBytes().ToArray();

        BinaryPrimitives.WriteUInt32LittleEndian(
            bytes,
            (uint)bytes.Length + 1);

        // Act
        var deserialized = TestPacketStatic.FromBytes(bytes);

        // Assert
        Assert.Null(deserialized);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void FromBytes_ShouldReturnNull_WhenHeaderIsIncomplete(
        int bufferLength)
    {
        // Arrange
        byte[] bytes = new byte[bufferLength];

        // Act
        var deserialized = TestPacketStatic.FromBytes(bytes);

        // Assert
        Assert.Null(deserialized);
    }

    [Fact]
    public void FromBytes_ShouldReturnNull_WhenPayloadIsJsonNull()
    {
        // Arrange
        byte[] payload = "null"u8.ToArray();

        byte[] bytes =
            new byte[BngrPacket.HEADER_BYTES_SIZE + payload.Length];

        BinaryPrimitives.WriteUInt32LittleEndian(
            bytes, (uint)bytes.Length);

        BinaryPrimitives.WriteUInt16LittleEndian(
            bytes.AsSpan(sizeof(uint)),
            TestPacketStatic.PacketId);

        payload.AsSpan().CopyTo(
            bytes.AsSpan(BngrPacket.HEADER_BYTES_SIZE));

        // Act
        var deserialized = TestPacketStatic.FromBytes(bytes);

        // Assert
        Assert.Null(deserialized);
    }

    [Fact]
    public void FromBytes_ShouldThrowJsonException_WhenPayloadIsInvalid()
    {
        // Arrange
        var packet = new TestPacketStatic();
        byte[] bytes = packet.ToBytes().ToArray();

        bytes.AsSpan(BngrPacket.HEADER_BYTES_SIZE)
            .Fill(0xFF);

        // Act & Assert
        Assert.Throws<JsonException>(() =>
        {
            TestPacketStatic.FromBytes(bytes);
        });
    }

    [Fact]
    public void ToBytes_ShouldProduceIdenticalBytes_WhenStateIsUnchanged()
    {
        // Arrange
        var packet = new TestPacketStatic();

        // Act
        byte[] first = packet.ToBytes().ToArray();
        byte[] second = packet.ToBytes().ToArray();

        // Assert
        Assert.Equal(first, second);
    }

    [Fact]
    public void Serialization_ShouldPreserveBytes_AfterRoundTrip()
    {
        // Arrange
        var packet = new TestPacketStatic();
        byte[] originalBytes = packet.ToBytes().ToArray();

        // Act
        var deserialized = TestPacketStatic.FromBytes(originalBytes);

        // Assert
        Assert.NotNull(deserialized);

        byte[] deserializedBytes =
            deserialized.ToBytes().ToArray();

        Assert.Equal(originalBytes, deserializedBytes);
    }

    [Fact]
    public void FromBytes_ShouldWorkThroughInterface()
    {
        // Arrange
        var packet = new TestPacketStatic();

        // Act
        var deserialized =
            DeserializeThroughInterface<TestPacketStatic>(
                packet.ToBytes());

        // Assert
        var testPacket = Assert.IsType<TestPacketStatic>(deserialized);

        Assert.Equal(packet.RandomId, testPacket.RandomId);
    }
    
    [Fact]
    public void ToBytes_ShouldNotIncludeIdInJsonPayload()
    {
        // Arrange
        var packet = new TestPacketStatic();

        // Act
        ReadOnlySpan<byte> bytes = packet.ToBytes();
        ReadOnlySpan<byte> payload = bytes[BngrPacket.HEADER_BYTES_SIZE..];

        using JsonDocument document = JsonDocument.Parse(payload.ToArray());

        // Assert
        Assert.False(document.RootElement.TryGetProperty(
            nameof(TestPacketStatic.Id), out _));
    }
    
    [Fact]
    public void ToBytes_ShouldSerializePayloadWithoutPacketId()
    {
        // Arrange
        var packet = new TestPacketStatic();

        // Act
        ReadOnlySpan<byte> bytes = packet.ToBytes();
        ReadOnlySpan<byte> payload = bytes[BngrPacket.HEADER_BYTES_SIZE..];

        using JsonDocument document = JsonDocument.Parse(payload.ToArray());

        JsonElement root = document.RootElement;

        // Assert
        Assert.Equal(JsonValueKind.Object, root.ValueKind);

        Assert.False(root.TryGetProperty(
            nameof(TestPacketStatic.Id), out _));

        Assert.True(root.TryGetProperty(
            nameof(TestPacketStatic.RandomId), out var randomId));

        Assert.Equal(packet.RandomId, randomId.GetGuid());
    }
    
    [Fact]
    public void ToBytes_PrintPacketContents()
    {
        // Arrange
        var packet = new TestPacketStatic();

        // Act
        ReadOnlySpan<byte> bytes = packet.ToBytes();

        ReadOnlySpan<byte> header = 
            bytes[..BngrPacket.HEADER_BYTES_SIZE];

        ReadOnlySpan<byte> payload = 
            bytes[BngrPacket.HEADER_BYTES_SIZE..];

        // Output
        _output.WriteLine($"Packet Type: {packet.GetType().Name}");
        _output.WriteLine($"Packet ID: {packet.Id}");
        _output.WriteLine($"Packet Length: {bytes.Length} bytes");
        _output.WriteLine($"Payload Length: {payload.Length} bytes");

        _output.WriteLine($"Header (HEX): {Convert.ToHexString(header)}");
        _output.WriteLine($"Payload (JSON): {Encoding.UTF8.GetString(payload)}");
        _output.WriteLine($"Full Packet (HEX): {Convert.ToHexString(bytes)}");

        // Assert
        Assert.True(BngrPacket.ValidateRawPacket(bytes, packet.Id));
    }

    private static global::BngrPacket.Packet?
        DeserializeThroughInterface<TPacket>(
            ReadOnlySpan<byte> bytes)
        where TPacket : IStaticDeserializable
    {
        return TPacket.FromBytes(bytes);
    }
}