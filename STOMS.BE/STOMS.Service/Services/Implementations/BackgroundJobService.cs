using AutoMapper;
using Microsoft.EntityFrameworkCore;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;
using STOMS.Repository.UnitOfWork;
using STOMS.Service.Common;
using STOMS.Service.Services.Helpers;
using STOMS.Service.Services.Interfaces;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Implementations;

public class BackgroundJobService : IBackgroundJobService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly INotificationService _notificationService;

    public BackgroundJobService(IUnitOfWork unitOfWork, IMapper mapper, INotificationService notificationService)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _notificationService = notificationService;
    }

    public async Task ProcessSessionStatusesAsync()
    {
        var now = VietnamTimeHelper.Now();

        // 0) AUTO CANCEL: Assigned nhưng tới giờ mà request chưa Published
        var invalidSessions = await _unitOfWork.SessionRepository.GetSessionsForAutoProcessAsync(
        s => s.Status == (short)SessionStatus.Assigned &&
             s.StartAt <= now &&
             s.Request.Status != (short)RequestStatus.Published
        );

        foreach (var session in invalidSessions)
        {
            session.Status = (short)SessionStatus.Cancelled;
            session.UpdatedAt = now;
            _unitOfWork.SessionRepository.Update(session);

            // cancel assignment
            foreach (var assignment in session.Assignments)
            {
                assignment.Status = (short)AssignmentStatus.Cancelled;
            }

            // cancel reservation
            if (session.Reservation?.EquipmentReservations != null)
            {
                foreach (var equipment in session.Reservation.EquipmentReservations)
                {
                    equipment.IsTemporarilyCancelled = true;
                }
            }

            // delete attendance
            var attendances = await _unitOfWork.AttendanceRepository
                .GetBySessionIdAsync(session.SessionId);

            if (attendances.Any())
            {
                _unitOfWork.AttendanceRepository.DeleteRange(attendances);
            }
        }
        if (invalidSessions.Count > 0)
        {
            var managers = await _unitOfWork.MemberRepository.GetMembersByRoleAsync((short)StaffRole.Manager);

            var managerIds = managers.Select(m => m.MemberId).ToList();
            await _unitOfWork.SaveChangesAsync();
            var sessionsByRequest = invalidSessions.GroupBy(s => s.RequestId);
            foreach (var group in sessionsByRequest)
            {
                var requestSessions = group.ToList();
                var notifyIds = new HashSet<long>();

                foreach (var session in requestSessions)
                {
                    // Program Coordinator
                    if (session.Request?.ProgramCoordinatorId != null)
                        notifyIds.Add(session.Request.ProgramCoordinatorId.Value);

                    // Assignments
                    if (session.Assignments != null)
                    {
                        foreach (var assignment in session.Assignments)
                        {
                            if (assignment.StaffMemberId.HasValue)
                                notifyIds.Add(assignment.StaffMemberId.Value);

                            if (assignment.AssignedByMemberId.HasValue)
                                notifyIds.Add(assignment.AssignedByMemberId.Value);
                        }
                    }

                    // Reservation owner
                    if (session.Reservation?.CreatedByMemberId != null)
                        notifyIds.Add(session.Reservation.CreatedByMemberId.Value);
                }

                // Managers
                foreach (var managerId in managerIds)
                    notifyIds.Add(managerId);

                // ===== BUILD MESSAGE =====
                var firstSession = requestSessions.FirstOrDefault();

                var requestCode = firstSession?.Request?.RequestCode ?? "N/A";

                string sessionType = firstSession?.SubjectSessionId.HasValue == true
                    ? "Buổi học"
                    : firstSession?.EventSessionId.HasValue == true
                        ? "Buổi sự kiện"
                        : "Buổi";

                // list session
                var sessionNumbers = requestSessions
                    .OrderBy(s => s.SessionNo)
                    .Select(s => $"thứ {s.SessionNo}");

                var sessionText = string.Join(", ", sessionNumbers);

                // message
                var message = requestSessions.Count == 1
                    ? $"{sessionType} thứ {firstSession.SessionNo} (yêu cầu {requestCode}) đã bị hệ thống tự động huỷ do yêu cầu chưa sẵn sàng triển khai. " +
                      $"Vui lòng kiểm tra lại công việc, lịch làm việc hoặc tài nguyên bạn đang phụ trách."
                    : $"Các {sessionType.ToLower()} {sessionText} (yêu cầu {requestCode}) đã bị hệ thống tự động huỷ do yêu cầu chưa sẵn sàng triển khai. " +
                      $"Vui lòng kiểm tra lại công việc, lịch làm việc hoặc tài nguyên bạn đang phụ trách.";

                // ===== TITLE =====
                string title = requestSessions.Count == 1
                    ? $"{sessionType} bị huỷ tự động"
                    : $"Các {sessionType.ToLower()} bị huỷ tự động";

                // ===== SEND =====
                if (notifyIds.Any())
                {
                    await _notificationService.SendPushToMembersAsync(
                        memberIds: notifyIds.ToList(),
                        type: "SESSION",
                        title: title,
                        message: message
                    );
                }
            }
        }


        // 1) ASSIGNED (6) → ONGOING (8) khi StartAt <= now
        var assignedSessions = await _unitOfWork.SessionRepository.GetAssignedSessionsToStartAsync(now);

        if (assignedSessions.Count > 0)
        {
            // Update status
            foreach (var session in assignedSessions)
            {
                session.Status = (short)SessionStatus.Ongoing;
                session.UpdatedAt = now;
                _unitOfWork.SessionRepository.Update(session);
            }

            await _unitOfWork.SaveChangesAsync();

            // Lấy managers 1 lần
            var managers = await _unitOfWork.MemberRepository.GetMembersByRoleAsync((short)StaffRole.Manager);
            var managerIds = managers.Select(m => m.MemberId).ToHashSet();

            foreach (var session in assignedSessions)
            {
                var notifyNormal = new HashSet<long>();      // Manager + PC
                var notifyPrepare = new HashSet<long>();     // Người tham gia
                var notifyAttendance = new HashSet<long>();  // Người điểm danh

                // Managers
                notifyNormal.UnionWith(managerIds);

                // PC
                if (session.Request?.ProgramCoordinatorId != null)
                    notifyNormal.Add(session.Request.ProgramCoordinatorId.Value);

                // Assignments
                if (session.Assignments != null)
                {
                    foreach (var a in session.Assignments)
                    {
                        if (!a.StaffMemberId.HasValue) continue;

                        var memberId = a.StaffMemberId.Value;
                        notifyPrepare.Add(memberId);
                    }
                }

                // Attendances
                if (session.Attendances != null)
                {
                    foreach (var att in session.Attendances)
                    {
                        if (att.AttendanceByMemberId.HasValue)
                            notifyAttendance.Add(att.AttendanceByMemberId.Value);
                    }
                }

                // ===== REMOVE DUPLICATE =====
                notifyPrepare.ExceptWith(notifyAttendance); // nếu đã là attendance thì không cần prepare
                notifyPrepare.ExceptWith(notifyNormal);     // nếu là manager thì không cần prepare


                // ===== MESSAGE =====
                var requestCode = session.Request?.RequestCode ?? "N/A";

                // xác định loại buổi
                string sessionType = session.SubjectSessionId.HasValue
                    ? "Buổi học"
                    : session.EventSessionId.HasValue
                        ? "Buổi sự kiện"
                        : "Buổi";

                // format nội dung message
                var normalMessage =
                    $"{sessionType} thứ {session.SessionNo} (yêu cầu {requestCode}) đã bắt đầu triển khai.";

                var prepareMessage =
                    $"{sessionType} thứ {session.SessionNo} (yêu cầu {requestCode}) đã bắt đầu. " +
                    $"Vui lòng chuẩn bị triển khai.";

                var attendanceMessage =
                    $"{sessionType} thứ {session.SessionNo} (yêu cầu {requestCode}) đã bắt đầu. " +
                    $"Bạn là người điểm danh, vui lòng thực hiện điểm danh.";

                // ===== SEND =====
                if (notifyNormal.Any())
                {
                    await _notificationService.SendPushToMembersAsync(
                        notifyNormal.ToList(),
                        "SESSION",
                        $"{sessionType} đang triển khai",
                        normalMessage
                    );
                }

                if (notifyPrepare.Any())
                {
                    await _notificationService.SendPushToMembersAsync(
                        notifyPrepare.ToList(),
                        "SESSION",
                        $"{sessionType} đang triển khai",
                        prepareMessage
                    );
                }

                if (notifyAttendance.Any())
                {
                    await _notificationService.SendPushToMembersAsync(
                        notifyAttendance.ToList(),
                        "SESSION",
                        $"{sessionType} đang triển khai",
                        attendanceMessage
                    );
                }
            }
        }

        // 2) ONGOING (8) → COMPLETED (9) khi EndAt <= now
        var ongoingSessions = await _unitOfWork.SessionRepository.GetOngoingSessionsToCompleteAsync(now);

        if (ongoingSessions.Count > 0)
        {
            // Update status
            foreach (var session in ongoingSessions)
            {
                session.Status = (short)SessionStatus.Completed;
                session.UpdatedAt = now;
                _unitOfWork.SessionRepository.Update(session);
            }

            await _unitOfWork.SaveChangesAsync();

            // Lấy managers 1 lần
            var managers = await _unitOfWork.MemberRepository.GetMembersByRoleAsync((short)StaffRole.Manager);
            var managerIds = managers.Select(m => m.MemberId).ToHashSet();

            foreach (var session in ongoingSessions)
            {
                var notifyNormal = new HashSet<long>();      // Manager + PC
                var notifyPrepare = new HashSet<long>();     // Người tham gia
                var notifyAttendance = new HashSet<long>();  // Người điểm danh

                // Managers
                notifyNormal.UnionWith(managerIds);

                // PC
                if (session.Request?.ProgramCoordinatorId != null)
                    notifyNormal.Add(session.Request.ProgramCoordinatorId.Value);

                // Assignments (người tham gia)
                if (session.Assignments != null)
                {
                    foreach (var a in session.Assignments)
                    {
                        if (!a.StaffMemberId.HasValue) continue;
                        notifyPrepare.Add(a.StaffMemberId.Value);
                    }
                }

                // Attendances (người điểm danh)
                if (session.Attendances != null)
                {
                    foreach (var att in session.Attendances)
                    {
                        if (att.AttendanceByMemberId.HasValue)
                            notifyAttendance.Add(att.AttendanceByMemberId.Value);
                    }
                }

                // ===== REMOVE DUPLICATE =====
                notifyPrepare.ExceptWith(notifyAttendance);
                notifyPrepare.ExceptWith(notifyNormal);

                // ===== MESSAGE =====
                var requestCode = session.Request?.RequestCode ?? "N/A";

                // xác định loại buổi
                string sessionType = session.SubjectSessionId.HasValue
                    ? "Buổi học"
                    : session.EventSessionId.HasValue
                        ? "Buổi sự kiện"
                        : "Buổi";

                // format nội dung message
                var normalMessage =
                    $"{sessionType} thứ {session.SessionNo} (yêu cầu {requestCode}) đã kết thúc.";

                var prepareMessage =
                    $"{sessionType} thứ {session.SessionNo} (yêu cầu {requestCode}) đã kết thúc. " +
                    $"Vui lòng ghi nhận hợp đồng và hoàn thành báo cáo công việc!";

                var attendanceMessage =
                    $"{sessionType} thứ {session.SessionNo} (yêu cầu {requestCode}) đã kết thúc. " +
                    $"Vui lòng ghi nhận hợp đồng và hoàn thành báo cáo công việc. " +
                    $"Bạn là người điểm danh, vui lòng kết thúc điểm danh cho mọi người.";

                // ===== SEND =====
                if (notifyNormal.Any())
                {
                    await _notificationService.SendPushToMembersAsync(
                        notifyNormal.ToList(),
                        "SESSION",
                        $"{sessionType} đã kết thúc",
                        normalMessage
                    );
                }

                if (notifyPrepare.Any())
                {
                    await _notificationService.SendPushToMembersAsync(
                        notifyPrepare.ToList(),
                        "SESSION",
                        $"{sessionType} đã kết thúc",
                        prepareMessage
                    );
                }

                if (notifyAttendance.Any())
                {
                    await _notificationService.SendPushToMembersAsync(
                        notifyAttendance.ToList(),
                        "SESSION",
                        $"{sessionType} đã kết thúc",
                        attendanceMessage
                    );
                }
            }
        }


        // 3) Request đang PUBLISHED (5) mà tất cả session đều COMPLETED (9) hoặc CANCELLED (7) → chuyển request sang COMPLETED (6)
        var publishedRequests = await _unitOfWork.RequestRepository
            .GetAllAsync(r => r.Status == (short)RequestStatus.Published);
        var requestUpdated = false;
        // thêm list này
        var completedRequests = new List<(string RequestCode, long? ProgramCoordinatorId)>();
        foreach (var request in publishedRequests)
        {
            var requestSessions = await _unitOfWork.SessionRepository
                .GetAllAsync(s => s.RequestId == request.RequestId);
            var allDone = requestSessions.Count > 0 && requestSessions
                .All(s => s.Status == (short)SessionStatus.Completed || s.Status == (short)SessionStatus.Cancelled);
            if (!allDone) continue;

            var requestToUpdate = await _unitOfWork.RequestRepository.GetByIdAsync(request.RequestId, trackChanges: true);
            if (requestToUpdate == null) continue;

            requestToUpdate.Status = (short)RequestStatus.Completed;
            requestToUpdate.UpdatedAt = now;
            _unitOfWork.RequestRepository.Update(requestToUpdate);
            requestUpdated = true;
            completedRequests.Add((request.RequestCode, request.ProgramCoordinatorId));
        }

        if (requestUpdated)
        {
            await _unitOfWork.SaveChangesAsync();

            var managers = await _unitOfWork.MemberRepository
                .GetMembersByRoleAsync((short)StaffRole.Manager);

            var managerIds = managers.Select(m => m.MemberId).ToHashSet();

            foreach (var item in completedRequests)
            {
                var notifyIds = new HashSet<long>();

                // Manager
                notifyIds.UnionWith(managerIds);

                // Program Coordinator
                if (item.ProgramCoordinatorId.HasValue)
                    notifyIds.Add(item.ProgramCoordinatorId.Value);

                var message =
                    $"Yêu cầu {item.RequestCode ?? "N/A"} đã hoàn thành. Vui lòng hãy vào kiểm tra thông tin!";

                if (notifyIds.Any())
                {
                    await _notificationService.SendPushToMembersAsync(
                        notifyIds.ToList(),
                        "REQUEST",
                        "Yêu cầu đã hoàn thành",
                        message
                    );
                }
            }
        }

    }

        public async Task ProcessBorrowingStatusesAsync()
        {
            var now = VietnamTimeHelper.Now();


            // ======================================
            // 1. REMINDER TRƯỚC 30 PHÚT (window 15p)
            // ======================================
            var reminderStart = now.AddMinutes(30);
            var reminderEnd = now.AddMinutes(45);

            var upcoming = await _unitOfWork.BorrowingRepository.GetAllAsync(
                b => b.Status == (short)BorrowingStatus.Borrowed &&
                     b.ReturnedDueDate.HasValue &&
                     b.ReturnedDueDate.Value >= reminderStart &&
                     b.ReturnedDueDate.Value < reminderEnd
            );

            foreach (var borrowing in upcoming)
            {
                var notifyIds = new HashSet<long>();

                if (borrowing.BorrowedByMemberId > 0)
                    notifyIds.Add(borrowing.BorrowedByMemberId);

                if (borrowing.LentByMemberId > 0)
                    notifyIds.Add(borrowing.LentByMemberId);

                if (notifyIds.Any())
                {
                    await _notificationService.SendPushToMembersAsync(
                        memberIds: notifyIds.ToList(),
                        type: "BORROWING",
                        title: "Sắp đến hạn trả thiết bị",
                        message: $"Đơn mượn #{borrowing.BorrowingId} sẽ hết hạn lúc {borrowing.ReturnedDueDate:HH:mm dd/MM}. Vui lòng chuẩn bị hoàn trả."
                    );
                }
            }

            // Borrowed (1) → Overdue (4) khi ReturnedDueDate < now
            var borrowed = await _unitOfWork.BorrowingRepository
                .GetAllAsync(
                    b => b.Status == (short)BorrowingStatus.Borrowed &&
                         b.ReturnedDueDate.HasValue &&
                         b.ReturnedDueDate.Value < now);


            if (!borrowed.Any())
                return;

            foreach (var borrowing in borrowed)
            {
                // Update status
                borrowing.Status = (short)BorrowingStatus.Overdue;
                _unitOfWork.BorrowingRepository.Update(borrowing);

                // Collect notify users
                var notifyIds = new HashSet<long>();

                if (borrowing.BorrowedByMemberId > 0)
                    notifyIds.Add(borrowing.BorrowedByMemberId);

                if (borrowing.LentByMemberId > 0)
                    notifyIds.Add(borrowing.LentByMemberId);

                // Send notification
                if (notifyIds.Any())
                {
                    await _notificationService.SendPushToMembersAsync(
                        memberIds: notifyIds.ToList(),
                        type: "BORROWING",
                        title: "Đơn mượn đã quá hạn trả",
                        message: $"Đơn mượn #{borrowing.BorrowingId} đã hết hạn trả. Vui lòng kiểm tra và xử lý gấp!"
                    );
                }
            }

            await _unitOfWork.SaveChangesAsync();

        }

    public async Task SendDailyDueBorrowingReminderAsync()
    {
        var now = VietnamTimeHelper.Now();
        var today = now.Date;
        var tomorrow = today.AddDays(1);

        // Lấy các đơn sẽ hết hạn trong hôm nay
        var dueToday = await _unitOfWork.BorrowingRepository.GetAllAsync(
            b => b.Status == (short)BorrowingStatus.Borrowed &&
                 b.ReturnedDueDate.HasValue &&
                 b.ReturnedDueDate.Value >= today &&
                 b.ReturnedDueDate.Value < tomorrow
        );

        if (!dueToday.Any())
            return;

        foreach (var borrowing in dueToday)
        {
            var notifyIds = new HashSet<long>();

            if (borrowing.BorrowedByMemberId > 0)
                notifyIds.Add(borrowing.BorrowedByMemberId);

            if (borrowing.LentByMemberId > 0)
                notifyIds.Add(borrowing.LentByMemberId);

            if (notifyIds.Any())
            {
                await _notificationService.SendPushToMembersAsync(
                    memberIds: notifyIds.ToList(),
                    type: "BORROWING",
                    title: "Nhắc nhở trả thiết bị hôm nay",
                    message: $"Đơn mượn #{borrowing.BorrowingId} cần được trả hôm nay trước {borrowing.ReturnedDueDate:HH:mm}. Vui lòng sắp xếp thời gian hoàn trả."
                );
            }
        }
    }

    public async Task NotifySessionsAndReservationsTodayAsync()
    {
        await Task.Delay(1000); // đợi 1 giây để dữ liệu hôm nay ổn định

        var today = VietnamTimeHelper.Now().Date;
        var tomorrow = today.AddDays(1);
        Console.WriteLine($"[TIME] Today: {today}, Tomorrow: {tomorrow}");
        // 1) Lấy tất cả session hôm nay (StartAt trong ngày) + include Request + Assignments
        var sessionsToday = await _unitOfWork.SessionRepository.GetSessionsWithDetailsForTodayAsync(today); // repo include Request + Assignments

        // 2) Lấy Manager 1 lần
        var managers = await _unitOfWork.MemberRepository.GetMembersByRoleAsync((short)StaffRole.Manager);
        var managerIds = managers.Select(m => m.MemberId).ToHashSet();

        // 3) Lấy Equipment Supervisor 1 lần
        var equipmentSupervisors = await _unitOfWork.MemberRepository.GetMembersByRoleAsync((short)StaffRole.EquipmentSupervisor);
        var equipmentSupervisorIds = equipmentSupervisors.Select(m => m.MemberId).ToHashSet();

        // ===== Notify session hôm nay =====   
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
            // xác định loại buổi
            string sessionType = session.SubjectSessionId.HasValue
                ? "Buổi học"
                : session.EventSessionId.HasValue
                    ? "Buổi sự kiện"
                    : "Buổi";

            // format message
            var sessionMessage =
                $"{sessionType} thứ {session.SessionNo} (yêu cầu {requestCode}) sẽ diễn ra hôm nay. " +
                $"Vui lòng chuẩn bị và kiểm tra lịch làm việc.";

            // ===== SEND =====
            if (notifyIds.Any())
            {
                await _notificationService.SendPushToMembersAsync(
                    notifyIds.ToList(),
                    "SESSION",
                    $"{sessionType} diễn ra hôm nay",
                    sessionMessage
                );
            }
        }

        // ===== Notify reservation hôm nay (tất cả reservation trong ngày) =====
        var reservationsToday = await _unitOfWork.ReservationRepository.GetReservationsWithReservedEquipmentTodayAsync(today, tomorrow);
        Console.WriteLine($"[RESERVATION] Count: {reservationsToday.Count}");

        if (reservationsToday.Any() && equipmentSupervisorIds.Any())
        {
            var reservationMessage =
                $"Có {reservationsToday.Count} đơn mượn thiết bị hôm nay. Vui lòng kiểm tra và chuẩn bị thiết bị.";

            await _notificationService.SendPushToMembersAsync(
                equipmentSupervisorIds.ToList(),
                "EQUIPMENT",
                "Đơn yêu cầu thiết bị hôm nay",
                reservationMessage
            );
        }
    }
}

