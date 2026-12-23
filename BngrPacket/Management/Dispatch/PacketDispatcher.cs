using BngrPacket.Management.Listen;

namespace BngrPacket.Management.Dispatch;

/// <summary>
/// Provides a base implementation for managing packet listener groups
/// and dispatching packets to their associated listeners.
/// </summary>
/// <remarks>
/// Each listener group is associated with a unique <see cref="PacketId"/>
/// and maintains its own collection of listeners and dispatch options.
/// 
/// Supports sequential, concurrent, and parallel dispatch execution,
/// with both exception-propagating and result-based dispatch operations.
/// 
/// Access to the listener group dictionary is synchronized to support
/// concurrent access. Individual listeners are responsible for ensuring
/// their own thread safety.
/// </remarks>
public abstract class PacketDispatcher
{
    private readonly IDictionary<PacketId, PacketListenerGroup> _listeners = new Dictionary<PacketId, PacketListenerGroup>();
    private readonly Lock _lock = new Lock();

    /// <summary>
    /// Retrieves the listener group associated with the specified
    /// packet identifier, if one exists.
    /// </summary>
    /// <param name="id">
    /// The packet identifier associated with the listener group.
    /// </param>
    /// <returns>
    /// The associated <see cref="PacketListenerGroup"/> if found;
    /// otherwise, <see langword="null"/>.
    /// </returns>
    /// <remarks>
    /// This operation is thread-safe and does not create a listener
    /// group if the specified packet identifier is not registered.
    /// </remarks>
    public PacketListenerGroup? TryGetListenerGroup(PacketId id)
    {
        lock (_lock)
        {
            _listeners.TryGetValue(id, out PacketListenerGroup? lg);
            return lg;
        }
    }
    
    /// <summary>
    /// Retrieves the listener group associated with the specified
    /// packet identifier or creates and registers a new group
    /// if one does not exist.
    /// </summary>
    /// <param name="id">
    /// The packet identifier associated with the listener group.
    /// </param>
    /// <param name="options">
    /// The configuration options used when creating a new listener
    /// group. If <see langword="null"/>, default options are used.
    /// </param>
    /// <returns>
    /// The existing or newly registered
    /// <see cref="PacketListenerGroup"/>.
    /// </returns>
    /// <remarks>
    /// This operation is thread-safe and ensures that concurrent
    /// requests for the same packet identifier retrieve the same
    /// listener group instance.
    ///
    /// The supplied options are ignored if a listener group already
    /// exists for the specified packet identifier.
    /// </remarks>
    public PacketListenerGroup GetOrCreateListenerGroup(PacketId id, PacketListenerGroupOptions? options = null)
    {
        lock (_lock)
        {
            if (!_listeners.ContainsKey(id))
            {
                _listeners[id] = new PacketListenerGroup(options);
            }
            return _listeners[id];
        }
    }
    
