using System.Collections.Concurrent;

namespace BngrPacket.Management;
/// <summary>
/// Provides a base implementation for managing packet listener
/// registrations and organizing listeners by packet identifier.
/// </summary>
/// <remarks>
/// Uses nested concurrent dictionaries to support thread-safe listener
/// registration, unregistration, and lookup.
///
/// Listeners are associated with packet identifiers specified by their
/// packet filters and are uniquely identified by their listener IDs.
/// Individual dictionary operations are thread-safe; however,
/// registration and unregistration across multiple packet identifiers
/// are not atomic operations.
/// </remarks>
public abstract class PacketDispatcher
{
    
    /// <summary>
    /// Occurs when a packet listener throws an exception during
    /// packet processing.
    /// </summary>
    /// <remarks>
    /// Provides the listener that encountered the exception
    /// and the exception that was thrown.
    ///
    /// This event may be invoked concurrently when multiple listeners
    /// encounter exceptions. Subscribers must ensure thread safety
    /// and should not throw exceptions from their event handlers.
    /// </remarks>
    public event Action<PacketListener, Exception>? AsyncListenerException;
    
    /// <summary>
    /// Stores registered packet listeners grouped by packet identifier.
    /// Each listener is indexed by its unique listener identifier.
    /// </summary>
    private readonly ConcurrentDictionary<PacketId,
        ConcurrentDictionary<Guid, PacketListener>> _packetListeners = new();

    
    
    /// <summary>
    /// Synchronously dispatches a packet to all registered listeners
    /// associated with its packet identifier.
    /// </summary>
    /// <param name="packet">The packet to dispatch.</param>
    /// <remarks>
    /// Listeners are executed sequentially on the calling thread.
    /// This method returns once all synchronous listener operations
    /// have completed successfully.
    ///
    /// If no listeners are registered for the packet identifier,
    /// the method returns without performing any operations.
    ///
    /// If a listener throws an exception, the exception is propagated
    /// to the caller and subsequent listeners are not executed.
    /// </remarks>
    public void Dispatch(Packet packet)
    {
        if (!_packetListeners.TryGetValue(packet.Id, out var packetListeners))
            return;

        var listeners = packetListeners.Values;

        foreach (var listener in listeners)
        {
            listener.OnListen(packet);
        }
    }
    /// <summary>
    /// Deserializes a raw packet and dispatches the resulting packet
    /// instance to its associated synchronous handlers.
    /// </summary>
    /// <param name="rawPacket">
    /// A read-only span containing the complete serialized packet,
    /// including its header and payload.
    /// </param>
    /// <param name="packetDeserializer">
    /// The <see cref="PacketDeserializer"/> responsible for converting
    /// the raw packet into its corresponding concrete packet instance.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if the packet is successfully deserialized
    /// and the dispatch operation completes without throwing an exception;
    /// otherwise, <see langword="false"/> if deserialization returns
    /// <see langword="null"/>.
    /// </returns>
    /// <remarks>
    /// If deserialization fails and returns <see langword="null"/>,
    /// the packet is not dispatched.
    ///
    /// Upon successful deserialization, the resulting packet is passed
    /// to <see cref="Dispatch(Packet)"/> for further processing.
    ///
    /// This method does not modify the supplied raw packet buffer.
    /// Exceptions raised during deserialization or dispatch are
    /// propagated to the caller.
    ///
    /// A successful return value does not necessarily indicate that
    /// any handlers were registered or invoked for the packet.
    /// </remarks>
    public bool Dispatch(ReadOnlySpan<byte> rawPacket, PacketDeserializer packetDeserializer)
    {
        Packet? packet = packetDeserializer.DeserializePacket(rawPacket);
        
        if (packet == null)
            return false;
        
        Dispatch(packet);
        return true;
    }

