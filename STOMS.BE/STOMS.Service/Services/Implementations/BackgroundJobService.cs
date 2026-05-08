using AutoMapper;
using DocumentFormat.OpenXml.Wordprocessing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;
using STOMS.Repository.UnitOfWork;
using STOMS.Service.Common;
using STOMS.Service.Services.Helpers;
using STOMS.Service.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Implementations;

public class BackgroundJobService : IBackgroundJobService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly INotificationService _notificationService;
    private readonly ILogger<BackgroundJobService> _logger;

    public BackgroundJobService(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        INotificationService notificationService,
        ILogger<BackgroundJobService> logger)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _notificationService = notificationService;
        _logger = logger;
    }

    // ─── Helper: fire-and-forget push, không để lỗi push crash job ───────────
    private async Task TrySendPushAsync(
        IReadOnlyList<long> memberIds,
        string type,
        string title,
        string message)
    {
        if (memberIds == null || memberIds.Count == 0) return;
        try
        {
            await _notificationService.SendPushToMembersAsync(memberIds, type, title, message);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex,
                "Push notification failed (type={Type}, title={Title})", type, title);
        }
    }

    public async Task ProcessSessionStatusesAsync()
    {
        var now = VietnamTimeHelper.Now();

        // ─── 0) AUTO CANCEL ───────────────────────────────────────────────────
        // Assigned nhưng tới giờ mà request chưa Published → Cancelled
        var invalidSessions = await _unitOfWork.SessionRepository.GetSessionsForAutoProcessAsync(
            s => s.Status == (short)SessionStatus.Assigned &&
                 s.StartAt <= now &&
                 s.Request.Status != (short)RequestStatus.Published);

        if (invalidSessions.Count > 0)
        {
            // FIX #2: bọc toàn bộ DB writes trong 1 transaction
            await using var tx = await _unitOfWork.BeginTransactionAsync();
            try
            {
                foreach (var session in invalidSessions)
                {
                    session.Status = (short)SessionStatus.Cancelled;
                    session.UpdatedAt = now;
                    _unitOfWork.SessionRepository.Update(session);

                    // cancel assignments
                    foreach (var assignment in session.Assignments)
                        assignment.Status = (short)AssignmentStatus.Cancelled;

                    // cancel reservation equipment
                    if (session.Reservation?.EquipmentReservations != null)
                    {
                        foreach (var equipment in session.Reservation.EquipmentReservations)
                            equipment.IsTemporarilyCancelled = true;
                    }

                    // delete attendances
                    var attendances = await _unitOfWork.AttendanceRepository
                        .GetBySessionIdAsync(session.SessionId);
                    if (attendances.Any())
                        _unitOfWork.AttendanceRepository.DeleteRange(attendances);
                }

                await _unitOfWork.SaveChangesAsync();
                await tx.CommitAsync();
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync();
                _logger.LogError(ex, "ProcessSessionStatuses step 0 (AutoCancel) failed — rolled back.");
                // Không throw: cho phép các bước 1/2/3 tiếp tục
            }

            // Push notifications (ngoài transaction, lỗi push không rollback DB)
            try
            {
                var managers = await _unitOfWork.MemberRepository
                    .GetMembersByRoleAsync((short)StaffRole.Manager);
                var managerIds = managers.Select(m => m.MemberId).ToList();

                var sessionsByRequest = invalidSessions.GroupBy(s => s.RequestId);
                foreach (var group in sessionsByRequest)
                {
                    var requestSessions = group.ToList();
                    var notifyIds = new HashSet<long>();

                    foreach (var session in requestSessions)
                    {
                        if (session.Request?.ProgramCoordinatorId != null)
                            notifyIds.Add(session.Request.ProgramCoordinatorId.Value);

                        if (session.Assignments != null)
                        {
                            foreach (var assignment in session.Assignments)
                            {
                                //if (assignment.StaffMemberId.HasValue)
                                //    notifyIds.Add(assignment.StaffMemberId.Value);
                                if (assignment.AssignedByMemberId.HasValue)
                                    notifyIds.Add(assignment.AssignedByMemberId.Value);
                            }
                        }

                        if (session.Reservation?.CreatedByMemberId != null)
                            notifyIds.Add(session.Reservation.CreatedByMemberId.Value);
                    }

                    foreach (var managerId in managerIds)
                        notifyIds.Add(managerId);

                    var firstSession = requestSessions.FirstOrDefault();
                    var requestCode = firstSession?.Request?.RequestCode ?? "N/A";
                    string sessionType = firstSession?.SubjectSessionId.HasValue == true
                        ? "Buổi học"
                        : firstSession?.EventSessionId.HasValue == true
                            ? "Buổi sự kiện"
                            : "Buổi";

                    var sessionNumbers = requestSessions
                        .OrderBy(s => s.SessionNo)
                        .Select(s => $"thứ {s.SessionNo}");
                    var sessionText = string.Join(", ", sessionNumbers);

                    var message = requestSessions.Count == 1
                        ? $"{sessionType} thứ {firstSession.SessionNo} (yêu cầu {requestCode}) đã bị hệ thống tự động huỷ do yêu cầu chưa sẵn sàng triển khai. " +
                          $"Vui lòng kiểm tra lại công việc, lịch làm việc hoặc tài nguyên bạn đang phụ trách."
                        : $"Các {sessionType.ToLower()} {sessionText} (yêu cầu {requestCode}) đã bị hệ thống tự động huỷ do yêu cầu chưa sẵn sàng triển khai. " +
                          $"Vui lòng kiểm tra lại công việc, lịch làm việc hoặc tài nguyên bạn đang phụ trách.";

                    string title = requestSessions.Count == 1
                        ? $"{sessionType} bị huỷ tự động"
                        : $"Các {sessionType.ToLower()} bị huỷ tự động";

                    // FIX #1: push lỗi không crash job
                    await TrySendPushAsync(notifyIds.ToList(), "SESSION", title, message);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "ProcessSessionStatuses step 0 — notification phase failed.");
            }
        }

        // ─── 0b) AUTO CANCEL: Approved / Assigning / AssignmentRejected tới giờ ──
        // Session đã được duyệt hoặc đang phân công nhưng tới giờ bắt đầu mà chưa triển khai được
        var staleSessions = await _unitOfWork.SessionRepository.GetSessionsForAutoProcessAsync(
            s => (s.Status == (short)SessionStatus.Approved ||
                  s.Status == (short)SessionStatus.Assigning ||
                  s.Status == (short)SessionStatus.AssignmentRejected) &&
                 s.StartAt <= now);

        if (staleSessions.Count > 0)
        {
            await using var txStale = await _unitOfWork.BeginTransactionAsync();
            try
            {
                foreach (var session in staleSessions)
                {
                    session.Status = (short)SessionStatus.Cancelled;
                    session.UpdatedAt = now;
                    _unitOfWork.SessionRepository.Update(session);

                    // Cancel tất cả assignment chưa bị cancel
                    foreach (var assignment in session.Assignments)
                        assignment.Status = (short)AssignmentStatus.Cancelled;

                    // Cancel reservation equipment
                    if (session.Reservation?.EquipmentReservations != null)
                    {
                        foreach (var equipment in session.Reservation.EquipmentReservations)
                            equipment.IsTemporarilyCancelled = true;
                    }

                    // Delete attendances
                    var attendances = await _unitOfWork.AttendanceRepository
                        .GetBySessionIdAsync(session.SessionId);
                    if (attendances.Any())
                        _unitOfWork.AttendanceRepository.DeleteRange(attendances);
                }

                await _unitOfWork.SaveChangesAsync();

                // Cập nhật request status cho các request bị ảnh hưởng
                var staleRequestIds = staleSessions.Select(s => s.RequestId).Distinct().ToList();
                foreach (var requestId in staleRequestIds)
                {
                    var requestEntity = await _unitOfWork.RequestRepository
                        .GetByIdWithSessionsAsync(requestId);
                    if (requestEntity == null) continue;

                    var allSessions = requestEntity.Sessions;
                    var futureSessions = allSessions
                        .Where(s => s.StartAt > now && s.Status != (short)SessionStatus.Cancelled)
                        .ToList();

                    if (!futureSessions.Any())
                    {
                        var hasStarted = allSessions.Any(s =>
                            s.Status == (short)SessionStatus.Ongoing ||
                            s.Status == (short)SessionStatus.Completed);
                        requestEntity.Status = hasStarted
                            ? (short)RequestStatus.Completed
                            : (short)RequestStatus.Cancelled;
                        requestEntity.UpdatedAt = now;
                    }
                    else
                    {
                        var allAssignedOrCancelled = allSessions.All(s =>
                            s.Status == (short)SessionStatus.Assigned ||
                            s.Status == (short)SessionStatus.Cancelled);

                        var allAssigningOrCancelled = allSessions.All(s =>
                            s.Status == (short)SessionStatus.Assigning ||
                            s.Status == (short)SessionStatus.Cancelled);
                        var managers = await _unitOfWork.MemberRepository.GetMembersByRoleAsync((short)StaffRole.Manager);

                        var managerIds = managers.Select(m => m.MemberId).ToList();
                        if (allAssignedOrCancelled)
                        {
                            requestEntity.Status = (short)RequestStatus.Published;
                            requestEntity.UpdatedAt = now;
                            // ===== NOTIFICATION: REQUEST PUBLISHED =====
                            try
                            {
                                // ===== NOTIFY ALL STAFF IN THIS REQUEST =====
                                var sessions = await _unitOfWork.SessionRepository
                                    .GetAllAsync(s => s.RequestId == requestEntity.RequestId);

                                var sessionIds = sessions.Select(s => s.SessionId).ToList();
                                                                                                                                                                    
                                var assignments = await _unitOfWork.AssignmentRepository
                                    .GetAllAsync(a => sessionIds.Contains(a.SessionId)
                                                   && a.Status == (short)AssignmentStatus.Approved
                                                   && a.StaffMemberId.HasValue);

                                var staffIds = assignments
                                    .Select(a => a.StaffMemberId.Value)
                                    .Distinct()
                                    .ToList();
                                
                                if (staffIds.Any())
                                {
                                    await _notificationService.SendPushToMembersAsync(
                                        memberIds: staffIds,
                                        type: "ASSIGNMENT",
                                        title: "Bạn có lịch phân công mới",
                                        message: $"Bạn có lịch phân công mới từ yêu cầu {requestEntity.RequestCode}. Vui lòng kiểm tra và báo bận trước 2 ngày diễn ra!"
                                    );
                                }

                                if (requestEntity.ProgramCoordinatorId.HasValue)
                                {
                                    await _notificationService.SendPushToMembersAsync(
                                        memberIds: new List<long> { requestEntity.ProgramCoordinatorId.Value },
                                        type: "REQUEST",
                                        title: "Yêu cầu đã sẵn sàng",
                                        message:
                                            $"Yêu cầu ({requestEntity.RequestCode}) đã được phân công đầy đủ và sẵn sàng triển khai!."
                                    );
                                }

                                if (managerIds.Any())
                                {
                                    await _notificationService.SendPushToMembersAsync(
                                        memberIds: managerIds,
                                        type: "REQUEST",
                                        title: "Yêu cầu đã sẵn sàng",
                                        message:
                                            $"Yêu cầu ({requestEntity.RequestCode}) đã được phân công đầy đủ và sẵn sàng triển khai!."
                                    );
                                }
                            }
                            catch (Exception ex)
                            {
                                // log nếu cần
                            }
                        }
                        else if (allAssigningOrCancelled)
                        {
                            requestEntity.Status = (short)RequestStatus.Assigning;
                            requestEntity.UpdatedAt = now;
                            if (managerIds.Any())
                            {
                                await _notificationService.SendPushToMembersAsync(
                                    managerIds,
                                    "ASSIGNMENT",
                                    "Hoàn tất phân công",
                                    $"Tất cả các buổi trong yêu cầu {requestEntity.RequestCode} đã được phân công. Bạn hãy vào phê duyệt nhé!"
                                );
                            }
                        }
                    }
                }

                await _unitOfWork.SaveChangesAsync();
                await txStale.CommitAsync();
            }
            catch (Exception ex)
            {
                await txStale.RollbackAsync();
                _logger.LogError(ex, "ProcessSessionStatuses step 0b (AutoCancel stale) failed — rolled back.");
            }

            // Notifications
            try
            {
                var managers = await _unitOfWork.MemberRepository
                    .GetMembersByRoleAsync((short)StaffRole.Manager);
                var managerIds = managers.Select(m => m.MemberId).ToList();

                foreach (var group in staleSessions.GroupBy(s => s.RequestId))
                {
                    var groupSessions = group.ToList();
                    var notifyIds = new HashSet<long>();

                    foreach (var session in groupSessions)
                    {
                        if (session.Request?.ProgramCoordinatorId != null)
                            notifyIds.Add(session.Request.ProgramCoordinatorId.Value);

                        if (session.Assignments != null)
                        {
                            foreach (var a in session.Assignments)
                            {
                                if (a.StaffMemberId.HasValue) notifyIds.Add(a.StaffMemberId.Value);
                                if (a.AssignedByMemberId.HasValue) notifyIds.Add(a.AssignedByMemberId.Value);
                            }
                        }
                    }
                    foreach (var mid in managerIds) notifyIds.Add(mid);

                    var first = groupSessions.FirstOrDefault();
                    var requestCode = first?.Request?.RequestCode ?? "N/A";
                    string sessionType = first?.SubjectSessionId.HasValue == true ? "Buổi học"
                        : first?.EventSessionId.HasValue == true ? "Buổi sự kiện" : "Buổi";

                    var sessionNums = string.Join(", ", groupSessions.OrderBy(s => s.SessionNo).Select(s => $"thứ {s.SessionNo}"));
                    var msg = groupSessions.Count == 1
                        ? $"{sessionType} thứ {first!.SessionNo} (yêu cầu {requestCode}) đã bị hệ thống tự động huỷ do chưa hoàn tất phân công trước giờ bắt đầu."
                        : $"Các {sessionType.ToLower()} {sessionNums} (yêu cầu {requestCode}) đã bị hệ thống tự động huỷ do chưa hoàn tất phân công trước giờ bắt đầu.";
                    var title = groupSessions.Count == 1 ? $"{sessionType} bị huỷ tự động" : $"Các {sessionType.ToLower()} bị huỷ tự động";

                    await TrySendPushAsync(notifyIds.ToList(), "SESSION", title, msg);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "ProcessSessionStatuses step 0b — notification phase failed.");
            }
        }

        // ─── 0c) AUTO REJECT: Pending tới giờ mà chưa được duyệt ────────────
        // Nếu có bất kỳ session nào của request vẫn Pending khi tới giờ bắt đầu
        // → reject toàn bộ session của request đó + reject request + notify PC
        var pendingSessions = await _unitOfWork.SessionRepository.GetSessionsForAutoProcessAsync(
            s => s.Status == (short)SessionStatus.Pending &&
                 s.StartAt <= now);

        if (pendingSessions.Count > 0)
        {
            await using var txPending = await _unitOfWork.BeginTransactionAsync();
            try
            {
                // Lấy danh sách requestId bị ảnh hưởng
                var pendingRequestIds = pendingSessions.Select(s => s.RequestId).Distinct().ToList();

                foreach (var requestId in pendingRequestIds)
                {
                    var requestEntity = await _unitOfWork.RequestRepository
                        .GetByIdWithSessionsAsync(requestId);
                    if (requestEntity == null) continue;

                    // Reject toàn bộ session của request (trừ những session đã Completed/Ongoing)
                    foreach (var session in requestEntity.Sessions)
                    {
                        if (session.Status == (short)SessionStatus.Completed ||
                            session.Status == (short)SessionStatus.Ongoing)
                            continue;

                        session.Status = (short)SessionStatus.Rejected;
                        session.UpdatedAt = now;
                        _unitOfWork.SessionRepository.Update(session);
                    }

                    // Reject request
                    requestEntity.Status = (short)RequestStatus.Rejected;
                    requestEntity.UpdatedAt = now;
                }

                await _unitOfWork.SaveChangesAsync();
                await txPending.CommitAsync();
            }
            catch (Exception ex)
            {
                await txPending.RollbackAsync();
                _logger.LogError(ex, "ProcessSessionStatuses step 0c (AutoReject pending) failed — rolled back.");
            }

            // Notifications — chỉ notify PC của từng request
            try
            {
                foreach (var group in pendingSessions.GroupBy(s => s.RequestId))
                {
                    var groupSessions = group.ToList();
                    var first = groupSessions.FirstOrDefault();
                    if (first?.Request?.ProgramCoordinatorId == null) continue;

                    var requestCode = first.Request.RequestCode ?? "N/A";

                    await TrySendPushAsync(
                        new List<long> { first.Request.ProgramCoordinatorId.Value },
                        "REQUEST",
                        "Đơn yêu cầu bị từ chối tự động",
                        $"Đơn yêu cầu {requestCode} đã bị hủy do chưa được duyệt trong thời gian yêu cầu."
                    );
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "ProcessSessionStatuses step 0c — notification phase failed.");
            }
        }

        // ─── 1) ASSIGNED → ONGOING khi StartAt <= now ────────────────────────
        var assignedSessions = await _unitOfWork.SessionRepository.GetAssignedSessionsToStartAsync(now);

        if (assignedSessions.Count > 0)
        {
            foreach (var session in assignedSessions)
            {
                session.Status = (short)SessionStatus.Ongoing;
                session.UpdatedAt = now;
                _unitOfWork.SessionRepository.Update(session);
            }
            await _unitOfWork.SaveChangesAsync();

            var managers = await _unitOfWork.MemberRepository.GetMembersByRoleAsync((short)StaffRole.Manager);
            var managerIds = managers.Select(m => m.MemberId).ToHashSet();

            foreach (var session in assignedSessions)
            {
                var notifyNormal = new HashSet<long>();
                var notifyPrepare = new HashSet<long>();
                var notifyAttendance = new HashSet<long>();

                notifyNormal.UnionWith(managerIds);

                if (session.Request?.ProgramCoordinatorId != null)
                    notifyNormal.Add(session.Request.ProgramCoordinatorId.Value);

                if (session.Assignments != null)
                {
                    foreach (var a in session.Assignments)
                    {
                        if (a.StaffMemberId.HasValue)
                            notifyPrepare.Add(a.StaffMemberId.Value);
                    }
                }

                if (session.Attendances != null)
                {
                    foreach (var att in session.Attendances)
                    {
                        if (att.AttendanceByMemberId.HasValue)
                            notifyAttendance.Add(att.AttendanceByMemberId.Value);
                    }
                }

                notifyPrepare.ExceptWith(notifyAttendance);
                notifyPrepare.ExceptWith(notifyNormal);

                var requestCode = session.Request?.RequestCode ?? "N/A";
                string sessionType = session.SubjectSessionId.HasValue
                    ? "Buổi học"
                    : session.EventSessionId.HasValue
                        ? "Buổi sự kiện"
                        : "Buổi";

                // FIX #1: tất cả push dùng TrySendPushAsync
                await TrySendPushAsync(notifyNormal.ToList(), "SESSION",
                    $"{sessionType} đang triển khai",
                    $"{sessionType} thứ {session.SessionNo} (yêu cầu {requestCode}) đã bắt đầu triển khai.");

                await TrySendPushAsync(notifyPrepare.ToList(), "SESSION",
                    $"{sessionType} đang triển khai",
                    $"{sessionType} thứ {session.SessionNo} (yêu cầu {requestCode}) đã bắt đầu. Vui lòng chuẩn bị triển khai.");

                await TrySendPushAsync(notifyAttendance.ToList(), "SESSION",
                    $"{sessionType} đang triển khai",
                    $"{sessionType} thứ {session.SessionNo} (yêu cầu {requestCode}) đã bắt đầu. Bạn là người điểm danh, vui lòng thực hiện điểm danh.");
            }
        }

        // ─── 2) ONGOING → COMPLETED khi EndAt <= now ─────────────────────────
        var ongoingSessions = await _unitOfWork.SessionRepository.GetOngoingSessionsToCompleteAsync(now);

        if (ongoingSessions.Count > 0)
        {
            foreach (var session in ongoingSessions)
            {
                session.Status = (short)SessionStatus.Completed;
                session.UpdatedAt = now;
                _unitOfWork.SessionRepository.Update(session);
            }
            await _unitOfWork.SaveChangesAsync();

            var managers = await _unitOfWork.MemberRepository.GetMembersByRoleAsync((short)StaffRole.Manager);
            var managerIds = managers.Select(m => m.MemberId).ToHashSet();

            foreach (var session in ongoingSessions)
            {
                var notifyNormal = new HashSet<long>();
                var notifyPrepare = new HashSet<long>();
                var notifyAttendance = new HashSet<long>();

                notifyNormal.UnionWith(managerIds);

                if (session.Request?.ProgramCoordinatorId != null)
                    notifyNormal.Add(session.Request.ProgramCoordinatorId.Value);

                if (session.Assignments != null)
                {
                    foreach (var a in session.Assignments)
                    {
                        if (a.StaffMemberId.HasValue)
                            notifyPrepare.Add(a.StaffMemberId.Value);
                    }
                }

                if (session.Attendances != null)
                {
                    foreach (var att in session.Attendances)
                    {
                        if (att.AttendanceByMemberId.HasValue)
                            notifyAttendance.Add(att.AttendanceByMemberId.Value);
                    }
                }

                notifyPrepare.ExceptWith(notifyAttendance);
                notifyPrepare.ExceptWith(notifyNormal);

                var requestCode = session.Request?.RequestCode ?? "N/A";
                string sessionType = session.SubjectSessionId.HasValue
                    ? "Buổi học"
                    : session.EventSessionId.HasValue
                        ? "Buổi sự kiện"
                        : "Buổi";

                // FIX #1: tất cả push dùng TrySendPushAsync
                await TrySendPushAsync(notifyNormal.ToList(), "SESSION",
                    $"{sessionType} đã kết thúc",
                    $"{sessionType} thứ {session.SessionNo} (yêu cầu {requestCode}) đã kết thúc.");

                await TrySendPushAsync(notifyPrepare.ToList(), "SESSION",
                    $"{sessionType} đã kết thúc",
                    $"{sessionType} thứ {session.SessionNo} (yêu cầu {requestCode}) đã kết thúc. Vui lòng ghi nhận hợp đồng và hoàn thành báo cáo công việc!");

                await TrySendPushAsync(notifyAttendance.ToList(), "SESSION",
                    $"{sessionType} đã kết thúc",
                    $"{sessionType} thứ {session.SessionNo} (yêu cầu {requestCode}) đã kết thúc. Vui lòng ghi nhận hợp đồng và hoàn thành báo cáo công việc. Bạn là người điểm danh, vui lòng kết thúc điểm danh cho mọi người.");
            }
        }

        // ─── 3) PUBLISHED request → COMPLETED khi tất cả session xong ────────
        var publishedRequests = await _unitOfWork.RequestRepository
            .GetAllAsync(r => r.Status == (short)RequestStatus.Published);

        if (publishedRequests.Count > 0)
        {
            // FIX #3: batch load tất cả session 1 lần, tránh N+1
            var publishedRequestIds = publishedRequests.Select(r => r.RequestId).ToList();
            var allRelatedSessions = await _unitOfWork.SessionRepository
                .GetAllAsync(s => publishedRequestIds.Contains(s.RequestId));
            var sessionsByRequestId = allRelatedSessions
                .GroupBy(s => s.RequestId)
                .ToDictionary(g => g.Key, g => g.ToList());

            var completedRequests = new List<(string RequestCode, long? ProgramCoordinatorId)>();

            foreach (var request in publishedRequests)
            {
                if (!sessionsByRequestId.TryGetValue(request.RequestId, out var requestSessions))
                    continue;

                var allDone = requestSessions.Count > 0 && requestSessions
                    .All(s => s.Status == (short)SessionStatus.Completed ||
                              s.Status == (short)SessionStatus.Cancelled);
                if (!allDone) continue;

                var requestToUpdate = await _unitOfWork.RequestRepository
                    .GetByIdAsync(request.RequestId, trackChanges: true);
                if (requestToUpdate == null) continue;

                requestToUpdate.Status = (short)RequestStatus.Completed;
                requestToUpdate.UpdatedAt = now;
                _unitOfWork.RequestRepository.Update(requestToUpdate);
                completedRequests.Add((request.RequestCode, request.ProgramCoordinatorId));
            }

            if (completedRequests.Count > 0)
            {
                await _unitOfWork.SaveChangesAsync();

                var managers = await _unitOfWork.MemberRepository
                    .GetMembersByRoleAsync((short)StaffRole.Manager);
                var managerIds = managers.Select(m => m.MemberId).ToHashSet();

                foreach (var item in completedRequests)
                {
                    var notifyIds = new HashSet<long>();
                    notifyIds.UnionWith(managerIds);

                    if (item.ProgramCoordinatorId.HasValue)
                        notifyIds.Add(item.ProgramCoordinatorId.Value);

                    // FIX #1: push dùng TrySendPushAsync
                    await TrySendPushAsync(notifyIds.ToList(), "REQUEST",
                        "Yêu cầu đã hoàn thành",
                        $"Yêu cầu {item.RequestCode ?? "N/A"} đã hoàn thành. Vui lòng hãy vào kiểm tra thông tin!");
                }
            }
        }
    }

    public async Task ProcessBorrowingStatusesAsync()
    {
        var now = VietnamTimeHelper.Now();

        // ─── Reminder trước 30 phút (window 15p) ─────────────────────────────
        var reminderStart = now.AddMinutes(30);
        var reminderEnd = now.AddMinutes(45);

        var upcoming = await _unitOfWork.BorrowingRepository.GetAllAsync(
            b => b.Status == (short)BorrowingStatus.Borrowed &&
                 b.ReturnedDueDate.HasValue &&
                 b.ReturnedDueDate.Value >= reminderStart &&
                 b.ReturnedDueDate.Value < reminderEnd);

        foreach (var borrowing in upcoming)
        {
            var notifyIds = new HashSet<long>();
            if (borrowing.BorrowedByMemberId > 0) notifyIds.Add(borrowing.BorrowedByMemberId);
            if (borrowing.LentByMemberId > 0) notifyIds.Add(borrowing.LentByMemberId);

            await TrySendPushAsync(notifyIds.ToList(), "BORROWING",
                "Sắp đến hạn trả thiết bị",
                $"Phiếu mượn #{borrowing.BorrowingId} sẽ hết hạn lúc {borrowing.ReturnedDueDate:HH:mm dd/MM}. Vui lòng chuẩn bị hoàn trả.");
        }

        // ─── Borrowed → Overdue khi ReturnedDueDate < now ────────────────────
        var borrowed = await _unitOfWork.BorrowingRepository.GetAllAsync(
            b => b.Status == (short)BorrowingStatus.Borrowed &&
                 b.ReturnedDueDate.HasValue &&
                 b.ReturnedDueDate.Value < now);

        if (!borrowed.Any())
            return;

        // Lấy Equipment Supervisor 1 lần
        var equipmentSupervisors = await _unitOfWork.MemberRepository
            .GetMembersByRoleAsync((short)StaffRole.EquipmentSupervisor);
        var equipmentSupervisorIds = equipmentSupervisors
            .Select(m => m.MemberId)
            .Distinct()
            .ToList();

        foreach (var borrowing in borrowed)
        {
            borrowing.Status = (short)BorrowingStatus.Overdue;
            _unitOfWork.BorrowingRepository.Update(borrowing);

            // ===== LẤY DANH SÁCH THIẾT BỊ QUÁ HẠN =====
            var overdueEquipmentBorrowings = await _unitOfWork.EquipmentBorrowingRepository
                .GetByBorrowingIdAsync(borrowing.BorrowingId);

            var overdueEquipmentIds = overdueEquipmentBorrowings
                .Where(eb => eb.Status == (short)EquipmentBorrowingStatus.Borrowed) // Chưa trả
                .Select(eb => eb.EquipmentId)
                .ToList();

            // ===== XỬ LÝ RESERVATION TƯƠNG LAI CỦA THIẾT BỊ QUÁ HẠN =====
            foreach (var equipmentId in overdueEquipmentIds)
            {
                var equipment = await _unitOfWork.EquipmentRepository.GetByIdAsync(equipmentId);
                if (equipment == null) continue;

                // Lấy reservation tương lai của thiết bị này
                var futureReservations = await _unitOfWork.EquipmentReservationRepository
                    .GetFutureReservationsAsync(equipmentId, now);

                foreach (var er in futureReservations)
                {
                    // Chỉ cancel những reservation đang active (IsTemporarilyCancelled = false)
                    if (er.IsTemporarilyCancelled != false)
                        continue;

                    // Chuyển sang chờ xác nhận
                    er.IsTemporarilyCancelled = null;

                
                    // ===== NOTIFICATION CHO EQUIPMENT SUPERVISOR =====
                    if (equipmentSupervisorIds.Any())
                    {
                        var sessions = er.Reservation?.Sessions?.ToList() ?? new List<Session>();
                        var sessionInfo = sessions.Any()
                            ? string.Join("; ", sessions.Select(s => $"Buổi {s.SessionNo} ({s.Request?.RequestCode ?? "N/A"})"))
                            : "không có buổi cụ thể";

                        await TrySendPushAsync(
                            equipmentSupervisorIds,
                            "RESERVATION",
                            "Đơn yêu cầu thiết bị cần xác nhận lại",
                            $"Đơn yêu cầu thiết bị ({sessionInfo}) đang chờ xác nhận lại do thiết bị {equipment.EquipmentCode} " +
                            $"bị quá hạn trả từ phiếu mượn #{borrowing.BorrowingId}. " +
                            $"Vui lòng kiểm tra và xác nhận lại tình trạng đơn."
                        );
                    }
                }
            }

            // ===== NOTIFICATION CHO NGƯỜI MƯỢN VÀ NGƯỜI CHO MƯỢN =====
            var notifyIds = new HashSet<long>();
            if (borrowing.BorrowedByMemberId > 0) notifyIds.Add(borrowing.BorrowedByMemberId);
            if (borrowing.LentByMemberId > 0) notifyIds.Add(borrowing.LentByMemberId);

            await TrySendPushAsync(notifyIds.ToList(), "BORROWING",
                "Phiếu mượn đã quá hạn trả",
                $"Phiếu mượn #{borrowing.BorrowingId} đã hết hạn trả. Vui lòng kiểm tra và xử lý gấp!");
        }

        await _unitOfWork.SaveChangesAsync();
    }

    public async Task SendDailyDueBorrowingReminderAsync()
    {
        var now = VietnamTimeHelper.Now();
        var today = now.Date;
        var tomorrow = today.AddDays(1);

        var dueToday = await _unitOfWork.BorrowingRepository.GetAllAsync(
            b => b.Status == (short)BorrowingStatus.Borrowed &&
                 b.ReturnedDueDate.HasValue &&
                 b.ReturnedDueDate.Value >= today &&
                 b.ReturnedDueDate.Value < tomorrow);

        if (!dueToday.Any())
            return;

        foreach (var borrowing in dueToday)
        {
            var notifyIds = new HashSet<long>();
            if (borrowing.BorrowedByMemberId > 0) notifyIds.Add(borrowing.BorrowedByMemberId);
            if (borrowing.LentByMemberId > 0) notifyIds.Add(borrowing.LentByMemberId);

            await TrySendPushAsync(notifyIds.ToList(), "BORROWING",
                "Nhắc nhở trả thiết bị hôm nay",
                $"Đơn mượn #{borrowing.BorrowingId} cần được trả hôm nay trước {borrowing.ReturnedDueDate:HH:mm}. Vui lòng sắp xếp thời gian hoàn trả.");
        }
    }

    public async Task NotifySessionsAndReservationsTodayAsync()
    {
        await Task.Delay(1000);

        var today = VietnamTimeHelper.Now().Date;
        var tomorrow = today.AddDays(1);
        Console.WriteLine($"[TIME] Today: {today}, Tomorrow: {tomorrow}");

        var sessionsToday = await _unitOfWork.SessionRepository
            .GetSessionsWithDetailsForTodayAsync(today);

        var managers = await _unitOfWork.MemberRepository
            .GetMembersByRoleAsync((short)StaffRole.Manager);
        var managerIds = managers.Select(m => m.MemberId).ToHashSet();

        var equipmentSupervisors = await _unitOfWork.MemberRepository
            .GetMembersByRoleAsync((short)StaffRole.EquipmentSupervisor);
        var equipmentSupervisorIds = equipmentSupervisors.Select(m => m.MemberId).ToHashSet();

        foreach (var session in sessionsToday)
        {
            var notifyIds = new HashSet<long>();
            notifyIds.UnionWith(managerIds);

            if (session.Request?.ProgramCoordinatorId != null)
                notifyIds.Add(session.Request.ProgramCoordinatorId.Value);

            if (session.Assignments != null)
            {
                foreach (var a in session.Assignments)
                {
                    if (a.StaffMemberId.HasValue)
                        notifyIds.Add(a.StaffMemberId.Value);
                }
            }

            var requestCode = session.Request?.RequestCode ?? "N/A";
            string sessionType = session.SubjectSessionId.HasValue
                ? "Buổi học"
                : session.EventSessionId.HasValue
                    ? "Buổi sự kiện"
                    : "Buổi";

            await TrySendPushAsync(notifyIds.ToList(), "SESSION",
                $"{sessionType} diễn ra hôm nay",
                $"{sessionType} thứ {session.SessionNo} (yêu cầu {requestCode}) sẽ diễn ra hôm nay. Vui lòng chuẩn bị và kiểm tra lịch làm việc.");
        }

        var reservationsToday = await _unitOfWork.ReservationRepository
            .GetReservationsWithReservedEquipmentTodayAsync(today, tomorrow);
        Console.WriteLine($"[RESERVATION] Count: {reservationsToday.Count}");

        if (reservationsToday.Any() && equipmentSupervisorIds.Any())
        {
            await TrySendPushAsync(equipmentSupervisorIds.ToList(), "EQUIPMENT",
                "Đơn yêu cầu thiết bị hôm nay",
                $"Có {reservationsToday.Count} đơn mượn thiết bị hôm nay. Vui lòng kiểm tra và chuẩn bị thiết bị.");
        }
    }
}