    /// <summary>
    /// Dispatches the specified packet to its associated listeners
    /// and returns a result describing the outcome of the operation.
    /// </summary>
    /// <param name="packet">
    /// The packet to dispatch.
    /// </param>
    /// <param name="token">
    /// A cancellation token used to request cancellation of the
    /// dispatch operation.
    /// </param>
    /// <returns>
    /// A task containing a <see cref="PacketDispatchResult"/>
    /// representing one of the following outcomes:
    /// <list type="bullet">
    ///     <item>
    ///         <description>
    ///             <see cref="DispatchResult.Success"/> when dispatch
    ///             completes without an observed exception.
    ///         </description>
    ///     </item>
    ///     <item>
    ///         <description>
    ///             <see cref="DispatchResult.Cancelled"/> when an
    ///             <see cref="OperationCanceledException"/> is caught
    ///             and the supplied cancellation token has been cancelled.
    ///         </description>
    ///     </item>
    ///     <item>
    ///         <description>
    ///             <see cref="DispatchResult.Failed"/> when no associated
    ///             listener group exists or an exception is encountered
    ///             during dispatch execution.
    ///         </description>
    ///     </item>
    /// </list>
    /// </returns>
    /// <remarks>
    /// Listeners are executed according to the dispatch mode configured
    /// in the associated listener group's options.
    ///
    /// A snapshot of the registered listeners is retrieved before
    /// dispatching. Subsequent modifications to the listener collection
    /// do not affect the current dispatch operation.
    ///
    /// Exceptions encountered during dispatch execution are converted
    /// into dispatch results rather than propagated to the caller.
    /// Exceptions occurring before dispatch execution are not intercepted.
    ///
    /// Failed dispatch results include a descriptive error message.
    ///
    /// Cancellation is cooperative and does not guarantee immediate
    /// termination of executing listeners.
    ///
    /// An unsupported dispatch mode results in a successful no-op.
    /// </remarks>
    public async Task<PacketDispatchResult> SafeDispatchAsync(
        Packet packet,
        CancellationToken token = default)
    {
        try
        {
            PacketId id = packet.Id;
            PacketListenerGroup? listenerGroup = TryGetListenerGroup(id);

            if (listenerGroup == null)
                return new PacketDispatchResult(DispatchResult.Failed, "Listener group is null");

            IPacketListener[]  listeners = listenerGroup.GetListeners();
            PacketDispatchMode dispatchMode = listenerGroup.Options.DispatchMode;
            
            token.ThrowIfCancellationRequested();
            
            var run = dispatchMode switch
            {
                PacketDispatchMode.Sequential
                    => DispatchSequentialAsync(listeners, packet, token),
                PacketDispatchMode.Concurrent
                    => DispatchConcurrentAsync(listeners, packet, token),
                PacketDispatchMode.Parallel
                    => DispatchParallelAsync(listeners, packet, token),
                _ => throw new ArgumentOutOfRangeException(
                    nameof(dispatchMode),
                    dispatchMode,
                    "Unsupported packet dispatch mode.")
            };
            
            await run.ConfigureAwait(false);
        }
        catch (OperationCanceledException) 
            when (token.IsCancellationRequested)
        {
            return new PacketDispatchResult(DispatchResult.Cancelled);
        }
        catch (Exception e)
        {
            return new PacketDispatchResult(DispatchResult.Failed, e.Message);
        }
        
        return new PacketDispatchResult(DispatchResult.Success);
    }
    /// <summary>
    /// Dispatches the specified packet to its associated listeners
    /// using the configured dispatch mode.
    /// </summary>
    /// <param name="packet">
    /// The packet to dispatch.
    /// </param>
    /// <param name="token">
    /// A cancellation token used to request cancellation of the
    /// dispatch operation.
    /// </param>
    /// <returns>
    /// A task representing the asynchronous dispatch operation.
    /// </returns>
    /// <remarks>
    /// The execution strategy is determined by the dispatch mode
    /// configured in the associated listener group's options.
    ///
    /// A snapshot of the registered listeners is retrieved before
    /// dispatching, allowing the listener collection to be modified
    /// concurrently without affecting the current dispatch operation.
    ///
    /// Unlike <see cref="SafeDispatchAsync"/>, exceptions and observed
    /// cancellation requests are propagated to the caller rather than
    /// converted into dispatch results.
    ///
    /// Independent dispatch operations may execute simultaneously,
    /// regardless of the configured dispatch mode.
    /// </remarks>
    /// <exception cref="ArgumentNullException">
    /// Thrown when no listener group is registered for the
    /// specified packet identifier.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the configured dispatch mode is unsupported.
    /// </exception>
    /// <exception cref="OperationCanceledException">
    /// Thrown when cancellation is observed by the dispatch operation
    /// or an executing listener.
    /// </exception>
    public Task DispatchAsync(
        Packet packet,
        CancellationToken token = default)
    {
        PacketId id = packet.Id;
        PacketListenerGroup? listenerGroup = TryGetListenerGroup(id);
        
        if(listenerGroup == null)
            throw new ArgumentNullException(nameof(listenerGroup));

        IPacketListener[]  listeners = listenerGroup.GetListeners();
        PacketDispatchMode dispatchMode = listenerGroup.Options.DispatchMode;

        return dispatchMode switch
        {
            PacketDispatchMode.Sequential =>
                DispatchSequentialAsync(listeners, packet, token),
            PacketDispatchMode.Parallel =>
                DispatchParallelAsync(listeners, packet, token),
            PacketDispatchMode.Concurrent =>
                DispatchConcurrentAsync(listeners, packet, token),
            _ => throw new ArgumentOutOfRangeException(
                nameof(dispatchMode))
        };

    }
    /// <summary>
    /// Dispatches the specified packet to each listener sequentially.
    /// </summary>
    /// <param name="listeners">
    /// The snapshot of packet listeners to invoke.
    /// </param>
    /// <param name="packet">
    /// The packet supplied to each listener.
    /// </param>
    /// <param name="token">
    /// A cancellation token used to request cancellation.
    /// </param>
    /// <returns>
    /// A task representing the completion of the sequential
    /// dispatch operation.
    /// </returns>
    /// <remarks>
    /// Listeners are invoked in the order in which they appear
    /// in the supplied array. Each listener must complete before
    /// the next listener is invoked.
    ///
    /// Cancellation is checked before each listener invocation.
    /// An exception or observed cancellation request prevents
    /// subsequent listeners from being invoked.
    ///
    /// Sequential execution applies only to the current dispatch
    /// operation and does not serialize independent dispatch calls.
    /// </remarks>
    /// <exception cref="OperationCanceledException">
    /// Thrown when cancellation is observed.
    /// </exception>
    private static async Task DispatchSequentialAsync(
        IPacketListener[] listeners,
        Packet packet,
        CancellationToken token)
    {
        foreach (var listener in listeners)
        {
            token.ThrowIfCancellationRequested();

            await listener.OnListenAsync(packet, token)
                .ConfigureAwait(false);
        }
    }
    /// <summary>
    /// Dispatches the specified packet to all listeners concurrently.
    /// </summary>
    /// <param name="listeners">
    /// The snapshot of packet listeners to invoke.
    /// </param>
    /// <param name="packet">
    /// The packet supplied to each listener.
    /// </param>
    /// <param name="token">
    /// A cancellation token used to request cancellation.
    /// </param>
    /// <returns>
    /// A task representing the completion of all listener operations.
    /// </returns>
    /// <remarks>
    /// Listener operations are initiated without awaiting the
    /// completion of preceding asynchronous listener operations,
    /// allowing their execution to overlap.
    ///
    /// Listeners are not explicitly scheduled on separate threads.
    /// Consequently, concurrent execution does not guarantee
    /// parallel execution.
    ///
    /// Cancellation is checked before each listener invocation.
    /// Listener completion order is not guaranteed.
    ///
    /// All initiated listener operations are awaited through
    /// <see cref="Task.WhenAll(IEnumerable{Task})"/>.
    /// Exceptions and observed cancellation requests propagate
    /// through the returned task.
    /// </remarks>
    private static Task DispatchConcurrentAsync(
        IPacketListener[] listeners,
        Packet packet,
        CancellationToken token)
    {
        return Task.WhenAll(
            listeners.Select(async listener =>
            {
                token.ThrowIfCancellationRequested();

                await listener.OnListenAsync(packet, token)
                    .ConfigureAwait(false);
            }));
    }
    /// <summary>
    /// Dispatches the specified packet to all listeners using
    /// thread-pool scheduling to enable parallel execution.
    /// </summary>
    /// <param name="listeners">
    /// The snapshot of packet listeners to invoke.
    /// </param>
    /// <param name="packet">
    /// The packet supplied to each listener.
    /// </param>
    /// <param name="token">
    /// A cancellation token used to request cancellation of
    /// scheduled and executing listener operations.
    /// </param>
    /// <returns>
    /// A task representing the completion of all scheduled
    /// listener operations.
    /// </returns>
    /// <remarks>
    /// Each listener is independently scheduled on the thread pool
    /// using <see cref="Task.Run(Func{Task}, CancellationToken)"/>.
    ///
    /// Actual parallel execution depends on available thread-pool
    /// threads, system resources, and listener implementation.
    ///
    /// Cancellation may prevent scheduled listeners from starting.
    /// Listeners that have already started must observe the supplied
    /// cancellation token to terminate cooperatively.
    ///
    /// Listener execution and completion order are not guaranteed.
    ///
    /// All scheduled listener operations are awaited through
    /// <see cref="Task.WhenAll(IEnumerable{Task})"/>.
    /// Exceptions and observed cancellation requests propagate
    /// through the returned task.
    /// </remarks>
    private static Task DispatchParallelAsync(
        IPacketListener[] listeners,
        Packet packet,
        CancellationToken token)
    {
        return Task.WhenAll(
            listeners.Select(listener =>
                Task.Run(
                    () => listener.OnListenAsync(packet, token),
                    token)));
    }
}