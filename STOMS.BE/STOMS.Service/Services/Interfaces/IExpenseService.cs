using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Common;

namespace STOMS.Service.Services.Interfaces;

public interface IExpenseService : ICrudService<ExpenseBM>
{
    Task<IReadOnlyList<ExpenseBM>> ApproveExpensesAsync(
        long walletId,
        IReadOnlyList<long> expenseIds,
        long approvedByMemberId);

    Task<ExpenseBM> RejectExpenseAsync(
         long expenseId,
         string reason, long rejectMemberId);

    Task<bool> DeletePendingExpenseForTaskReportOwnerAsync(
        long expenseId,
        long memberId);

    Task<ExpenseBM?> UpdatePendingExpenseForTaskReportOwnerAsync(
        long expenseId,
        long memberId,
        decimal? amount,
        string? description,
        Stream? paymentImgStream,
        string? fileName,
        string? contentType,
        long? contentLength);

    Task<ExpenseBM> CreateForTaskReportAsync(
        long memberId,
        long taskReportId,
        decimal amount,
        string description,
        Stream? paymentImgStream,
        string? fileName,
        string? contentType,
        long? contentLength);
    Task<ExpenseBM> CreateExpenseByManagerAsync(
    long memberId,
    long walletId,
    decimal amount,
    string description,
    Stream? paymentImgStream,
    string? fileName,
    string? contentType,
    long? contentLength);
}

