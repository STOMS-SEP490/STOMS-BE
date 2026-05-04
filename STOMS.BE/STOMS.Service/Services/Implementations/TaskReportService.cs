using AutoMapper;
using CloudinaryDotNet;
using Microsoft.EntityFrameworkCore;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;
using STOMS.Repository.UnitOfWork;
using STOMS.Service.BussinessModel;
using STOMS.Service.Common;
using STOMS.Service.Services.Common;
using STOMS.Service.Services.Helpers;
using STOMS.Service.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Implementations
{
    public class TaskReportService : CrudService<TaskReport, TaskReportBM>, ITaskReportService
    {
        private readonly IMapper _mapper;
        private readonly INotificationService _notificationService;

        public TaskReportService(IUnitOfWork unitOfWork, IMapper mapper, INotificationService notificationService)
            : base(unitOfWork, mapper)
        {
            _mapper = mapper;
            _notificationService = notificationService;
        }

        protected override IEntityRepository<TaskReport> GetRepository()
            => UnitOfWork.TaskReportRepository;

        public override async Task<TaskReportBM> GetByIdAsync(long id, bool includeDetails = true)
        {
            var bm = await base.GetByIdAsync(id, includeDetails);
            if (bm != null && includeDetails)
                AttachApproverSummaryFromExpenses(bm);
            return bm;
        }

        /// <summary>
        /// Bảng task_reports không có approved_by; lấy từ expense: người duyệt của bản ghi có approved_at mới nhất.
        /// </summary>
        private static void AttachApproverSummaryFromExpenses(TaskReportBM bm)
        {
            if (bm.Expenses == null || bm.Expenses.Count == 0)
                return;

            var ordered = bm.Expenses
                .Where(e => e.ApprovedByMember != null && e.ApprovedByMember.MemberId > 0)
                .OrderByDescending(e => e.ApprovedAt ?? DateTime.MinValue)
                .ToList();

            if (ordered.Count == 0)
                return;

            bm.ApprovedByMember = ordered[0].ApprovedByMember;
        }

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
                throw new ArgumentException("Mã thành viên không hợp lệ.");

            if (string.IsNullOrWhiteSpace(title))
                throw new ArgumentException("Tiêu đề công việc không được để trống.");

            if (title.Length > 255)
                throw new ArgumentException("Tiêu đề công việc không được vượt quá 255 ký tự.");

            if (string.IsNullOrWhiteSpace(description))
                throw new ArgumentException("Mô tả công việc không được để trống.");

            if (description.Length > 255)
                throw new ArgumentException("Mô tả công việc không được vượt quá 255 ký tự.");

            if (!startAt.HasValue)
                throw new ArgumentException("Thời gian bắt đầu không được để trống.");

            if (!endAt.HasValue)
                throw new ArgumentException("Thời gian kết thúc không được để trống.");

            if (endAt < startAt)
                throw new ArgumentException("Thời gian kết thúc không được nhỏ hơn thời gian bắt đầu.");

            if ((!sessionId.HasValue) && (!requestId.HasValue))
            {
                throw new ArgumentException("Phải cung cấp mã buổi hoặc mã yêu cầu.");
            }

            var now = VietnamTimeHelper.Now();

            long resolvedRequestId;
            long? resolvedSessionId = null;
            await using var transaction = await UnitOfWork.BeginTransactionAsync();
            try
            {
                if (sessionId.HasValue)
                {
                    if (sessionId.Value <= 0)
                        throw new ArgumentException("Mã buổi không hợp lệ.");
                    // Chỉ dùng GetByIdAsync(sessionId) — overload 1 tham số của SessionRepository có Include(Request).
                    // Gọi GetByIdAsync(id, trackChanges: false) sẽ rơi vào GenericRepository (không Include) → Request null → bỏ qua check 48h.
                    var session = await UnitOfWork.SessionRepository.GetByIdAsync(sessionId.Value);
                    if (session == null)
                        throw new NotFoundException($"Buổi này không tồn tại.");

                    if (session.Status != (short)SessionStatus.Completed)
                        throw new ArgumentException("Chỉ được khai báo công việc khi buổi ở trạng thái Hoàn thành.");

                    // Check tham gia theo Attendance
                    var attended = await UnitOfWork.AttendanceRepository.HasCompletedAttendanceAsync(sessionId.Value, memberId);
                    if (!attended)
                        throw new ArgumentException("Bạn không tham gia buổi này nên không thể khai báo công việc.");

                    // Cùng logic nhánh không session: load Request trực tiếp (không phụ thuộc navigation đã load hay chưa).
                    var reqForWindow = await UnitOfWork.RequestRepository.GetByIdAsync(session.RequestId, trackChanges: false);
                    if (reqForWindow == null)
                        throw new NotFoundException($"Yêu cầu này không tồn tại.");
                    if (reqForWindow.Status == (short)RequestStatus.Completed && now - reqForWindow.UpdatedAt > TimeSpan.FromHours(48))
                        throw new ArgumentException("Không thể khai báo công việc sau 48 giờ kể từ khi yêu cầu Hoàn thành.");

                    resolvedRequestId = session.RequestId;
                    resolvedSessionId = session.SessionId;
                }
                else
                {
                    if (!requestId.HasValue || requestId.Value <= 0)
                        throw new ArgumentException("Mã yêu cầu không hợp lệ.");

                    var req = await UnitOfWork.RequestRepository.GetByIdAsync(requestId.Value, trackChanges: false);
                    if (req == null)
                        throw new NotFoundException($"Yêu cầu này không tồn tại.");

                    // Member phải có attendance ở ít nhất 1 session COMPLETED của request
                    var attendedAnyCompleted = await UnitOfWork.AttendanceRepository.HasAttendanceInCompletedSessionAsync(memberId, requestId.Value);
                    if (!attendedAnyCompleted)
                        throw new ArgumentException("Bạn chưa tham gia buổi (Hoàn thành) nào của yêu cầu này nên không thể khai báo công việc.");
                    // ===== CHECK REQUEST COMPLETED + 48h (cùng điều kiện nhánh có session) =====
                    if (req.Status == (short)RequestStatus.Completed && now - req.UpdatedAt > TimeSpan.FromHours(48))
                        throw new ArgumentException("Không thể khai báo công việc sau 48 giờ kể từ khi yêu cầu Hoàn thành.");
                    resolvedRequestId = requestId.Value;
                }

                // Validate expense items
                if (expenses != null)
                {
                    foreach (var e in expenses)
                    {
                        if (e == null)
                            throw new ArgumentException("Khoản chi không hợp lệ.");

                        if (e.Amount <= 0)
                            throw new ArgumentException("Số tiền khoản chi phải lớn hơn 0.");

                        if (string.IsNullOrWhiteSpace(e.Description))
                            throw new ArgumentException("Mô tả của khoản chi không được để trống.");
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
                            Status = (short)ExpenseStatus.Pending,
                            CreatedAt = now
                        };

                        await UnitOfWork.ExpenseRepository.AddAsync(expense);
                    }

                    await UnitOfWork.SaveChangesAsync();
                }
                // ===== GET ACTOR =====
                var member = await UnitOfWork.MemberRepository.GetByIdAsync(memberId);
                var actorName = member?.FullName ?? "Unknown";

                // ===== AUDIT LOG =====
                await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                    member?.UserId ?? throw new NotFoundException("UserId không tồn tại."),
                    (short)AuditEntityType.TaskReport,
                    "CREATE_TASK_REPORT",
                    $"{actorName} đã tạo task report \"{taskReport.Title}\" (ID: {taskReport.TaskReportId})" +
                    $" với {expenses?.Count ?? 0} expense",
                    taskReport.TaskReportId
                );

                await UnitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();

                var created = await UnitOfWork.TaskReportRepository.GetByIdWithDetailsAsync(taskReport.TaskReportId);

                try
                {
                    var expenseCount = expenses?.Count ?? 0;

                    if (expenseCount > 0)
                    {
                        var managers = await UnitOfWork.MemberRepository
                            .GetMembersByRoleAsync((short)StaffRole.Manager);

                        var managerIds = managers
                            .Select(m => m.MemberId)
                            .ToList();

                        if (managerIds.Any())
                        {
                            var requestCode = created.Request?.RequestCode;
                            var sessionNo = created.Session?.SessionNo;

                            var contextParts = new List<string>();

                            if (!string.IsNullOrWhiteSpace(requestCode))
                                contextParts.Add($"Yêu Cầu: {requestCode}");

                            if (sessionNo.HasValue)
                                contextParts.Add($"Buổi #{sessionNo.Value}");

                            var contextText = contextParts.Any()
                                ? string.Join(" | ", contextParts)
                                : null;

                            var totalAmount = expenses.Sum(e => e.Amount);

                            await _notificationService.SendPushToMembersAsync(
                                memberIds: managerIds,
                                type: "TRANSACTION",
                                title: "Khoản chi cần duyệt",
                                message:
                                    $"{actorName} đã tạo {expenseCount} khoản chi ({totalAmount:N0} VNĐ) " +
                                    $"trong báo cáo công việc với tiêu đề \"{taskReport.Title}\"" +
                                    (contextText != null ? $" ({contextText})" : "") +
                                    ". Vui lòng vào xem chi tiết và xử lý."
                            );
                        }
                    }
                }
                catch (Exception ex)
                {
                }
                return _mapper.Map<TaskReportBM>(created);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<bool> DeleteTaskReportForOwnerAsync(
            long taskReportId,
            long memberId)
        {
            if (taskReportId <= 0)
                throw new ArgumentException("Mã công việc không hợp lệ.");

            if (memberId <= 0)
                throw new ArgumentException("Mã thành viên không hợp lệ.");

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
                    throw new ArgumentException("Chỉ được xoá task khi tất cả expense đang ở trạng thái Chờ duyệt.");
            }

            // Xoá expenses trước
            if (taskReport.Expenses != null && taskReport.Expenses.Count > 0)
            {
                foreach (var expense in taskReport.Expenses)
                {
                    UnitOfWork.ExpenseRepository.Delete(expense);
                }
            }

            // ===== GET ACTOR =====
            var member = await UnitOfWork.MemberRepository.GetByIdAsync(memberId);
            var actorName = member?.FullName ?? "Unknown";

            // ===== AUDIT LOG =====
            await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                member?.UserId ?? throw new NotFoundException("UserId không tồn tại."),
                (short)AuditEntityType.TaskReport,
                "DELETE_TASK_REPORT",
                $"{actorName} đã xóa task report (ID: {taskReport.TaskReportId}) cùng {taskReport.Expenses?.Count ?? 0} expense",
                taskReport.TaskReportId
            );

            // Xoá task report
            UnitOfWork.TaskReportRepository.Delete(taskReport);

            await UnitOfWork.SaveChangesAsync();

            return true;
        }

        public async Task<TaskReportBM?> UpdateAsync(long taskReportId, TaskReportBM model, long memberId)
        {
            if (taskReportId <= 0)
                throw new ArgumentException("TaskReportId không hợp lệ.");

            var repo = UnitOfWork.TaskReportRepository;

            var entity = await repo.GetByIdWithDetailsAsync(taskReportId);

            if (entity == null)
                return null;

            // ===== CHECK CHÍNH CHỦ =====
            if (entity.MemberId != memberId)
                throw new UnauthorizedAccessException("Bạn không có quyền sửa công việc này.");

            // ===== CHECK REQUEST COMPLETED =====
            if (entity.Request != null && entity.Request.Status == (short)RequestStatus.Completed  && VietnamTimeHelper.Now() - entity.Request.UpdatedAt > TimeSpan.FromHours(48))
                throw new ArgumentException("Không thể chỉnh sửa sau 48 giờ kể từ khi yêu cầu hoàn thành.");

            // ===== CHECK EXPENSE =====
            if (entity.Expenses != null && entity.Expenses.Any())
            {
                var hasInvalidExpense = entity.Expenses
                    .Any(e => e.Status == (short)(ExpenseStatus.Approved)
                                   && e.Status != (short)ExpenseStatus.Rejected);

                if (hasInvalidExpense)
                    throw new ArgumentException("Chỉ được sửa khi tất cả khoản chi đang ở trạng thái Chờ Duyệt hoặc Từ chối.");
            }

            // ===== VALIDATE INPUT (tránh null/EF lỗi mặc định) =====
            if (string.IsNullOrWhiteSpace(model.Title))
                throw new ArgumentException("Tiêu đề không được để trống.");
            if (string.IsNullOrWhiteSpace(model.Description))
                throw new ArgumentException("Mô tả không được để trống.");

            if (!model.StartAt.HasValue || !model.EndAt.HasValue)
                throw new ArgumentException("Thời gian bắt đầu và thời gian kết thúc không được để trống.");

            var title = model.Title.Trim();
            var description = model.Description.Trim();

            // ===== LƯU GIÁ TRỊ CŨ =====
            var oldTitle = entity.Title;
            var oldDescription = entity.Description;
            var oldStartAt = entity.StartAt;
            var oldEndAt = entity.EndAt;

            // ===== CHECK CÓ THAY ĐỔI =====
            bool isChanged =
                oldTitle != title ||
                oldDescription != description ||
                oldStartAt != model.StartAt ||
                oldEndAt != model.EndAt;

            if (!isChanged)
                return _mapper.Map<TaskReportBM>(entity);

            if (model.EndAt < model.StartAt)
                throw new ArgumentException("Thời gian kết thúc không được nhỏ hơn thời gian bắt đầu.");

            // ===== UPDATE =====
            entity.Title = title;
            entity.Description = description;
            entity.StartAt = model.StartAt;
            entity.EndAt = model.EndAt;
            UnitOfWork.TaskReportRepository.Update(entity);


            // ===== BUILD CHANGE LOG =====
            var changes = new List<string>();

            if (oldTitle != title)
                changes.Add($"Title: '{oldTitle}' thành '{title}'");

            if (oldDescription != description)
                changes.Add($"Description: '{oldDescription}' thành '{description}'");

            if (oldStartAt != model.StartAt)
                changes.Add($"StartAt: '{oldStartAt}' thành '{model.StartAt}'");

            if (oldEndAt != model.EndAt)
                changes.Add($"EndAt: '{oldEndAt}' thành '{model.EndAt}'");

            var changeLog = string.Join("; ", changes);

            // ===== GET ACTOR =====
            var member = await UnitOfWork.MemberRepository.GetByIdAsync(memberId);
            var actorName = member?.FullName ?? "Unknown";

            // ===== AUDIT LOG =====
            await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                member?.UserId ?? throw new NotFoundException("UserId không tồn tại."),
                (short)AuditEntityType.TaskReport,
                "UPDATE_TASK_REPORT",
                $"{actorName} đã cập nhật task report (ID: {entity.TaskReportId}). Thay đổi: {changeLog}",
                entity.TaskReportId
            );

            await UnitOfWork.SaveChangesAsync();

            return _mapper.Map<TaskReportBM>(entity);
        }



        public async Task<PagedResult<TaskReportBM>> GetPagedFilteredAsync(
        TaskReportBM filter,
        int pageNumber,
        int pageSize)
        {
            if (pageNumber <= 0) pageNumber = 1;
            if (pageSize <= 0) pageSize = 10;

            // Map sang entity để filter
            var repoFilter = new TaskReport
            {
                TaskReportId = filter.TaskReportId,
                MemberId = filter.MemberId,
                RequestId = filter.RequestId,
                SessionId = filter.SessionId,
                Title = filter.Title ?? string.Empty,
                Description = filter.Description ?? string.Empty,
                StartAt = filter.StartAt,
                EndAt = filter.EndAt,
                CreatedAt = filter.CreatedAt
            };

            var (entities, total) = await UnitOfWork.TaskReportRepository.GetPagedWithDetailsAsync(
                repoFilter,
                filter.Start,
                filter.End,
                pageNumber,
                pageSize);

            var items = _mapper.Map<IReadOnlyList<TaskReportBM>>(entities);

            var totalPages = (int)Math.Ceiling((double)total / pageSize);

            return new PagedResult<TaskReportBM>
            {
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalItems = total,
                TotalPages = totalPages,
                Items = items
            };
        }
    }
}
