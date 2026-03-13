namespace STOMS.Service.Common;

/// <summary>
/// Expenses.status (SMALLINT):
/// 1 - PENDING
/// 2 - APPROVED
/// 3 - REJECTED
/// </summary>
public enum ExpenseStatus : short
{
    Pending = 1,
    Approved = 2,
    Rejected = 3
}

