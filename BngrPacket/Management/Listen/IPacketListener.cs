namespace BngrPacket.Management.Listen;

/// <summary>
/// Defines a contract for listening to and processing incoming packets
/// through synchronous and asynchronous operations.
/// </summary>
/// <remarks>
/// Implementations can specify which packet types they are interested
/// in receiving by providing a collection of packet identifiers through
/// the <see cref="PacketFilter"/> method.
/// </remarks>
public interface IPacketListener
{
    /// <summary>
    /// Synchronously processes a received packet.
    /// </summary>
    /// <param name="packet">The received packet to process.</param>
    public void OnListen(Packet packet);
    
    /// <summary>
    /// Asynchronously processes a received packet.
    /// </summary>
    /// <param name="packet">The received packet to process.</param>
    /// <param name="token"> A Cancellation token for async operation canceling.</param>
    /// <returns>
    /// A task representing the asynchronous packet processing operation.
    /// </returns>
    public Task OnListenAsync(Packet packet, CancellationToken token = default);

    /// <summary>
    /// Retrieves the packet identifiers that this listener is
    /// interested in receiving and processing.
    /// </summary>
    /// <returns>
    /// A read-only list of packet identifiers representing the
    /// packet types supported by this listener.
    /// </returns>
    public IReadOnlyList<PacketId> PacketFilter();
}