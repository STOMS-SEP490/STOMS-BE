namespace STOMS.Service.Common
{
    /// <summary>
    /// Transactions.approval_status (SMALLINT):
    /// 1 - PENDING
    /// 2 - APPROVED
    /// 3 - REJECTED
    /// </summary>
    public enum TransactionApprovalStatus : short
    {
        Pending = 1,
        Approved = 2,
        Rejected = 3
    }

    /// <summary>
    /// Transactions.type (SMALLINT):
    /// 1 - CONTRIBUTE
    /// 2 - EXPENSE
    /// </summary>
    public enum TransactionType : short
    {
        Contribute = 1,
        Expense = 2
    }
}

