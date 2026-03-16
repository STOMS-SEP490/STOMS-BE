namespace STOMS.Service.Common
{
    /// <summary>
    /// Requests.status (SMALLINT):
    /// 1 - PENDING
    /// 2 - REJECTED
    /// 3 - APPROVED
    /// 4 - ASSIGNING
    /// 5 - PUBLISHED
    /// 6 - COMPLETED
    /// 7 - CANCELLED
    /// </summary>
    public enum RequestStatus : short
    {
        Pending = 1,
        Rejected = 2,
        Approved = 3,
        Assigning = 4,
        Published = 5,
        Completed = 6,
        Cancelled = 7
    }
}