    /// <summary>
    /// Asynchronously dispatches a packet to all registered listeners
    /// associated with its packet identifier.
    /// </summary>
    /// <param name="packet">The packet to dispatch.</param>
    /// <param name="token"> Cancellation token to stop the asynchronous operation</param>
    /// <returns>
    /// A task representing the asynchronous dispatch operation.
    /// The task completes when all asynchronous listener operations
    /// have completed.
    /// </returns>
    /// <remarks>
    /// Listener operations are executed concurrently using
    /// <see cref="Task.WhenAll(IEnumerable{Task})"/>.
    /// Concurrent execution does not guarantee parallel execution
    /// across multiple threads.
    /// 
    /// If no listeners are registered for the packet identifier,
    /// the method completes immediately.
    /// 
    /// If a listener throws an exception, the
    /// <see cref="AsyncListenerException"/> event is invoked with the
    /// corresponding listener, packet, and exception.
    /// 
    /// Exceptions are rethrown after event notification and do not
    /// prevent other listeners from completing their operations.
    /// The returned task faults if any listener encounters an
    /// unhandled exception other than cancellation.
    /// 
    /// Listener execution order is not guaranteed. Listener
    /// implementations and event subscribers must ensure thread
    /// safety when accessing shared mutable state.
    /// </remarks>
    public async Task DispatchAsync(Packet packet,  CancellationToken token = default)
    {
        if(token.IsCancellationRequested)
            return;
        
        if (!_packetListeners.TryGetValue(packet.Id, out var packetListeners))
            return;
        
        await Task.WhenAll(packetListeners.Values.Select(async listener =>
        {
            try
            {
                await listener.OnListenAsync(packet,  token);
            }
            catch (Exception ex)
            {
                if(ex is OperationCanceledException)
                    return;
                
                AsyncListenerException?.Invoke(listener, ex);
                throw;
            }
        }));
    }
/// <summary>
/// Deserializes a raw packet and asynchronously dispatches the
/// resulting packet instance to its associated asynchronous handlers.
/// </summary>
/// <param name="rawPacket">
/// A read-only memory buffer containing the complete serialized
/// packet, including its header and payload.
/// </param>
/// <param name="packetDeserializer">
/// The <see cref="PacketDeserializer"/> responsible for converting
/// the raw packet into its corresponding concrete packet instance.
/// </param>
/// <param name="token">
/// An optional <see cref="CancellationToken"/> used to observe
/// cancellation requests before and during the dispatch operation.
/// </param>
/// <returns>
/// A task representing the asynchronous dispatch operation.
/// The task result is <see langword="true"/> if deserialization
/// succeeds and the dispatch operation completes without throwing
/// an exception; otherwise, <see langword="false"/> if cancellation
/// is requested before deserialization or deserialization returns
/// <see langword="null"/>.
/// </returns>
/// <remarks>
/// If cancellation has already been requested when this method is
/// invoked, the method returns <see langword="false"/> without
/// attempting deserialization or dispatch.
///
/// If deserialization returns <see langword="null"/>, the packet
/// is not dispatched.
///
/// Upon successful deserialization, the resulting packet is passed
/// to <see cref="DispatchAsync(Packet, CancellationToken)"/> for
/// asynchronous processing.
///
/// The cancellation token is forwarded to the underlying dispatch
/// operation. Cancellation during dispatch is handled according to
/// the behavior of that operation.
///
/// Exceptions raised during deserialization or dispatch are
/// propagated to the caller through the returned task.
///
/// A successful return value does not necessarily indicate that
/// any handlers were registered or invoked for the packet.
/// </remarks>
/// <exception cref="OperationCanceledException">
/// May be thrown if the underlying dispatch operation observes
/// a cancellation request and throws a cancellation exception.
/// </exception>
    public async Task<bool> DispatchAsync(ReadOnlyMemory<byte> rawPacket, PacketDeserializer packetDeserializer,
        CancellationToken token = default)
    {
        if (token.IsCancellationRequested)
            return false;
        
        Packet? packet = packetDeserializer.DeserializePacket(rawPacket);
        
        if(packet == null)
            return false;
        
        await DispatchAsync(packet, token);
        
        return true;
    }
    
    
    /// <summary>
    /// Registers a packet listener for each packet identifier specified
    /// by its packet filter.
    /// </summary>
    /// <param name="listener">The packet listener to register.</param>
    /// <remarks>
    /// If a listener with the same listener identifier is already
    /// registered for a packet identifier, the existing registration
    /// is replaced.
    ///
    /// Listeners with an empty packet filter will be registered
    /// for all packet identifiers.
    /// </remarks>
    public void RegisterPacketListener(PacketListener listener)
    {
        var packetIds = listener.PacketFilter();

        //If filter empty, then apply to all current Registered PacketIds
        if (packetIds.Count == 0)
        {
            foreach (var entry in _packetListeners.Values)
            {
                entry[listener.ListenerId] = listener;
            }
            
            return;
        }

        foreach (var packetId in packetIds)
        {
           var listeners =  _packetListeners.GetOrAdd(packetId, new ConcurrentDictionary<Guid, PacketListener>());
           
           listeners[listener.ListenerId] = listener;
        }
    }
    
    /// <summary>
    /// Unregisters a packet listener from all packet identifiers
    /// for which it is currently registered.
    /// </summary>
    /// <param name="listener">The packet listener to unregister.</param>
    /// <returns>
    /// The number of packet identifier registrations successfully removed.
    /// Returns zero if no matching registrations were found.
    /// </returns>
    /// <remarks>
    /// Registrations are removed using the listener's unique identifier,
    /// independently of its current packet filter.
    ///
    /// Unregistration does not cancel packet processing operations
    /// that have already been initiated.
    /// </remarks>
    public int UnregisterPacketListener(PacketListener listener)
    {
        int amountUnregistered = 0;
        Guid listenerId = listener.ListenerId;

        foreach (var entry in _packetListeners)
        {
            if(entry.Value.TryRemove(listenerId, out _))
                amountUnregistered++;
        }
        return amountUnregistered;
    }

   
}