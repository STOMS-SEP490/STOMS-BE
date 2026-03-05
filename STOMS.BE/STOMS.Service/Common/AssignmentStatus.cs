namespace STOMS.Service.Common
{
    /// <summary>
    /// Assignments.status (SMALLINT):
    /// 1 - PENDING
    /// 2 - APPROVED
    /// 3 - REJECTED
    /// 4 - CANCELLED
    /// </summary>
    public enum AssignmentStatus : short
    {
        Pending = 1,
        Approved = 2,
        Rejected = 3,
        Cancelled = 4
    }
}

