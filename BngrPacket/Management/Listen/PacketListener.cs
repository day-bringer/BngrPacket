namespace BngrPacket.Management.Listen;

/// <summary>
/// Provides a base implementation of <see cref="IPacketListener"/>
/// for receiving and processing packets synchronously or asynchronously.
/// </summary>
/// <remarks>
/// Each listener instance is automatically assigned a unique identifier
/// upon creation. Derived classes must implement the synchronous and
/// asynchronous packet processing methods and may optionally override
/// the packet filter to specify which packet types they support.
/// </remarks>
public abstract class PacketListener : IPacketListener
{
    /// <summary>
    /// Gets the unique identifier assigned to this packet listener instance.
    /// </summary>
    /// <remarks>
    /// The identifier is generated upon instantiation and remains
    /// unchanged throughout the lifetime of the listener.
    /// </remarks>
    public Guid ListenerId { get; } = Guid.NewGuid();

    /// <summary>
    /// Synchronously processes a received packet.
    /// </summary>
    /// <param name="packet">The received packet to process.</param>
    public abstract void OnListen(Packet packet);

    /// <summary>
    /// Asynchronously processes a received packet.
    /// </summary>
    /// <param name="packet">The received packet to process.</param>
    /// <param name="token">A cancellation token.</param>
    /// <returns>
    /// A task representing the asynchronous packet processing operation.
    /// </returns>
    public abstract Task OnListenAsync(Packet packet, CancellationToken token =  default);

    /// <summary>
    /// Retrieves the packet identifiers used to filter incoming packets
    /// for this listener.
    /// </summary>
    /// <returns>
    /// A read-only list of packet identifiers. The default implementation
    /// returns an empty list.
    /// </returns>
    /// <remarks>
    /// Derived classes may override this method to specify which packet
    /// types the listener is interested in receiving.
    /// </remarks>
    public virtual IReadOnlyList<PacketId> PacketFilter()
    {
        return new List<PacketId>();
    }
}