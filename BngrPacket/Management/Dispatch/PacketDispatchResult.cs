namespace BngrPacket.Management.Dispatch;

/// <summary>
/// Represents the outcome of a packet dispatch operation.
/// </summary>
/// <param name="result">
/// The status of the dispatch operation.
/// </param>
/// <param name="message">
/// An optional message providing additional information about
/// the dispatch outcome. Defaults to <see langword="null"/>.
/// </param>
/// <remarks>
/// Provides an immutable representation of a dispatch outcome,
/// including its completion status and optional diagnostic information.
/// </remarks>
public sealed record PacketDispatchResult(
    DispatchResult Result,
    string? Message = null)
{
}

/// <summary>
/// Specifies the possible outcomes of a packet dispatch operation.
/// </summary>
public enum DispatchResult
{
    /// <summary>
    /// Indicates that the dispatch operation completed successfully
    /// without encountering an observed exception.
    /// </summary>
    Success,

    /// <summary>
    /// Indicates that the dispatch operation failed.
    /// </summary>
    /// <remarks>
    /// Failure may occur when no associated listener group exists,
    /// an exception is encountered during listener execution,
    /// or another dispatch-related error occurs.
    ///
    /// Additional diagnostic information may be available through
    /// <see cref="PacketDispatchResult.Message"/>.
    /// </remarks>
    Failed,

    /// <summary>
    /// Indicates that cancellation was observed during the
    /// dispatch operation.
    /// </summary>
    /// <remarks>
    /// Cancellation is cooperative and does not guarantee that
    /// no listeners were executed before cancellation was observed.
    ///
    /// Operations performed by listeners prior to cancellation
    /// are not automatically reverted.
    /// </remarks>
    Cancelled
}