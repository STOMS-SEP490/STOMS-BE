namespace STOMS.Service.Common
{
    /// <summary>
    /// Sessions.status (SMALLINT):
    /// 1 - PENDING
    /// 2 - APPROVED
    /// 3 - REJECTED
    /// 4 - ASSIGNING
    /// 5 - ASSIGNMENT_REJECTED
    /// 6 - ASSIGNED
    /// 7 - CANCELLED
    /// 8 - ONGOING
    /// 9 - COMPLETED
    /// </summary>
    public enum SessionStatus : short
    {
        Pending = 1,
        Approved = 2,
        Rejected = 3,
        Assigning = 4,
        AssignmentRejected = 5,
        Assigned = 6,
        Cancelled = 7,
        Ongoing = 8,
        Completed = 9
    }
}

