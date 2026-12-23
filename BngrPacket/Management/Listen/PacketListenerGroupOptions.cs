using BngrPacket.Management.Dispatch;

namespace BngrPacket.Management.Listen;

/// <summary>
/// Represents the configuration options for a
/// <see cref="PacketListenerGroup"/>.
/// </summary>
/// <remarks>
/// Defines the execution behavior and listener registration policies
/// of a packet listener group. Options are immutable after initialization,
/// allowing them to be safely shared across multiple threads.
/// </remarks>
public sealed record PacketListenerGroupOptions
{
    /// <summary>
    /// Gets the execution mode used when dispatching packets
    /// to registered listeners.
    /// </summary>
    /// <remarks>
    /// Determines whether listeners are executed sequentially,
    /// concurrently, or in parallel.
    /// Defaults to <see cref="PacketDispatchMode.Sequential"/>.
    /// </remarks>
    public PacketDispatchMode DispatchMode { get; init; }
        = PacketDispatchMode.Sequential;

    /// <summary>
    /// Gets a value indicating whether duplicate packet listener
    /// registrations are permitted within the listener group.
    /// </summary>
    /// <remarks>
    /// When <see langword="true"/>, a listener may be registered
    /// multiple times and invoked once per registration during dispatch.
    ///
    /// When <see langword="false"/>, duplicate listener
    /// registrations are rejected.
    ///
    /// Defaults to <see langword="false"/>.
    /// </remarks>
    public bool AllowDuplicateListeners { get; init; }
        = false;
}