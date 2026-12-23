namespace BngrPacket.Management.Listen;

/// <summary>
/// Represents a thread-safe collection of packet listeners associated
/// with a shared set of listener group options.
/// </summary>
/// <remarks>
/// Provides synchronized operations for registering, removing,
/// retrieving, and clearing packet listeners.
/// 
/// Thread safety applies to the management of the listener collection
/// and does not guarantee the thread safety of individual listeners.
/// </remarks>
public sealed class PacketListenerGroup
{
    private readonly Lock _lock = new();

    private readonly List<IPacketListener> _listeners = new();

    /// <summary>
    /// Gets the configuration options associated with this listener group.
    /// </summary>
    public PacketListenerGroupOptions Options { get; }

    /// <summary>
    /// Initializes a new instance of the
    /// <see cref="PacketListenerGroup"/> class.
    /// </summary>
    /// <param name="options">
    /// The configuration options for the listener group.
    /// If <see langword="null"/>, default options are used.
    /// </param>
    public PacketListenerGroup(
        PacketListenerGroupOptions? options = null)
    {
        Options = options ?? new PacketListenerGroupOptions();
    }

    /// <summary>
    /// Gets the current number of registered packet listeners.
    /// </summary>
    /// <remarks>
    /// The returned count represents the state of the collection
    /// at the time of access and may change immediately afterward
    /// in a concurrent environment.
    /// </remarks>
    public int Count
    {
        get
        {
            lock (_lock)
                return _listeners.Count;
        }
    }

    /// <summary>
    /// Registers a packet listener with this listener group.
    /// </summary>
    /// <param name="listener">
    /// The packet listener to register.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if the listener was successfully
    /// registered; otherwise, <see langword="false"/> if duplicate
    /// listeners are prohibited and an equal listener is already
    /// registered.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="listener"/> is
    /// <see langword="null"/>.
    /// </exception>
    public bool AddListener(IPacketListener listener)
    {
        ArgumentNullException.ThrowIfNull(listener);

        lock (_lock)
        {
            if (!Options.AllowDuplicateListeners &&
                _listeners.Contains(listener))
            {
                return false;
            }

            _listeners.Add(listener);

            return true;
        }
    }

    /// <summary>
    /// Removes the first registration of the specified packet
    /// listener instance from this listener group.
    /// </summary>
    /// <param name="listener">
    /// The specific packet listener instance to remove.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if the listener was successfully
    /// removed; otherwise, <see langword="false"/> if the
    /// specified instance was not found.
    /// </returns>
    /// <remarks>
    /// Listeners are compared using reference equality rather than
    /// value equality. If the same instance is registered multiple
    /// times, only its first registration is removed.
    ///
    /// Removal does not affect previously retrieved listener
    /// snapshots or cancel ongoing listener operations.
    /// </remarks>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="listener"/> is
    /// <see langword="null"/>.
    /// </exception>
    public bool RemoveListener(IPacketListener listener)
    {
        ArgumentNullException.ThrowIfNull(listener);

        lock (_lock)
        {
            int index = _listeners.FindIndex(
                existing => ReferenceEquals(existing, listener));

            if (index == -1)
                return false;

            _listeners.RemoveAt(index);

            return true;
        }
    }

    /// <summary>
    /// Retrieves a snapshot of all currently registered packet
    /// listeners.
    /// </summary>
    /// <returns>
    /// An array containing the registered packet listeners in
    /// registration order, or an empty array if no listeners
    /// are registered.
    /// </returns>
    /// <remarks>
    /// The returned array is a shallow copy of the internal
    /// collection. Modifying the array does not modify the
    /// listener group.
    ///
    /// Subsequent registrations or removals are not reflected
    /// in previously retrieved snapshots. The listener instances
    /// themselves are not cloned.
    /// </remarks>
    public IPacketListener[] GetListeners()
    {
        lock (_lock)
        {
            return _listeners.ToArray();
        }
    }

    /// <summary>
    /// Removes all registered packet listeners from this
    /// listener group.
    /// </summary>
    /// <remarks>
    /// This operation does not dispose of listener instances,
    /// cancel ongoing listener operations, modify group options,
    /// or invalidate previously retrieved listener snapshots.
    /// </remarks>
    public void Clear()
    {
        lock (_lock)
        {
            _listeners.Clear();
        }
    }

    
}
