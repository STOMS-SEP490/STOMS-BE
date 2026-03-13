using AutoMapper;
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

        public AssignmentService(IUnitOfWork unitOfWork, IMapper mapper) : base(unitOfWork, mapper)
        {
            _mapper = mapper;
        }

        protected override IEntityRepository<Assignment> GetRepository() => UnitOfWork.AssignmentRepository;

        public async Task<IReadOnlyList<AssignmentBM>> AssignMembersAsync(
            long sessionId,
            IReadOnlyList<AssignMemberItemBM> items,
            long currentMemberId)
        {
            if (items == null || !items.Any())
                throw new ArgumentException("Danh sách phân công không được để trống.");

            var session = await UnitOfWork.SessionRepository.GetByIdAsync(sessionId);
            if (session == null)
                throw new ArgumentException($"Session với Id {sessionId} không tồn tại.");

            var allowedStatuses = new[] { (short)SessionStatus.Approved, (short)SessionStatus.Assigning };
            if (!allowedStatuses.Contains(session.Status))
                throw new ArgumentException("Chỉ có thể phân công khi Session ở trạng thái Approved hoặc Assigning.");

            var now = VietnamTimeHelper.Now();
            var assignmentRepo = UnitOfWork.AssignmentRepository;
            var updatedList = new List<Assignment>();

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
                    throw new ArgumentException($"Assignment với Id {item.AssignmentId} không tồn tại.");

                if (assignment.SessionId != sessionId)
                    throw new ArgumentException($"Assignment {item.AssignmentId} không thuộc Session {sessionId}.");

                if (assignment.AssignedByMemberId != currentMemberId)
                    throw new ArgumentException($"Chỉ được phân công các assignment thuộc team của bạn (Assignment {item.AssignmentId}).");

                var member = await UnitOfWork.MemberRepository.GetByIdAsync(item.StaffMemberId);
                if (member == null)
                    throw new ArgumentException($"Member với Id {item.StaffMemberId} không tồn tại.");

                // Không cho phép cùng một session có nhiều assignment gán cùng một StaffMemberId
                if (usedStaffIds.Contains(item.StaffMemberId))
                    throw new ArgumentException($"Member với Id {item.StaffMemberId} đã được phân công trong session {sessionId}.");
                usedStaffIds.Add(item.StaffMemberId);

                assignment.StaffMemberId = item.StaffMemberId;
                assignment.AssignedAt = now;
                assignmentRepo.Update(assignment);
                updatedList.Add(assignment);
            }

            await UnitOfWork.SaveChangesAsync();

            // Sau khi lưu, kiểm tra tất cả assignment của session đã được gán StaffMemberId chưa
            var anyUnassigned = allAssignments.Any(a => a.StaffMemberId == null);
            if (!anyUnassigned)
            {
                var sessionEntity = await UnitOfWork.SessionRepository.GetByIdAsync(sessionId, trackChanges: true);
                if (sessionEntity != null)
                {
                    sessionEntity.Status = (short)SessionStatus.Assigning;
                    sessionEntity.UpdatedAt = now;
                    UnitOfWork.SessionRepository.Update(sessionEntity);

                    // Nếu tất cả session của request đều đang ở trạng thái ASSIGNING (4)
                    // và request đang ở trạng thái APPROVED (3) thì chuyển request sang ASSIGNING (4)
                    var request = await UnitOfWork.RequestRepository.GetByIdAsync(sessionEntity.RequestId, trackChanges: true);
                    if (request != null && request.Status == (short)RequestStatus.Approved)
                    {
                        var allSessionsAssigning = await UnitOfWork.SessionRepository
                            .AreAllSessionsAssigningForRequestAsync(
                                sessionEntity.RequestId,
                                (short)SessionStatus.Assigning);

                        if (allSessionsAssigning)
                        {
                            request.Status = (short)RequestStatus.Assigning;
                            request.UpdatedAt = now;
                            UnitOfWork.RequestRepository.Update(request);
                        }
                    }

                    await UnitOfWork.SaveChangesAsync();
                }
            }

            return _mapper.Map<IReadOnlyList<AssignmentBM>>(updatedList);
        }

        public async Task<IReadOnlyList<SuggestedStaffBM>?> SuggestStaffAsync(
            long assignmentId,
            long currentMemberId)
        {
            var assignment = await UnitOfWork.AssignmentRepository.GetByIdForStaffSuggestionAsync(assignmentId);
            if (assignment == null)
                return null;

            if (assignment.AssignedByMemberId != currentMemberId)
                throw new UnauthorizedAccessException("Bạn không có quyền xem gợi ý cho assignment này.");

            if (assignment.Session == null)
                throw new ArgumentException("Assignment chưa có session hợp lệ.");

            var leader = assignment.AssignedByMember;
            if (leader?.TeamId == null)
                throw new ArgumentException("Team leader chưa thuộc team nào.");

            var targetRoleId = MapAssignmentStaffRoleToRoleId(assignment.StaffRole);
            var requiredSkillIds = ExtractSessionSkillIds(assignment.Session);
            var candidateMembers = await UnitOfWork.MemberRepository
                .GetTeamMembersWithSkillsAsync(leader.TeamId.Value, targetRoleId);

            if (candidateMembers == null || candidateMembers.Count == 0)
                return Array.Empty<SuggestedStaffBM>();

            var candidateMemberIds = candidateMembers.Select(m => m.MemberId).ToList();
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

            var availableMembers = candidateMembers
                .Where(member => !HasScheduleConflict(member.MemberId, assignment.Session, nearbyAssignments))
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
                throw new ArgumentException("Danh sách assignmentId không được để trống.");

            var distinctIds = assignmentIds.Distinct().ToList();
            var repo = UnitOfWork.AssignmentRepository;
            var attendanceRepo = UnitOfWork.AttendanceRepository;
            var now = VietnamTimeHelper.Now();
            var updated = new List<Assignment>();

            foreach (var id in distinctIds)
            {
                var assignment = await repo.GetByIdAsync(id, trackChanges: true);
                if (assignment == null)
                    throw new ArgumentException($"Assignment với Id {id} không tồn tại.");

                // Không duyệt nếu chưa có StaffMemberId
                if (!assignment.StaffMemberId.HasValue)
                {
                    continue;
                }

                // Kiểm tra trùng lịch với các assignment khác của cùng staff
                var session = await UnitOfWork.SessionRepository.GetByIdAsync(assignment.SessionId);
                if (session != null)
                {
                    var conflict = await repo.GetFirstTimeConflictAsync(
                        assignment.StaffMemberId.Value,
                        assignment.SessionId,
                        session.StartAt,
                        session.EndAt);

                    if (conflict != null)
                    {
                        throw new ArgumentException(
                            $"Nhân sự {assignment.StaffMemberId} đã có assignment {conflict.AssignmentId} tại session {conflict.SessionId} trùng thời gian.");
                    }
                }

                // Bỏ qua nếu đã Approved hoặc Cancelled
                if (assignment.Status == (short)AssignmentStatus.Approved ||
                    assignment.Status == (short)AssignmentStatus.Cancelled)
                {
                    continue;
                }

                assignment.Status = (short)AssignmentStatus.Approved;
                assignment.ApprovedByMemberId = approvedByMemberId;
                assignment.ApprovedAt = now;
                repo.Update(assignment);
                updated.Add(assignment);

                // Tạo attendance cho staff của assignment sau khi duyệt
                if (assignment.StaffMemberId.HasValue)
                {
                    var attendance = new Attendance
                    {
                        MemberId = assignment.StaffMemberId.Value,
                        SessionId = assignment.SessionId,
                        CheckinAt = null,
                        CheckoutAt = null,
                        AttendanceByMemberId = assignment.AssignedByMemberId,
                        Note = null
                    };

                    await attendanceRepo.AddAsync(attendance);
                }
            }

            if (updated.Count == 0)
                return Array.Empty<AssignmentBM>();

            await UnitOfWork.SaveChangesAsync();
            return _mapper.Map<IReadOnlyList<AssignmentBM>>(updated);
        }

        public async Task<AssignmentBM> RejectAssignmentAsync(
            long assignmentId,
            string reason)
        {
            if (string.IsNullOrWhiteSpace(reason))
                throw new ArgumentException("Lý do reject không được để trống.");

            var repo = UnitOfWork.AssignmentRepository;
            var assignment = await repo.GetByIdAsync(assignmentId, trackChanges: true);
            if (assignment == null)
                throw new ArgumentException($"Assignment với Id {assignmentId} không tồn tại.");

            if (!assignment.StaffMemberId.HasValue)
                throw new ArgumentException("Assignment chưa được gán nhân sự, không thể reject.");

            if (assignment.Status != (short)AssignmentStatus.Pending)
                throw new ArgumentException("Chỉ được reject assignment đang ở trạng thái Pending.");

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

            await UnitOfWork.SaveChangesAsync();

            return _mapper.Map<AssignmentBM>(assignment);
        }

        public async Task<AssignmentBM> MarkBusyAsync(
            long assignmentId,
            long staffMemberId,
            string reason)
        {
            var now = VietnamTimeHelper.Now();

            if (string.IsNullOrWhiteSpace(reason))
                throw new ArgumentException("Lý do báo bận không được để trống.");

            var repo = UnitOfWork.AssignmentRepository;
            var assignment = await repo.GetByIdAsync(assignmentId, trackChanges: true);
            if (assignment == null)
                throw new ArgumentException($"Assignment với Id {assignmentId} không tồn tại.");

            if (!assignment.StaffMemberId.HasValue)
                throw new ArgumentException("Assignment chưa được gán nhân sự, không thể báo bận.");

            if (assignment.StaffMemberId.Value != staffMemberId)
                throw new UnauthorizedAccessException("Bạn không phải người được phân công assignment này.");

            if (assignment.Status == (short)AssignmentStatus.Cancelled)
                throw new ArgumentException("Assignment đã ở trạng thái Cancelled.");

            // Chỉ cho phép báo bận trước khi session bắt đầu 2 ngày
            var session = await UnitOfWork.SessionRepository.GetByIdAsync(assignment.SessionId);
            if (session == null)
                throw new ArgumentException($"Session với Id {assignment.SessionId} không tồn tại.");

            var busyDeadline = session.StartAt.AddDays(-2);
            if (now >= busyDeadline)
                throw new ArgumentException("Chỉ được báo bận trước khi session bắt đầu ít nhất 2 ngày.");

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

            return _mapper.Map<AssignmentBM>(assignment);
        }

        private static long MapAssignmentStaffRoleToRoleId(string staffRole)
        {
            if (!Enum.TryParse<StaffRole>(staffRole, true, out var parsedRole))
                throw new ArgumentException("StaffRole của assignment không hợp lệ.");

            return parsedRole switch
            {
                StaffRole.Teacher => (long)StaffRole.Teacher,
                StaffRole.Ta => (long)StaffRole.Ta,
                _ => throw new ArgumentException("Chỉ hỗ trợ gợi ý cho assignment role Teacher hoặc Ta.")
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
    }
}
