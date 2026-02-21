namespace STOMS.Service.Common;

/// <summary>
/// Constants for Request entity status values.
/// Flow: Pending → Rejected | Approved → Assigning → Public → Completed
/// </summary>
public static class RequestStatus
{
    /// <summary>
    /// Initial state, awaiting approval.
    /// </summary>
    public const string Pending = "Pending";

    /// <summary>
    /// Request has been rejected.
    /// </summary>
    public const string Rejected = "Rejected";

    /// <summary>
    /// Request has been approved.
    /// </summary>
    public const string Approved = "Approved";

    /// <summary>
    /// Request is in assigning phase.
    /// </summary>
    public const string Assigning = "Assigning";

    /// <summary>
    /// Request is public.
    /// </summary>
    public const string Public = "Public";

    /// <summary>
    /// Request has been completed.
    /// </summary>
    public const string Completed = "Completed";

    /// <summary>
    /// Request has been cancelled.
    /// </summary>
    public const string Canceled = "Canceled";
}
