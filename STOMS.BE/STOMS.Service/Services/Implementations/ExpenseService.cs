using AutoMapper;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;
using STOMS.Repository.UnitOfWork;
using STOMS.Service.BussinessModel;
using STOMS.Service.Common;
using STOMS.Service.Services.Interfaces;
using STOMS.Service.Services.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Implementations;

public class ExpenseService : CrudService<Expense, ExpenseBM>, IExpenseService
{
    private readonly IMapper _mapper;
    private readonly IImageStorageService _imageStorageService;

    public ExpenseService(IUnitOfWork unitOfWork, IMapper mapper, IImageStorageService imageStorageService)
        : base(unitOfWork, mapper)
    {
        _mapper = mapper;
        _imageStorageService = imageStorageService;
    }

    protected override IEntityRepository<Expense> GetRepository()
        => UnitOfWork.ExpenseRepository;

    public async Task<IReadOnlyList<ExpenseBM>> ApproveExpensesAsync(
        long walletId,
        IReadOnlyList<long> expenseIds,
        long approvedByMemberId)
    {
        if (walletId <= 0)
            throw new ArgumentException("WalletId không hợp lệ.");

        if (approvedByMemberId <= 0)
            throw new ArgumentException("MemberId không hợp lệ.");

        if (expenseIds == null || expenseIds.Count == 0)
            throw new ArgumentException("Danh sách expenseId không được để trống.");

        var wallet = await UnitOfWork.WalletRepository.GetByIdAsync(walletId, trackChanges: false);
        if (wallet == null)
            throw new ArgumentException($"Wallet với Id {walletId} không tồn tại.");

        var now = VietnamTimeHelper.Now();
        var distinctIds = expenseIds.Distinct().ToList();
        var updated = new List<Expense>();

        foreach (var id in distinctIds)
        {
            var expense = await UnitOfWork.ExpenseRepository.GetByIdAsync(id, trackChanges: true);
            if (expense == null)
                throw new ArgumentException($"Expense với Id {id} không tồn tại.");

            // Chỉ duyệt expense đang ở trạng thái Pending
            if (expense.Status != (short)ExpenseStatus.Pending)
                continue;

            if (!expense.Amount.HasValue || expense.Amount.Value <= 0)
                throw new ArgumentException($"Expense {id} có Amount không hợp lệ.");

            var transaction = new Transaction
            {
                WalletId = walletId,
                Amount = expense.Amount.Value,
                Transactiontype = (short)TransactionType.Expense,
                Description = expense.Description ?? string.Empty,
                TransactionDate = now,
                CreatedBy = approvedByMemberId,
                CreatedAt = now
            };

            await UnitOfWork.TransactionRepository.AddAsync(transaction);

            expense.Status = (short)ExpenseStatus.Approved;
            expense.ApprovedByMemberId = approvedByMemberId;
            expense.ApprovedAt = now;
            expense.Transaction = transaction;

            UnitOfWork.ExpenseRepository.Update(expense);
            updated.Add(expense);
        }

        if (updated.Count == 0)
            return Array.Empty<ExpenseBM>();

        await UnitOfWork.SaveChangesAsync();

        return _mapper.Map<IReadOnlyList<ExpenseBM>>(updated);
    }

    public async Task<ExpenseBM> RejectExpenseAsync(
        long expenseId,
        string reason)
    {
        if (expenseId <= 0)
            throw new ArgumentException("ExpenseId không hợp lệ.");

        if (string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException("Lý do reject không được để trống.");

        var expense = await UnitOfWork.ExpenseRepository.GetByIdAsync(expenseId, trackChanges: true);
        if (expense == null)
            throw new ArgumentException($"Expense với Id {expenseId} không tồn tại.");

        if (expense.Status != (short)ExpenseStatus.Pending)
            throw new ArgumentException("Chỉ được reject expense đang ở trạng thái Pending.");

        expense.Status = (short)ExpenseStatus.Rejected;
        expense.RejectReason = reason.Trim();

        UnitOfWork.ExpenseRepository.Update(expense);
        await UnitOfWork.SaveChangesAsync();

        return _mapper.Map<ExpenseBM>(expense);
    }

    public async Task<bool> DeletePendingExpenseForTaskReportOwnerAsync(
        long expenseId,
        long memberId)
    {
        if (expenseId <= 0)
            throw new ArgumentException("ExpenseId không hợp lệ.");

        if (memberId <= 0)
            throw new ArgumentException("MemberId không hợp lệ.");

        var expense = await UnitOfWork.ExpenseRepository.GetByIdAsync(expenseId, trackChanges: true);
        if (expense == null)
            return false;

        if (expense.Status != (short)ExpenseStatus.Pending)
            throw new ArgumentException("Chỉ được xoá expense đang ở trạng thái Pending.");

        if (!expense.TaskReportId.HasValue || expense.TaskReportId.Value <= 0)
            throw new UnauthorizedAccessException("Expense không thuộc task report hợp lệ.");

        var taskReport = await UnitOfWork.TaskReportRepository.GetByIdAsync(expense.TaskReportId.Value, trackChanges: false);
        if (taskReport == null || !taskReport.MemberId.HasValue)
            throw new UnauthorizedAccessException("Task report không hợp lệ.");

        if (taskReport.MemberId.Value != memberId)
            throw new UnauthorizedAccessException("Bạn không có quyền xoá expense này.");

        UnitOfWork.ExpenseRepository.Delete(expense);
        await UnitOfWork.SaveChangesAsync();
        return true;
    }

    public async Task<ExpenseBM> CreateForTaskReportAsync(
        long memberId,
        long taskReportId,
        decimal amount,
        string description,
        Stream? paymentImgStream,
        string? fileName,
        string? contentType,
        long? contentLength)
    {
        if (memberId <= 0)
            throw new ArgumentException("MemberId không hợp lệ.");
        if (taskReportId <= 0)
            throw new ArgumentException("TaskReportId không hợp lệ.");
        if (amount <= 0)
            throw new ArgumentException("Số tiền expense phải lớn hơn 0.");
        if (string.IsNullOrWhiteSpace(description))
            throw new ArgumentException("Description không được để trống.");

        var taskReport = await UnitOfWork.TaskReportRepository.GetByIdAsync(taskReportId, trackChanges: false);
        if (taskReport == null)
            throw new ArgumentException($"Task report với Id {taskReportId} không tồn tại.");

        if (!taskReport.MemberId.HasValue || taskReport.MemberId.Value != memberId)
            throw new UnauthorizedAccessException("Bạn không có quyền tạo expense cho task này.");

        var now = VietnamTimeHelper.Now();
        string? paymentUrl = null;

        if (paymentImgStream != null && contentLength.HasValue && contentLength.Value > 0)
        {
            paymentUrl = await _imageStorageService.UploadExpensePaymentAsync(
                memberId,
                taskReport.RequestId,
                taskReport.SessionId,
                paymentImgStream,
                fileName ?? string.Empty,
                contentType ?? string.Empty,
                contentLength.Value);
        }

        var expense = new Expense
        {
            TaskReportId = taskReportId,
            TransactionId = null,
            Amount = amount,
            Description = description.Trim(),
            PaymentImg = paymentUrl,
            ApprovedByMemberId = null,
            ApprovedAt = null,
            RejectReason = null,
            Status = (short)ExpenseStatus.Pending,
            CreatedAt = now
        };

        await UnitOfWork.ExpenseRepository.AddAsync(expense);
        await UnitOfWork.SaveChangesAsync();

        return _mapper.Map<ExpenseBM>(expense);
    }
}

