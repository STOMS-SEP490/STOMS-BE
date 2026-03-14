using AutoMapper;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;
using STOMS.Repository.UnitOfWork;
using STOMS.Service.BussinessModel;
using STOMS.Service.Common;
using STOMS.Service.Services.Helpers;
using STOMS.Service.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

namespace STOMS.Service.Services.Implementations
{
    public class TaskReportService : CrudService<TaskReport, TaskReportBM>, ITaskReportService
    {
        private readonly IMapper _mapper;

        public TaskReportService(IUnitOfWork unitOfWork, IMapper mapper)
            : base(unitOfWork, mapper)
        {
            _mapper = mapper;
        }

        protected override IEntityRepository<TaskReport> GetRepository()
            => UnitOfWork.TaskReportRepository;

        public async Task<TaskReportBM> SubmitTaskReportAsync(
            long memberId,
            long? requestId,
            long? sessionId,
            string title,
            string description,
            DateTime? startAt,
            DateTime? endAt,
            IReadOnlyList<ExpenseSubmitItemBM>? expenses)
        {
            if (memberId <= 0)
                throw new ArgumentException("MemberId không hợp lệ.");

            if (string.IsNullOrWhiteSpace(title))
                throw new ArgumentException("Title không được để trống.");

            if (string.IsNullOrWhiteSpace(description))
                throw new ArgumentException("Description không được để trống.");

            var now = VietnamTimeHelper.Now();

            long resolvedRequestId;
            long? resolvedSessionId = null;

            if (sessionId.HasValue && sessionId.Value > 0)
            {
                var session = await UnitOfWork.SessionRepository.GetByIdAsync(sessionId.Value, trackChanges: false);
                if (session == null)
                    throw new ArgumentException($"Session với Id {sessionId} không tồn tại.");

                if (session.Status != (short)SessionStatus.Completed)
                    throw new ArgumentException("Chỉ được khai báo task khi Session ở trạng thái Completed.");

                // Check tham gia theo Attendance
                var attended = await UnitOfWork.DbContext.Attendances
                    .AnyAsync(a => a.MemberId == memberId && a.SessionId == session.SessionId);
                if (!attended)
                    throw new ArgumentException("Bạn không tham gia session này nên không thể khai báo task.");

                resolvedRequestId = session.RequestId;
                resolvedSessionId = session.SessionId;
            }
            else
            {
                if (!requestId.HasValue || requestId.Value <= 0)
                    throw new ArgumentException("RequestId không hợp lệ.");

                var req = await UnitOfWork.RequestRepository.GetByIdAsync(requestId.Value, trackChanges: false);
                if (req == null)
                    throw new ArgumentException($"Request với Id {requestId} không tồn tại.");

                // Member phải có attendance ở ít nhất 1 session COMPLETED của request
                var attendedAnyCompleted = await UnitOfWork.DbContext.Attendances
                    .AnyAsync(a =>
                        a.MemberId == memberId &&
                        a.Session != null &&
                        a.Session.RequestId == requestId.Value &&
                        a.Session.Status == (short)SessionStatus.Completed);
                if (!attendedAnyCompleted)
                    throw new ArgumentException("Bạn chưa tham gia session Completed nào của request này nên không thể khai báo task.");

                resolvedRequestId = requestId.Value;
            }

            // Validate expense items
            if (expenses != null)
            {
                foreach (var e in expenses)
                {
                    if (e == null)
                        throw new ArgumentException("Expense không hợp lệ.");

                    if (e.Amount <= 0)
                        throw new ArgumentException("Số tiền expense phải lớn hơn 0.");

                    if (string.IsNullOrWhiteSpace(e.Description))
                        throw new ArgumentException("Description của expense không được để trống.");
                }
            }

            var taskReport = new TaskReport
            {
                MemberId = memberId,
                RequestId = resolvedRequestId,
                SessionId = resolvedSessionId,
                Title = title.Trim(),
                Description = description.Trim(),
                StartAt = startAt,
                EndAt = endAt,
                CreatedAt = now
            };

            await UnitOfWork.TaskReportRepository.AddAsync(taskReport);
            await UnitOfWork.SaveChangesAsync();

            if (expenses != null && expenses.Count > 0)
            {
                foreach (var e in expenses)
                {
                    var expense = new Expense
                    {
                        TaskReportId = taskReport.TaskReportId,
                        TransactionId = null,
                        Amount = e.Amount,
                        Description = e.Description.Trim(),
                        PaymentImg = e.PaymentImgUrl,
                        ApprovedByMemberId = null,
                        ApprovedAt = null,
                        RejectReason = null,
                        Status = 1,
                        CreatedAt = now
                    };

                    await UnitOfWork.ExpenseRepository.AddAsync(expense);
                }

                await UnitOfWork.SaveChangesAsync();
            }

            var created = await UnitOfWork.TaskReportRepository.GetByIdWithDetailsAsync(taskReport.TaskReportId);
            return _mapper.Map<TaskReportBM>(created);
        }

        public async Task<bool> DeleteTaskReportForOwnerAsync(
            long taskReportId,
            long memberId)
        {
            if (taskReportId <= 0)
                throw new ArgumentException("TaskReportId không hợp lệ.");

            if (memberId <= 0)
                throw new ArgumentException("MemberId không hợp lệ.");

            // Lấy task report kèm expenses để kiểm tra
            var taskReport = await UnitOfWork.TaskReportRepository
                .GetByIdAsync(taskReportId, trackChanges: true, tr => tr.Expenses);

            if (taskReport == null)
                return false;

            if (!taskReport.MemberId.HasValue || taskReport.MemberId.Value != memberId)
                throw new UnauthorizedAccessException("Bạn không có quyền xoá task này.");

            // Chỉ cho phép xoá khi tất cả expense đều đang Pending
            if (taskReport.Expenses != null && taskReport.Expenses.Count > 0)
            {
                var hasNonPending = taskReport.Expenses
                    .Any(e => e.Status != (short)ExpenseStatus.Pending);

                if (hasNonPending)
                    throw new ArgumentException("Chỉ được xoá task khi tất cả expense đang ở trạng thái Pending.");
            }

            // Xoá expenses trước
            if (taskReport.Expenses != null && taskReport.Expenses.Count > 0)
            {
                foreach (var expense in taskReport.Expenses)
                {
                    UnitOfWork.ExpenseRepository.Delete(expense);
                }
            }

            // Xoá task report
            UnitOfWork.TaskReportRepository.Delete(taskReport);

            await UnitOfWork.SaveChangesAsync();

            return true;
        }
    }
}
