namespace BngrPacket.Management.Dispatch;

/// <summary>
/// Specifies the execution strategy used when dispatching a packet
/// to the registered listeners within a listener group.
/// </summary>
/// <remarks>
/// The dispatch mode determines how listeners are scheduled,
/// executed, and awaited within an individual dispatch operation.
///
/// The selected mode does not control synchronization between
/// independent dispatch operations.
/// </remarks>
public enum PacketDispatchMode
{
    /// <summary>
    /// Executes listeners sequentially in registration order,
    /// awaiting each listener before invoking the next.
    /// </summary>
    /// <remarks>
    /// Guarantees listener execution and completion order within
    /// an individual dispatch operation.
    ///
    /// An exception or observed cancellation request prevents
    /// subsequent listeners from being invoked.
    /// </remarks>
    Sequential,

    /// <summary>
    /// Executes listeners concurrently, allowing asynchronous
    /// listener operations to overlap without explicitly scheduling
    /// them on separate threads.
    /// </summary>
    /// <remarks>
    /// All listener operations are awaited collectively using
    /// <see cref="Task.WhenAll(IEnumerable{Task})"/>.
    ///
    /// Listener completion order is not guaranteed.
    /// Concurrent execution does not guarantee parallel execution.
    ///
    /// Suitable for asynchronous I/O-bound operations, such as
    /// network communication and database access.
    /// </remarks>
    Concurrent,

    /// <summary>
    /// Schedules listeners independently on the thread pool,
    /// allowing them to execute in parallel.
    /// </summary>
    /// <remarks>
    /// All scheduled listener operations are awaited collectively
    /// using <see cref="Task.WhenAll(IEnumerable{Task})"/>.
    ///
    /// Listener execution and completion order are not guaranteed.
    /// Actual parallel execution depends on thread-pool availability,
    /// system resources, and listener implementation.
    ///
    /// Suitable for independent CPU-bound operations.
    /// Listeners must ensure thread-safe access to shared resources.
    /// </remarks>
    Parallel
}