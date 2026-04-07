namespace STOMS.Service.Common
{
    /// <summary>
    /// Transactions.type (SMALLINT):
    /// 1 - EXPENSE
    /// 2 - CONTRIBUTION
    /// </summary>
    public enum TransactionType : short
    {
        Expense = 1,
        Contribute = 2
    }
}

