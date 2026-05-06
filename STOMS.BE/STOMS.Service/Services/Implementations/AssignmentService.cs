using AutoMapper;
using Microsoft.Net.Http.Headers;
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
    public class AssignmentService : CrudService<Assignment, AssignmentBM>, IAssignmentService
    {
        private readonly IMapper _mapper;
        private readonly INotificationService _notificationService;

        public AssignmentService(IUnitOfWork unitOfWork, IMapper mapper, INotificationService notificationService) : base(unitOfWork, mapper)
        {
            _mapper = mapper;
            _notificationService = notificationService;
        }

        protected override IEntityRepository<Assignment> GetRepository() => UnitOfWork.AssignmentRepository;

        public override async Task<PagedResult<AssignmentBM>> GetPagedFilteredAsync(
            AssignmentBM filter,
            int pageNumber,
            int pageSize)
        {
            var repo = UnitOfWork.AssignmentRepository;
            var repositoryFilter = _mapper.Map<Assignment>(filter);

            var (entities, total) = await repo.GetPagedWithDetailsByTeamAsync(
                repositoryFilter,
                pageNumber,
                pageSize,
                filter.TeamId);

            var items = _mapper.Map<IReadOnlyList<AssignmentBM>>(entities);
            var totalPages = (int)Math.Ceiling((double)total / pageSize);

            return new PagedResult<AssignmentBM>
            {
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalItems = total,
                TotalPages = totalPages,
                Items = items
            };
        }

        public async Task<IReadOnlyList<AssignmentBM>> AssignMembersAsync(
            IReadOnlyList<AssignMemberItemBM> items,
            long currentMemberId)
        {
            if (items == null || !items.Any())
                throw new ArgumentException("Danh sách phân công thành viên không được để trống.");
            var duplicateAssignmentIds = items
             .GroupBy(x => x.AssignmentId)
             .Where(g => g.Count() > 1)
             .Select(g => g.Key)
             .ToList();

            if (duplicateAssignmentIds.Any())
            {
                throw new ArgumentException("Danh sách phân công bị trùng.");
            }
            var now = VietnamTimeHelper.Now();
            var assignmentRepo = UnitOfWork.AssignmentRepository;
            var updatedList = new List<Assignment>();
            bool shouldNotifyReAssignmentDone = false;
            bool shouldNotifyManager = false;
            bool hasUpdatedAssignment = false;
            // Xác định sessionId chung từ danh sách assignment; đảm bảo tất cả assignment thuộc cùng một session
            long? commonSessionId = null;
            IReadOnlyList<long> assignmentIds = items
                .Select(i => i.AssignmentId)
                .Distinct()
                .ToList();
            var leader = await UnitOfWork.MemberRepository.GetByIdAsync(currentMemberId);
            var isManager = leader?.User?.RoleId == (long)StaffRole.Manager;
            bool isNotifyAssignmentComplete = false;
            if (items.Any(x => x.AssignmentId <= 0))
                throw new ArgumentException("Có mã phân công không hợp lệ.");

            foreach (var id in assignmentIds)
            {
               
                var a = await assignmentRepo.GetByIdAsync(id);
                if (a == null)
                    throw new NotFoundException("Có phân công không tồn tại trong hệ thống.");
                if (commonSessionId == null)    
                    commonSessionId = a.SessionId;
                else if (a.SessionId != commonSessionId.Value)
                    throw new ArgumentException("Các phân công phải thuộc cùng một buổi. Không thể phân công.");
            }

            if (!commonSessionId.HasValue)
                throw new ArgumentException("Không xác định được buổi của danh sách phân công.");

            var sessionId = commonSessionId.Value;

            var session = await UnitOfWork.SessionRepository.GetByIdAsync(sessionId);
            if (session == null)
                throw new ArgumentException("Buổi của phân công này không tồn tại trong hệ thống.");

            var allowedStatuses = new[]
            {
                (short)SessionStatus.Assigned,
                (short)SessionStatus.Approved,
                (short)SessionStatus.Assigning,
                (short)SessionStatus.AssignmentRejected
            };

            // Manager được phép đổi giảng viên (Teacher) cho đến khi session là OnGoing.
            // Kiểm tra xem tất cả items trong request này có phải là Teacher assignment không.
            bool allItemsAreTeacherRole = false;
            if (isManager)
            {
                // Load trước để kiểm tra staffRole
                var preloadedAssignments = await assignmentRepo.GetBySessionIdAsync(sessionId);
                allItemsAreTeacherRole = items.All(item =>
                {
                    var a = preloadedAssignments.FirstOrDefault(x => x.AssignmentId == item.AssignmentId);
                    if (a == null) return false;
                    return Enum.TryParse<StaffRole>(a.StaffRole, ignoreCase: true, out var role)
                           && role == StaffRole.Teacher;
                });
            }

            // Nếu Manager đổi Teacher: cho phép khi session chưa OnGoing (< OnGoing)
            // Ngược lại: chỉ cho phép các trạng thái allowedStatuses như cũ
            if (isManager && allItemsAreTeacherRole)
            {
                if (session.Status == (short)SessionStatus.Ongoing ||
                    session.Status == (short)SessionStatus.Completed ||
                    session.Status == (short)SessionStatus.Cancelled)
                {
                    throw new ArgumentException("Không thể thay đổi giảng viên khi buổi đang diễn ra hoặc đã kết thúc.");
                }
            }
            else if (!allowedStatuses.Contains(session.Status))
            {
                throw new ArgumentException("Chỉ có thể phân công khi buổi ở trạng thái Đã duyệt, Đã phân công, Duyệt phân công hoặc Từ chối phân công.");
            }

            // Lấy tất cả assignment của session để kiểm tra trùng và sử dụng lại
            var allAssignments = await assignmentRepo.GetBySessionIdAsync(sessionId);
            var usedStaffIds = allAssignments
                .Where(a => a.StaffMemberId.HasValue)
                .Select(a => a.StaffMemberId!.Value)
                .ToHashSet();

            foreach (var item in items)
            {
                var assignment = allAssignments.FirstOrDefault(a => a.AssignmentId == item.AssignmentId);
                if (assignment == null)
                    throw new ArgumentException("Có phân công không tồn tại trong hệ thống.");

                if (assignment.SessionId != sessionId)
                    throw new ArgumentException("Các phân công phải thuộc cùng một buổi. Không thể phân công.");

                if (!isManager && assignment.AssignedByMemberId != currentMemberId)
                    throw new UnauthorizedAccessException("Chỉ được phân công thuộc phạm vi nhóm của bạn.");

                // Chỉ xử lý assignment đang ở trạng thái Pending (1) hoặc Rejected (3).
                // Ngoại lệ: Manager đổi Teacher được phép kể cả khi assignment đã Approved/Assigned.
                // Các trạng thái khác: bỏ qua (không throw) để tiếp tục xử lý các assignment khác trong cùng request.
                bool isTeacherAssignment = Enum.TryParse<StaffRole>(assignment.StaffRole, ignoreCase: true, out var assignmentRole)
                                           && assignmentRole == StaffRole.Teacher;
                bool canOverride = isManager && isTeacherAssignment && allItemsAreTeacherRole;

                if (!canOverride &&
                    assignment.Status != (short)AssignmentStatus.Pending &&
                    assignment.Status != (short)AssignmentStatus.Rejected)
                {
                    continue;
                }
                if (item.StaffMemberId <= 0)
                    throw new ArgumentException("Có mã thành viên không hợp lệ.");

                var member = await UnitOfWork.MemberRepository.GetByIdAsync(item.StaffMemberId);
                if (member == null)
                    throw new NotFoundException("Có thành viên được phân công không tồn tại trong hệ thống.");

                // Kiểm tra role của member phải khớp với StaffRole của assignment
                var targetRoleId = MapAssignmentStaffRoleToRoleId(assignment.StaffRole);
                // TeamLeader được phép phân công thay thế cho cả Teacher/Ta
                var teamLeaderRoleId = (long)StaffRole.TeamLeader;
                var memberRoleId = member.RoleId ?? 0;
                if (memberRoleId != targetRoleId && memberRoleId != teamLeaderRoleId)
                    throw new ArgumentException($"Thành viên {member.FullName} không có vai trò phù hợp với vai trò yêu cầu của phân công.");

                // Kiểm tra trùng lịch với các assignment khác của cùng staff
                await EnsureNoScheduleConflictAsync(item.StaffMemberId, assignment.SessionId);

                // Không cho phép cùng một session có nhiều assignment gán cùng một StaffMemberId
                if (usedStaffIds.Contains(item.StaffMemberId) &&
                    assignment.StaffMemberId != item.StaffMemberId)
                {
                    throw new ArgumentException(
                        $"Thành viên {member.FullName} đã được phân công trong buổi này rồi.");
                }
                usedStaffIds.Add(item.StaffMemberId);

                var isChanged = assignment.StaffMemberId != item.StaffMemberId;

                // Hướng 1: Nếu đổi Teacher → xóa attendance cũ của Teacher cũ (nếu có)
                // để tránh duplicate khi duyệt lại sau này.
                if (isChanged && canOverride && assignment.StaffMemberId.HasValue)
                {
                    await UnitOfWork.AttendanceRepository.DeleteByMemberAndSessionAsync(
                        assignment.StaffMemberId.Value, sessionId);
                }

                if (!isChanged && assignment.Status == (short)AssignmentStatus.Pending)
                {
                    continue; // Không update, không log, không noti
                }



                hasUpdatedAssignment = true;

                assignment.StaffMemberId = item.StaffMemberId;
                assignment.AssignedAt = now;
                // Khi update phân công thì luôn set assignment về Pending (1)
                // để phản ánh việc thay thế/đang chờ hoàn tất phân công.
                assignment.Status = (short)AssignmentStatus.Pending;
                assignmentRepo.Update(assignment);
                updatedList.Add(assignment);

                await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                    leader.UserId ?? throw new NotFoundException("UserId không tồn tại."),
                    (short)AuditEntityType.Assignment,
                    "ASSIGN_MEMBER",
                    $"Trưởng nhóm {leader.FullName} đã phân công {member.FullName}(MemberId: {member.MemberId}) dạy buổi {assignment.Session.SessionNo} - {assignment.Session.Request.RequestCode}",
                    assignment.AssignmentId
                );
            }

            await UnitOfWork.SaveChangesAsync();
            allAssignments = await assignmentRepo.GetBySessionIdAsync(sessionId);
            shouldNotifyManager = hasUpdatedAssignment && session.Status == (short)SessionStatus.Assigned;
            // Sau khi lưu, cập nhật status của session theo rule hiện tại
            var sessionEntity = await UnitOfWork.SessionRepository.GetByIdAsync(sessionId, trackChanges: true);
            if (sessionEntity != null)
            {
                // Phân loại assignments theo StaffRole
                var teacherAssignments = allAssignments
                    .Where(a => string.Equals(a.StaffRole, StaffRole.Teacher.ToString(), StringComparison.OrdinalIgnoreCase))
                    .ToList();
                
                var taAssignments = allAssignments
                    .Where(a => string.Equals(a.StaffRole, StaffRole.Ta.ToString(), StringComparison.OrdinalIgnoreCase))
                    .ToList();

                var anyRejected = allAssignments.Any(a => a.Status == (short)AssignmentStatus.Rejected);

                // Check xem tất cả assignments cần thiết đã được assign chưa
                bool allRequiredAssignmentsAssigned = true;

                // Check Teachers (nếu session cần Teachers)
                if ((sessionEntity.TeachersRequired ?? 0) > 0)
                {
                    var anyTeacherUnassigned = teacherAssignments.Any(a => a.StaffMemberId == null);
                    if (anyTeacherUnassigned)
                    {
                        allRequiredAssignmentsAssigned = false;
                    }
                }

                // Check TAs (nếu session cần TAs)
                if ((sessionEntity.TasRequired ?? 0) > 0)
                {
                    // Phải có TA assignments được tạo VÀ tất cả đã assign
                    if (!taAssignments.Any() || taAssignments.Any(a => a.StaffMemberId == null))
                    {
                        allRequiredAssignmentsAssigned = false;
                    }
                }

                // Chỉ chuyển sang ASSIGNING (4) nếu trước đó session đang ở trạng thái APPROVED (2)
                if (sessionEntity.Status == (short)SessionStatus.Approved && allRequiredAssignmentsAssigned)
                {
                    sessionEntity.Status = (short)SessionStatus.Assigning;
                    sessionEntity.UpdatedAt = now;
                    UnitOfWork.SessionRepository.Update(sessionEntity);

                    // Lưu trạng thái session trước khi kiểm tra các session khác của request
                    await UnitOfWork.SaveChangesAsync();

                    // Nếu tất cả session của request đều đang ở trạng thái ASSIGNING (4)
                    // và request đang ở trạng thái APPROVED (3) thì chuyển request sang ASSIGNING (4)
                    var request = await UnitOfWork.RequestRepository.GetByIdAsync(sessionEntity.RequestId, trackChanges: true);
                    // Chỉ chuyển request sang ASSIGNING (4) nếu trước đó đang ở trạng thái APPROVED (3)
                    if (request != null && request.Status == (short)RequestStatus.Approved)
                    {
                        
                        var allSessionsAssigning = await UnitOfWork.SessionRepository.AreAllSessionsAssigningOrCancelledAsync(sessionEntity.RequestId);

                        if (allSessionsAssigning)
                        {
                            request.Status = (short)RequestStatus.Assigning;
                            request.UpdatedAt = now;
                            UnitOfWork.RequestRepository.Update(request);
                            await UnitOfWork.SaveChangesAsync();
                            isNotifyAssignmentComplete = true; // đánh dấu đã gửi thông báo hoàn tất

                        }
                    }
                    //shouldNotifyManager = true;
                }

                // Nếu session đang ở trạng thái ASSIGNMENT_REJECTED (5)
                // và không còn assignment nào ở trạng thái REJECTED (3)
                // thì chuyển session sang ASSIGNING (4)
                if (sessionEntity.Status == (short)SessionStatus.AssignmentRejected && !anyRejected)
                {
                    sessionEntity.Status = (short)SessionStatus.Assigning;
                    sessionEntity.UpdatedAt = now;
                    UnitOfWork.SessionRepository.Update(sessionEntity);
                    await UnitOfWork.SaveChangesAsync();
                    shouldNotifyReAssignmentDone = true;

                }
            }

            // ===== GET MANAGERS =====
            var managers = await UnitOfWork.MemberRepository.GetMembersByRoleAsync((short)StaffRole.Manager);

            var managerIds = managers.Select(m => m.MemberId).ToList();

            if (managerIds.Any())
            {
                string sessionType = session.SubjectSessionId.HasValue
                ? "Buổi học"
                : session.EventSessionId.HasValue
                    ? "Buổi sự kiện"
                    : "Buổi";

                string sessionText = $"{sessionType} thứ {session.SessionNo} của yêu cầu {session.Request.RequestCode}";
                // ===== CASE 1: RE-ASSIGN → gửi luôn =====
                if (shouldNotifyReAssignmentDone || shouldNotifyManager)
                {
                    await _notificationService.SendPushToMembersAsync(
                        managerIds,
                        "ASSIGNMENT",
                        "Phân công đã được cập nhật",
                         $"{sessionText} vừa được cập nhật phân công. Bạn hãy vào phê duyệt nhé!"
                    );
                }
                if (isNotifyAssignmentComplete)
                {
                    await _notificationService.SendPushToMembersAsync(
                        managerIds,
                        "ASSIGNMENT",
                        "Hoàn tất phân công",
                        $"Tất cả các {sessionType.ToLower()} trong yêu cầu {session.Request.RequestCode} đã được phân công. Bạn hãy vào phê duyệt nhé!"
                    );

                }
            }

            return _mapper.Map<IReadOnlyList<AssignmentBM>>(updatedList);
        }

        public async Task<IReadOnlyList<SuggestedStaffBM>?> SuggestStaffAsync(
            long assignmentId,
            long currentMemberId)
        {
            if (assignmentId <= 0)
                throw new ArgumentException("Mã phân công không hợp lệ.");

            var assignment = await UnitOfWork.AssignmentRepository.GetByIdForStaffSuggestionAsync(assignmentId);
            if (assignment == null)
                throw new NotFoundException("Phân công này không tồn tại trong hệ thống.");


            if (assignment.Session == null)
                throw new ArgumentException("Phân công này chưa có buổi hợp lệ.");

            var currentMember = await UnitOfWork.MemberRepository.GetByIdAsync(currentMemberId);
            if (currentMember?.User == null)
                throw new UnauthorizedAccessException("Bạn không có quyền xem gợi ý cho phân công này.");

            var isManager = currentMember.User.RoleId == (long)StaffRole.Manager;
            var isTeamLeader = currentMember.User.RoleId == (long)StaffRole.TeamLeader;

            if (!isManager && !isTeamLeader)
                throw new UnauthorizedAccessException("Bạn không có quyền xem gợi ý cho phân công này.");

            if (isManager)
            {
                if (!string.Equals(assignment.StaffRole, StaffRole.Teacher.ToString(), StringComparison.OrdinalIgnoreCase))
                    throw new UnauthorizedAccessException("Quản lý chỉ được xem gợi ý cho phân công giảng viên.");
            }

            if (isTeamLeader)
            {
                // Team Leader chỉ được xem gợi ý cho TA + chỉ được xem assignment do chính mình tạo/giao
                if (!string.Equals(assignment.StaffRole, StaffRole.Ta.ToString(), StringComparison.OrdinalIgnoreCase))
                    throw new UnauthorizedAccessException("Trưởng nhóm chỉ được xem gợi ý cho phân công sinh viên.");

                if (assignment.AssignedByMemberId != currentMemberId)
                    throw new UnauthorizedAccessException("Bạn không có quyền xem gợi ý cho phân công này.");
            }

            var targetRoleId = MapAssignmentStaffRoleToRoleId(assignment.StaffRole);
            var requiredSkillIds = ExtractSessionSkillIds(assignment.Session);

            List<Member> candidates;
            if (isManager)
            {
                // Manager xem suggest cho Teacher: lấy toàn bộ teacher (active) kèm skills
                var teachers = await UnitOfWork.MemberRepository.GetMembersWithSkillsByRoleAsync(targetRoleId);
                candidates = teachers?.ToList() ?? new List<Member>();
            }
            else
            {
                // Team Leader: suggest trong team của mình
                var leader = assignment.AssignedByMember;
                if (leader?.TeamId == null)
                    throw new ArgumentException("Trưởng nhóm chưa thuộc nhóm nào.");

                var teamMembers = await UnitOfWork.MemberRepository
                    .GetTeamMembersWithSkillsAsync(leader.TeamId.Value, targetRoleId);

                candidates = teamMembers?.ToList() ?? new List<Member>();

                // Thêm team leader vào danh sách gợi ý (TL có role = TeamLeader nên query theo role TA sẽ không trả về họ)
                if (leader != null && leader.MemberId > 0 &&
                    !candidates.Any(m => m.MemberId == leader.MemberId))
                {
                    candidates.Add(leader);
                }
            }

            if (candidates.Count == 0)
                return Array.Empty<SuggestedStaffBM>();

            var candidateMemberIds = candidates.Select(m => m.MemberId).ToList();

            // Không suggest member đã có assignment trong chính session hiện tại
            // (đảm bảo 1 member chỉ thuộc 1 assignment trong cùng 1 session, kể cả TeamLeader có thể dạy Teacher/Ta)
            var existingInCurrentSession = await UnitOfWork.AssignmentRepository
                .GetAssignmentsForMembersInSessionAsync(
                    assignment.SessionId,
                    candidateMemberIds);
            var blockedMemberIds = existingInCurrentSession
                .Select(a => a.StaffMemberId!.Value)
                .ToHashSet();

            var windowCenter = assignment.Session.StartAt;
            var windowStart = windowCenter.AddDays(-15);
            var windowEnd = windowCenter.AddDays(15);
            var nearbyAssignments = await UnitOfWork.AssignmentRepository
                .GetAssignmentsForMembersWithinWindowAsync(
                    candidateMemberIds,
                    windowStart,
                    windowEnd,
                    assignment.SessionId);

            var workloadByMemberId = nearbyAssignments
                .GroupBy(a => a.StaffMemberId!.Value)
                .ToDictionary(g => g.Key, g => g.Count());

            var availableMembers = candidates
                .Where(member =>
                    !blockedMemberIds.Contains(member.MemberId) &&
                    !HasScheduleConflict(member.MemberId, assignment.Session, nearbyAssignments))
                .Select(member =>
                {
                    var item = _mapper.Map<SuggestedStaffBM>(member);
                    item.SkillMatchCount = CountMatchedSkills(member, requiredSkillIds);
                    item.AssignmentCountIn30Days = workloadByMemberId.TryGetValue(member.MemberId, out var load)
                        ? load
                        : 0;
                    return item;
                })
                .OrderByDescending(x => x.SkillMatchCount)
                .ThenBy(x => x.AssignmentCountIn30Days)
                .ThenBy(x => x.FullName)
                .ThenBy(x => x.MemberId)
                .ToList();

            return availableMembers;
        }
        public async Task<IReadOnlyList<AssignmentBM>> ApproveAssignmentsAsync(
                  IReadOnlyList<long> assignmentIds,
                  long approvedByMemberId)
        {
            if (assignmentIds == null || !assignmentIds.Any())
                throw new ArgumentException("Danh sách phân công không được để trống.");
            if (assignmentIds.Count != assignmentIds.Distinct().Count())
            {
                throw new ArgumentException("Danh sách phân công chứa các mã trùng nhau.");
            }

            var distinctIds = assignmentIds.Distinct().ToList();
            var repo = UnitOfWork.AssignmentRepository;
            var attendanceRepo = UnitOfWork.AttendanceRepository;
            var now = VietnamTimeHelper.Now();
            var updated = new List<Assignment>();
            await using var transaction =
               await UnitOfWork.BeginTransactionAsync();
            try
            {
                // Kiểm tra tất cả assignmentId truyền vào có cùng thuộc 1 session không
                long? commonSessionId = null;
                if (assignmentIds.Any(x => x <= 0))
                    throw new ArgumentException("Có mã phân công không hợp lệ.");
                foreach (var id in distinctIds)
                {
                    var a = await repo.GetByIdAsync(id);
                    if (a == null)
                        throw new NotFoundException("Có phân công không tồn tại.");
                    if (commonSessionId == null)
                        commonSessionId = a.SessionId;
                    else if (a.SessionId != commonSessionId.Value)
                        throw new ArgumentException("Các phân công phải thuộc cùng một buổi. Không thể phê duyệt.");
                }

                foreach (var id in distinctIds)
                {
                    var assignment = await repo.GetByIdWithDetailsAsync(id);
                    if (assignment == null)
                        throw new NotFoundException($"Có phân công không tồn tại.");

                    // Không duyệt nếu chưa có StaffMemberId
                    if (!assignment.StaffMemberId.HasValue)
                    {
                        continue;
                    }

                    // Kiểm tra trùng lịch với các assignment khác của cùng staff
                    await EnsureNoScheduleConflictAsync(assignment.StaffMemberId.Value, assignment.SessionId);

                    // Bỏ qua nếu đã Approved hoặc Cancelled, Rejected
                    if (assignment.Status == (short)AssignmentStatus.Approved ||
                        assignment.Status == (short)AssignmentStatus.Rejected ||
                        assignment.Status == (short)AssignmentStatus.Cancelled)
                    {
                        continue;
                    }

                    assignment.Status = (short)AssignmentStatus.Approved;
                    assignment.ApprovedByMemberId = approvedByMemberId;
                    assignment.ApprovedAt = now;
                    repo.Update(assignment);
                    updated.Add(assignment);

                    var requestStatus = assignment.Session?.Request?.Status;

                    if (assignment.StaffMemberId.HasValue &&
                        requestStatus == (short)RequestStatus.Published)
                    {
                        string requestCode = assignment.Session?.Request?.RequestCode ?? "N/A";

                        string sessionType = assignment.Session?.SubjectSessionId.HasValue == true
                            ? "buổi học"
                            : assignment.Session?.EventSessionId.HasValue == true
                                ? "buổi sự kiện"
                                : "buổi";

                        string sessionText = $"{sessionType} thứ {assignment.Session.SessionNo} của yêu cầu {requestCode}";

                        await _notificationService.SendPushToMembersAsync(
                            memberIds: new List<long> { assignment.StaffMemberId.Value },
                            type: "ASSIGNMENT",
                            title: "Bạn có lịch dạy mới",
                            message:
                                $"Bạn đã được phân công {sessionText}. Vui lòng kiểm tra lịch và báo bận trước 2 ngày diễn ra!."
                        );
                    }

                    var manager = await UnitOfWork.MemberRepository.GetByIdAsync(approvedByMemberId);
                    await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                        manager.UserId ?? throw new NotFoundException("UserId không tồn tại."),
                        (short)AuditEntityType.Assignment,
                        "APPROVE_ASSIGNMENT",
                        $"Manager {manager.FullName} đã phê duyệt phân công {assignment.StaffMember.FullName}(MemberId: {assignment.StaffMemberId}) dạy buổi {assignment.Session.SessionNo} - {assignment.Session.Request.RequestCode}",
                        assignment.AssignmentId
                    );

                    // Tạo attendance cho staff của assignment sau khi duyệt
                    // Hướng 2: Upsert - chỉ INSERT nếu chưa có (tránh duplicate key)
                    // Chỉ áp dụng cho Teacher (TA không thay đổi logic)
                    if (assignment.StaffMemberId.HasValue)
                    {
                        bool isTeacher = Enum.TryParse<StaffRole>(assignment.StaffRole, ignoreCase: true, out var asmRole)
                                         && asmRole == StaffRole.Teacher;

                        bool alreadyExists = await attendanceRepo.HasAttendanceForMemberInSessionAsync(
                            assignment.SessionId, assignment.StaffMemberId.Value);

                        if (!alreadyExists)
                        {
                            // Xác định AttendanceByMemberId:
                            // - Nếu là Teacher: lấy Team Leader của team đầu tiên trong session
                            // - Nếu là TA: dùng AssignedByMemberId (Team Leader đã assign)
                            long? attendanceByMemberId = assignment.AssignedByMemberId;

                            if (isTeacher)
                            {
                                // Lấy Team Leader của team đầu tiên tham gia session này
                                var teamSessions = await UnitOfWork.TeamSessionRepository
                                    .GetBySessionAsync(assignment.SessionId);
                                
                                var firstTeamLeaderId = teamSessions
                                    .Select(ts => ts.Team?.LeaderMemberId)
                                    .FirstOrDefault(lid => lid.HasValue);

                                if (firstTeamLeaderId.HasValue)
                                {
                                    // Có team → gán Team Leader điểm danh
                                    attendanceByMemberId = firstTeamLeaderId.Value;
                                }
                                else
                                {
                                    // Không có team → check giảng viên có User không
                                    var staffMember = await UnitOfWork.MemberRepository
                                        .GetByIdAsync(assignment.StaffMemberId.Value);

                                    if (staffMember?.UserId != null)
                                    {
                                        // Giảng viên có User → tự điểm danh
                                        attendanceByMemberId = assignment.StaffMemberId.Value;
                                    }
                                    // Giảng viên không có User → giữ nguyên AssignedByMemberId (Manager)
                                }
                            }

                            var attendance = new Attendance
                            {
                                MemberId = assignment.StaffMemberId.Value,
                                SessionId = assignment.SessionId,
                                CheckinAt = null,
                                CheckoutAt = null,
                                AttendanceByMemberId = attendanceByMemberId,
                                Note = null
                            };
                            await attendanceRepo.AddAsync(attendance);
                        }
                        // Nếu đã tồn tại (isTeacher đổi lại người cũ): bỏ qua, không INSERT thêm
                    }
                }

                if (updated.Count == 0)
                    return Array.Empty<AssignmentBM>();

                // Nếu tất cả assignment của session đó đều có status APPROVED (2) thì chuyển session sang ASSIGNED (6)
                if (commonSessionId.HasValue)
                {
                    var allInSession = await repo.GetBySessionIdAsync(commonSessionId.Value);
                    var sessionForCheck = await UnitOfWork.SessionRepository.GetByIdAsync(commonSessionId.Value, trackChanges: true);

                    // Phân loại assignments theo StaffRole
                    var teacherAsmsInSession = allInSession
                        .Where(a => string.Equals(a.StaffRole, StaffRole.Teacher.ToString(), StringComparison.OrdinalIgnoreCase))
                        .ToList();
                    var taAsmsInSession = allInSession
                        .Where(a => string.Equals(a.StaffRole, StaffRole.Ta.ToString(), StringComparison.OrdinalIgnoreCase))
                        .ToList();

                    // Check Teachers đã Approved hết chưa (nếu session cần Teachers)
                    bool teachersApproved = true;
                    if ((sessionForCheck?.TeachersRequired ?? 0) > 0)
                    {
                        teachersApproved = teacherAsmsInSession.Any() &&
                            teacherAsmsInSession.All(a => a.Status == (short)AssignmentStatus.Approved);
                    }

                    // Check TAs đã Approved hết chưa (nếu session cần TAs)
                    bool tasApproved = true;
                    if ((sessionForCheck?.TasRequired ?? 0) > 0)
                    {
                        // Phải có TA assignments được tạo VÀ tất cả đã Approved
                        tasApproved = taAsmsInSession.Any() &&
                            taAsmsInSession.All(a => a.Status == (short)AssignmentStatus.Approved);
                    }

                    var allApproved = allInSession.Count > 0 && teachersApproved && tasApproved;
                    if (allApproved)
                    {
                        var sessionEntity = sessionForCheck;
                        if (sessionEntity != null)
                        {

                            // ===== LẤY REQUEST 1 LẦN DUY NHẤT =====
                            var request = await UnitOfWork.RequestRepository.GetByIdAsync(sessionEntity.RequestId, trackChanges: true);
                            var wasAssigned = sessionEntity.Status == (short)SessionStatus.Assigned;
                            if (!wasAssigned)
                            {
                                sessionEntity.Status = (short)SessionStatus.Assigned;
                                sessionEntity.UpdatedAt = now;
                                UnitOfWork.SessionRepository.Update(sessionEntity);

                                await UnitOfWork.SaveChangesAsync();

                                // ===== NOTIFY TL (ANTI-SPAM SAFE) =====
                                try
                                {
                                    var assignedByIds = allInSession
                                        .Where(a => a.AssignedByMemberId.HasValue)
                                        .Select(a => a.AssignedByMemberId.Value)
                                        .Distinct()
                                        // Loại bỏ Manager (người approve) để tránh tự gửi notification cho chính mình
                                        .Where(id => id != approvedByMemberId)
                                        .ToList();

                                    if (assignedByIds.Any())
                                    {
                                        await _notificationService.SendPushToMembersAsync(
                                            memberIds: assignedByIds,
                                            type: "ASSIGNMENT",
                                            title: "Phân công đã được duyệt hoàn tất",
                                            message:
                                                $"Buổi {sessionEntity.SessionNo} - {request?.RequestCode} đã được duyệt đầy đủ giảng viên!."
                                        );
                                    }
                                }
                                catch { }
                            }

                            //sessionEntity.Status = (short)SessionStatus.Assigned;
                            //sessionEntity.UpdatedAt = now;
                            //UnitOfWork.SessionRepository.Update(sessionEntity);

                            //// Lưu thay đổi của session trước khi kiểm tra các session khác của request
                            //await UnitOfWork.SaveChangesAsync();

                            // ===== NOTIFICATION: SESSION ASSIGNED =====
                            try
                            {
                                var notifyIds = new HashSet<long>();

                                if (request?.ProgramCoordinatorId != null)
                                    notifyIds.Add(request.ProgramCoordinatorId.Value);

                                // xác định loại buổi
                                string sessionType = sessionEntity.SubjectSessionId.HasValue
                                    ? "Buổi học"
                                    : sessionEntity.EventSessionId.HasValue
                                        ? "Buổi sự kiện"
                                        : "Buổi";

                                // title
                                string title = $"{sessionType} đã hoàn tất phân công";

                                // message
                                string message =
                                    $"{sessionType} thứ {sessionEntity.SessionNo} (yêu cầu {request?.RequestCode ?? "N/A"}) đã hoàn tất phân công giảng viên. " +
                                    $"Vui lòng kiểm tra thông tin.";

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
                            catch
                            {
                                throw;
                            }


                            // Khi tất cả session của request đều ở trạng thái ASSIGNED (6) hoặc CANCELLED (7)
                            // và có ít nhất một session ASSIGNED (6), thì chuyển request sang PUBLISHED (5)

                            if (request != null && request.Status == (short)RequestStatus.Assigning)
                            {
                                var sessionsOfRequest = await UnitOfWork.SessionRepository
                                    .GetAllAsync(s => s.RequestId == sessionEntity.RequestId);

                                var anyAssigned = sessionsOfRequest.Any(s =>
                                    s.Status == (short)SessionStatus.Assigned);

                                var allAssignedOrCancelled = sessionsOfRequest.Count > 0 && sessionsOfRequest.All(s =>
                                    s.Status == (short)SessionStatus.Assigned ||
                                    s.Status == (short)SessionStatus.Cancelled);

                                if (anyAssigned && allAssignedOrCancelled)
                                {
                                    request.Status = (short)RequestStatus.Published;
                                    request.UpdatedAt = now;
                                    UnitOfWork.RequestRepository.Update(request);
                                    await UnitOfWork.SaveChangesAsync();

                                    // ===== NOTIFICATION: REQUEST PUBLISHED =====
                                    try
                                    {
                                        // ===== NOTIFY ALL STAFF IN THIS REQUEST =====
                                        var sessions = await UnitOfWork.SessionRepository
                                            .GetAllAsync(s => s.RequestId == request.RequestId);

                                        var sessionIds = sessions.Select(s => s.SessionId).ToList();

                                        var assignments = await UnitOfWork.AssignmentRepository
                                            .GetAllAsync(a => sessionIds.Contains(a.SessionId)
                                                           && a.Status == (short)AssignmentStatus.Approved
                                                           && a.StaffMemberId.HasValue);

                                        var staffIds = assignments
                                            .Select(a => a.StaffMemberId.Value)
                                            .Distinct()
                                            .ToList();
                                        var managers = await UnitOfWork.MemberRepository.GetMembersByRoleAsync((short)StaffRole.Manager);

                                        var managerIds = managers.Select(m => m.MemberId).ToList();
                                        if (staffIds.Any())
                                        {
                                            await _notificationService.SendPushToMembersAsync(
                                                memberIds: staffIds,
                                                type: "ASSIGNMENT",
                                                title: "Bạn có lịch phân công mới",
                                                message: $"Bạn có lịch phân công mới từ yêu cầu {request.RequestCode}. Vui lòng kiểm tra và báo bận trước 2 ngày diễn ra!"
                                            );
                                        }

                                        if (request.ProgramCoordinatorId.HasValue)
                                        {
                                            await _notificationService.SendPushToMembersAsync(
                                                memberIds: new List<long> { request.ProgramCoordinatorId.Value },
                                                type: "REQUEST",
                                                title: "Yêu cầu đã sẵn sàng",
                                                message:
                                                    $"Yêu cầu ({request.RequestCode}) đã được phân công đầy đủ và sẵn sàng triển khai!."
                                            );
                                        }
                                        if (managerIds.Any())
                                        {
                                            await _notificationService.SendPushToMembersAsync(
                                                memberIds: managerIds,
                                                type: "REQUEST",
                                                title: "Yêu cầu đã sẵn sàng",
                                                message:
                                                    $"Yêu cầu ({request.RequestCode}) đã được phân công đầy đủ và sẵn sàng triển khai!."
                                            );
                                        }
                                    }
                                    catch (Exception ex)
                                    {
                                        // log nếu cần
                                    }
                                }
                            }
                        }
                    }
                }
                await UnitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();

            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }

            // Nếu không rơi vào case cập nhật session/request ở trên thì vẫn cần lưu các thay đổi assignment
            return _mapper.Map<IReadOnlyList<AssignmentBM>>(updated);
        }


        public async Task<AssignmentBM> RejectAssignmentAsync(
            long assignmentId,
            string reason, long approvedByMemberId)
        {
            if (assignmentId <= 0)
                throw new ArgumentException("Mã phân công không hợp lệ");

            var repo = UnitOfWork.AssignmentRepository;
            var assignment = await repo.GetByIdWithDetailsAsync(assignmentId);
            if (assignment == null)
                throw new NotFoundException("Phân công không tồn tại.");
            if (string.IsNullOrWhiteSpace(reason))
                throw new ArgumentException("Lý do từ chối là bắt buộc và không được để trống");
            if (reason.Length > 255)
                throw new ArgumentException("Lý do từ chối vượt quá ký tự cho phép (255 ký tự)");


            if (!assignment.StaffMemberId.HasValue)
                throw new ArgumentException("Phân công chưa được gán nhân sự, không thể từ chối.");

            if (assignment.Status != (short)AssignmentStatus.Pending)
                throw new ArgumentException("Chỉ được từ chối phân công đang ở trạng thái Chờ phân công.");

            assignment.Status = (short)AssignmentStatus.Rejected;
            var trimmedReason = reason.Trim();

            // Đếm số lần "Từ chối lần n:" hiện tại để set n tiếp theo
            var currentReasons = (assignment.Reason ?? string.Empty)
                .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToList();

            var rejectLinesCount = currentReasons
                .Count(line => line.StartsWith("Từ chối lần ", StringComparison.OrdinalIgnoreCase));

            var nextIndex = rejectLinesCount + 1;
            var newLine = $"Từ chối lần {nextIndex}: {trimmedReason}";

            if (currentReasons.Count == 0)
            {
                assignment.Reason = newLine;
            }
            else
            {
                currentReasons.Add(newLine);
                assignment.Reason = string.Join('\n', currentReasons);
            }
            repo.Update(assignment);


            // Nếu session của assignment đang ở trạng thái ASSIGNING (4)
            // thì chuyển sang ASSIGNMENT_REJECTED (5)
            var session = await UnitOfWork.SessionRepository.GetByIdAsync(assignment.SessionId, trackChanges: true);
            if (session != null && session.Status == (short)SessionStatus.Assigning)
            {
                session.Status = (short)SessionStatus.AssignmentRejected;
                UnitOfWork.SessionRepository.Update(session);
            }

            var manager = await UnitOfWork.MemberRepository.GetByIdAsync(approvedByMemberId);
            await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                manager.UserId ?? throw new NotFoundException("UserId không tồn tại."),
                (short)AuditEntityType.Assignment,
                "REJECT_ASSIGNMENT",
                $"Quản lý {manager.FullName} đã từ chối phân công lần {nextIndex} cho {assignment.StaffMember.FullName} (MemberId: {assignment.StaffMemberId}) " +
                $"dạy buổi {assignment.Session.SessionNo} - {assignment.Session.Request.RequestCode}. Lý do: {trimmedReason}",
                assignment.AssignmentId
            );
            await UnitOfWork.SaveChangesAsync();

            // Gửi notification cho người đã assign
            if (assignment.AssignedByMemberId.HasValue)
            {
                string requestCode = assignment.Session?.Request?.RequestCode ?? "N/A";

                string sessionType = assignment.Session?.SubjectSessionId.HasValue == true
                    ? "buổi học"
                    : assignment.Session?.EventSessionId.HasValue == true
                        ? "buổi sự kiện"
                        : "buổi";

                string sessionText = $"{sessionType} thứ {assignment.Session.SessionNo} của yêu cầu {requestCode}";

                await _notificationService.SendPushToMembersAsync(
                    memberIds: new List<long> { assignment.AssignedByMemberId.Value },
                    type: "ASSIGNMENT",
                    title: "Phân công bị từ chối",
                    message: $"Phân công lần {nextIndex} của {assignment.StaffMember.FullName} cho {sessionText} đã bị từ chối bởi Quản lý {manager.FullName}. Lý do: {trimmedReason}"
                    );
            }

            return _mapper.Map<AssignmentBM>(assignment);
        }

        public async Task<AssignmentBM> MarkBusyAsync(
            long assignmentId,
            long staffMemberId,
            string reason)
        {
            var now = VietnamTimeHelper.Now();


            if (assignmentId <= 0)
                throw new ArgumentException("Mã phân công không hợp lệ");
            var repo = UnitOfWork.AssignmentRepository;
            var assignment = await repo.GetByIdAsync(assignmentId, trackChanges: true);
            if (assignment == null)
                throw new NotFoundException("Phân công không tồn tại.");
            if (string.IsNullOrWhiteSpace(reason))
                throw new ArgumentException("Lý do báo hủy là bắt buộc và không được để trống");
            if (reason.Length > 255)
                throw new ArgumentException("Lý do báo hủy vượt quá ký tự cho phép (255 ký tự)");

            if (!assignment.StaffMemberId.HasValue)
                throw new ArgumentException("Phân công chưa được gán nhân sự, không thể từ chối.");

            if (assignment.StaffMemberId.Value != staffMemberId)
                throw new UnauthorizedAccessException("Bạn không phải người được phân ở phân công này.");

            if (assignment.Status != (short)AssignmentStatus.Approved)
                throw new ArgumentException("Chỉ được báo hủy phân công đang ở trạng thái Đã duyệt.");

            // Chỉ cho phép báo bận trước khi session bắt đầu 2 ngày
            var session = await UnitOfWork.SessionRepository.GetByIdAsync(assignment.SessionId);
            if (session == null)
                throw new ArgumentException("Buổi diễn ra với phân công này không tồn tại.");

            var busyDeadline = session.StartAt.AddDays(-2);
            if (now >= busyDeadline)
                throw new ArgumentException("Chỉ được báo hủy trước khi bắt đầu diễn ra ít nhất 2 ngày.");
            await using var transaction =
                await UnitOfWork.BeginTransactionAsync();

            try
            {
                assignment.Status = (short)AssignmentStatus.Cancelled;

                var busyLine = $"Báo bận: {reason.Trim()}";
                if (string.IsNullOrWhiteSpace(assignment.Reason))
                {
                    assignment.Reason = busyLine;
                }
                else
                {
                    assignment.Reason = $"{assignment.Reason}\n{busyLine}";
                }
                repo.Update(assignment);

                // Xóa attendance hiện tại của member này ở session của assignment
                if (assignment.StaffMemberId.HasValue)
                {
                    await UnitOfWork.AttendanceRepository.DeleteByMemberAndSessionAsync(
                        assignment.StaffMemberId.Value,
                        assignment.SessionId);
                }

                // Tạo một assignment mới thay thế trong cùng session,
                // giữ nguyên staff_role và assigned_by_member_id nhưng chưa gán staff_member_id
                var replacementAssignment = new Assignment
                {
                    SessionId = assignment.SessionId,
                    StaffMemberId = null,
                    StaffRole = assignment.StaffRole,
                    Status = (short)AssignmentStatus.Pending,
                    AssignedByMemberId = assignment.AssignedByMemberId,
                    AssignedAt = null,
                    Reason = null,
                    ApprovedAt = null,
                    ApprovedByMemberId = null
                };

                await repo.AddAsync(replacementAssignment);

                await UnitOfWork.SaveChangesAsync();

                var staff = await UnitOfWork.MemberRepository.GetByIdAsync(staffMemberId);

                await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                    staff.UserId ?? throw new NotFoundException("UserId không tồn tại."),
                    (short)AuditEntityType.Assignment,
                    "CANCEL_ASSIGNMENT",
                    $"{staff.FullName} (MemberId: {staffMemberId}) đã báo bận assignment " +
                    $"dạy buổi {session.SessionNo} - {session.Request.RequestCode}. Lý do: {reason.Trim()}",
                    assignment.AssignmentId
                );

                await UnitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();

                // Noti
                string requestCode = session.Request?.RequestCode ?? "N/A";

                string sessionType = session.SubjectSessionId.HasValue
                    ? "buổi học"
                    : session.EventSessionId.HasValue
                        ? "buổi sự kiện"
                        : "buổi";

                string sessionText = $"{sessionType} thứ {session.SessionNo} của yêu cầu {requestCode}";

                await _notificationService.SendPushToMembersAsync(
                    memberIds: new List<long> { assignment.AssignedByMemberId.Value },
                    type: "ASSIGNMENT",
                    title: "Nhân sự báo bận",
                    message:
                        $"Nhân sự {staff.FullName} đã báo bận cho {sessionText}. Lý do: {reason.Trim()}. Vui lòng kiểm tra và sắp xếp nhân sự thay thế."
                );

                return _mapper.Map<AssignmentBM>(assignment);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        private static long MapAssignmentStaffRoleToRoleId(string staffRole)
        {
            if (!Enum.TryParse<StaffRole>(staffRole, true, out var parsedRole))
                throw new ArgumentException("Vai trò của phân công không hợp lệ.");

            return parsedRole switch
            {
                StaffRole.Teacher => (long)StaffRole.Teacher,
                StaffRole.Ta => (long)StaffRole.Ta,
                _ => throw new ArgumentException("Chỉ hỗ trợ gợi ý cho phân công với vai trò giảng viên và sinh viên")
            };
        }

        private static HashSet<long> ExtractSessionSkillIds(Session session)
        {
            if (session.EventSession != null)
            {
                return session.EventSession.EventSessionSkills?
                    .Where(ess => ess.IsActive)
                    .Select(ess => ess.SkillId)
                    .ToHashSet() ?? new HashSet<long>();
            }

            if (session.SubjectSession?.Subject != null)
            {
                return session.SubjectSession.Subject.SubjectSkills?
                    .Where(ss => ss.IsActive)
                    .Select(ss => ss.SkillId)
                    .ToHashSet() ?? new HashSet<long>();
            }

            return new HashSet<long>();
        }

        private static int CountMatchedSkills(Member member, HashSet<long> requiredSkillIds)
        {
            if (requiredSkillIds.Count == 0)
                return 0;

            return member.MemberSkills?
                .Where(ms => ms.IsActive && requiredSkillIds.Contains(ms.SkillId))
                .Select(ms => ms.SkillId)
                .Distinct()
                .Count() ?? 0;
        }

        private static bool HasScheduleConflict(
            long memberId,
            Session currentSession,
            IReadOnlyList<Assignment> nearbyAssignments)
        {
            return nearbyAssignments.Any(a =>
                a.StaffMemberId == memberId &&
                a.Session != null &&
                a.Session.StartAt < currentSession.EndAt &&
                a.Session.EndAt > currentSession.StartAt);
        }

        private async Task EnsureNoScheduleConflictAsync(long staffMemberId, long sessionId)
        {
            var session = await UnitOfWork.SessionRepository.GetByIdAsync(sessionId);
            if (session == null)
                return;

            var repo = UnitOfWork.AssignmentRepository;

            var conflict = await repo.GetFirstTimeConflictAsync(
                staffMemberId,
                sessionId,
                session.StartAt,
                session.EndAt);

            if (conflict != null)
            {
                // Chỉ cần lấy thêm thông tin khi xảy ra lỗi (để message chi tiết hơn)
                var staff = await UnitOfWork.MemberRepository.GetByIdAsync(staffMemberId);
                var staffFullName = staff?.FullName ?? staffMemberId.ToString();

                var conflictSession = await UnitOfWork.SessionRepository.GetByIdAsync(conflict.SessionId);
                var conflictSessionNo = conflictSession?.SessionNo ?? conflict.Session?.SessionNo ?? 0;
                var requestCode = conflictSession?.Request?.RequestCode ?? string.Empty;

                throw new ArgumentException(
                    $"Thành viên {staffFullName} đã được phân công trùng thời gian tại buổi thứ {conflictSessionNo} của yêu cầu {requestCode}.");
            }
        }
    }
}
