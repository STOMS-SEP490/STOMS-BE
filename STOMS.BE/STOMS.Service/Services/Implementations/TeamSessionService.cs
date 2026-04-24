using AutoMapper;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;
using STOMS.Repository.UnitOfWork;
using STOMS.Service.BussinessModel;
using STOMS.Service.Common;
using STOMS.Service.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Implementations
{
    public class TeamSessionService : CrudService<TeamSession, TeamSessionBM>, ITeamSessionService
    {
        private readonly IMapper _mapper;
        private readonly INotificationService _notificationService;

        public TeamSessionService(IUnitOfWork unitOfWork, IMapper mapper, INotificationService notificationService)
            : base(unitOfWork, mapper)
        {
            _mapper = mapper;
            _notificationService = notificationService;
        }

        protected override IEntityRepository<TeamSession> GetRepository()
            => UnitOfWork.TeamSessionRepository;

        public async Task<TeamSessionBM> GetByKeyAsync(long teamId, long sessionId, bool includeDetails = true)
        {
            var entity = await UnitOfWork.TeamSessionRepository
                .GetByKeyAsync(teamId, sessionId, includeDetails);

            return _mapper.Map<TeamSessionBM>(entity);
        }

        public async Task<TeamSessionBM> UpdateAsync(long teamId, long sessionId, TeamSessionBM model)
        {
            var existing = await UnitOfWork.TeamSessionRepository
                .GetByKeyAsync(teamId, sessionId, includeDetails: false);

            if (existing == null)
            {
                return default;
            }

            _mapper.Map(model, existing);
            existing.TeamId = teamId;
            existing.SessionId = sessionId;

            await UnitOfWork.SaveChangesAsync();

            return _mapper.Map<TeamSessionBM>(existing);
        }

        public async Task<bool> DeleteAsync(long teamId, long sessionId)
        {
            var existing = await UnitOfWork.TeamSessionRepository
                .GetByKeyAsync(teamId, sessionId, includeDetails: false);

            if (existing == null)
            {
                return false;
            }

            UnitOfWork.TeamSessionRepository.Delete(existing);
            await UnitOfWork.SaveChangesAsync();

            return true;
        }

        public async Task<IReadOnlyList<TeamSessionBM>> BulkCreateAsync(long sessionId, IReadOnlyList<TeamSessionBM> items)
        {
            if (items == null || !items.Any())
                throw new ArgumentException("Danh sách phân công đội không được để trống.");

            if (items.Any(x => x.TeamId <= 0))
                throw new ArgumentException("Mã đội không hợp lệ.");


            // 3. Validate duplicate team trong request
            var duplicateTeamIds = items
                .GroupBy(x => x.TeamId)
                .Where(g => g.Count() > 1)
                .Select(g => g.Key)
                .ToList();

            if (duplicateTeamIds.Any())
                throw new ArgumentException(
                    "Các đội bị phân trùng lặp với nhau trong một buổi");
            // 4. Validate Team tồn tại

            var teamIds = items.Select(x => x.TeamId).Distinct().ToList();

            var existingIds = await UnitOfWork.TeamRepository.GetExistingIdsAsync(teamIds);

            var invalidIds = teamIds.Except(existingIds).ToList();

            if (invalidIds.Any())
                throw new NotFoundException("Có đội không tồn tại trong hệ thống.");

            // 1. Validate session

            if (items.Any(x => x.SessionId <= 0))
                throw new ArgumentException("Buổi tổ chức không hợp lệ.");

            var session = await UnitOfWork.SessionRepository.GetByIdAsync(sessionId);
            if (session == null)
                throw new ArgumentException("Buổi tổ chức này không tồn tại");

            // 5. Validate số lượng TA theo "khả dụng" (trừ trùng lịch)
            if (items.Any(x =>
                (x.TasRequired ?? 0) <= 0))
            {
                throw new ArgumentException("Mỗi đội phải có ít nhất 1 sinh viên.");
            }

            var overlappingSessions = await UnitOfWork.SessionRepository
                .GetOverlappingSessionsForSuggestedTeamsAsync(
                    currentSessionId: session.SessionId,
                    startAt: session.StartAt,
                    endAt: session.EndAt,
                    teamIds: teamIds);

            // teamId -> conflicted TA memberIds (trùng lịch)
            var conflictedTaMemberIdsByTeamId = new Dictionary<long, HashSet<long>>();
            foreach (var s in overlappingSessions)
            {
                if (s.Assignments == null || s.Assignments.Count == 0)
                    continue;

                // các team của session overlap mà thuộc danh sách teamIds
                var overlappedTeamIds = (s.TeamSessions ?? Enumerable.Empty<TeamSession>())
                    .Select(ts => ts.TeamId)
                    .Where(tid => teamIds.Contains(tid))
                    .Distinct()
                    .ToList();

                if (overlappedTeamIds.Count == 0)
                    continue;

                foreach (var a in s.Assignments)
                {
                    if (!a.StaffMemberId.HasValue || a.StaffMember == null)
                        continue;

                    // Chỉ tính conflict cho member thuộc team đang xét
                    var staffTeamId = a.StaffMember.TeamId;
                    if (!staffTeamId.HasValue)
                        continue;

                    var tid = staffTeamId.Value;
                    if (!teamIds.Contains(tid))
                        continue;

                    // Chỉ tính TA/Sinh viên
                    var staffRoleId = a.StaffMember.RoleId ?? 0;
                    if (staffRoleId != (long)StaffRole.Ta)
                        continue;

                    if (!conflictedTaMemberIdsByTeamId.TryGetValue(tid, out var set))
                    {
                        set = new HashSet<long>();
                        conflictedTaMemberIdsByTeamId[tid] = set;
                    }

                    set.Add(a.StaffMemberId.Value);
                }
            }

            foreach (var item in items)
            {
                var requiredTas = item.TasRequired ?? 0;

                // Load team roster (members + user) để đếm tổng TA active
                var team = await UnitOfWork.TeamRepository.GetByIdWithDetailsAsync(item.TeamId);
                if (team == null)
                    throw new NotFoundException($"Đội {item.TeamId} không tồn tại trong hệ thống.");

                var totalTaActive = (team.Members ?? Enumerable.Empty<Member>())
                    .Count(m =>
                        (m.RoleId ?? 0) == (long)StaffRole.Ta &&
                        m.UserId.HasValue &&
                        m.User != null &&
                        m.User.IsActive);

                conflictedTaMemberIdsByTeamId.TryGetValue(item.TeamId, out var conflictedSet);
                var conflictedTaCount = conflictedSet?.Count ?? 0;

                var availableTa = Math.Max(totalTaActive - conflictedTaCount, 0);

                if (availableTa < requiredTas)
                {
                    throw new ArgumentException(
                        $"Đội {item.TeamId} không đủ sinh viên khả dụng do trùng lịch. Yêu cầu: {requiredTas}, khả dụng: {availableTa} (tổng active: {totalTaActive}, trùng lịch: {conflictedTaCount}).");
                }
            }

            // 2. Không cho tạo nếu đã có TeamSession
            var hasExisting = await UnitOfWork.TeamSessionRepository
                .CountBySessionAsync(sessionId) > 0;

            if (hasExisting)
                throw new ArgumentException(
                    "Buổi này đã có đội được phân công. Vui lòng cập nhật hoặc xóa trước khi gán lại.");

            // 6. Validate tổng số lượng TA
            var sessionTasRequired = session.TasRequired ?? 0;

            var totalTas = items.Sum(x => x.TasRequired ?? 0);

            if (totalTas != sessionTasRequired)
                throw new ArgumentException(
                    $"Tổng số sinh viên ({totalTas}) của các đội phải bằng tổng số sinh viên được yêu cầu cho buổi này ({sessionTasRequired}).");

            var entities = items.Select(x => new TeamSession
            {
                TeamId = x.TeamId,
                SessionId = sessionId,
                TeachersRequired = 0,
                TasRequired = x.TasRequired ?? 0
            }).ToList();

            await using var transaction = await UnitOfWork.BeginTransactionAsync();

            try
            {
                // Tạo TeamSession
                foreach (var entity in entities)
                {
                    await UnitOfWork.TeamSessionRepository.AddAsync(entity);
                }

                await UnitOfWork.SaveChangesAsync();

                // Tạo TA assignments cho từng team và thu thập leaderIds để notify
                var leaderIds = new List<long>();

                foreach (var item in items)
                {
                    var team = await UnitOfWork.TeamRepository.GetTeamDetailAsync(item.TeamId);
                    var leaderId = team?.LeaderMemberId;
                    var tasRequired = item.TasRequired ?? 0;

                    if (leaderId.HasValue && !leaderIds.Contains(leaderId.Value))
                        leaderIds.Add(leaderId.Value);

                    if (tasRequired <= 0)
                        continue; // Session không cần TA → bỏ qua

                    // Tạo TA assignment rỗng theo số slot của team
                    for (var i = 0; i < tasRequired; i++)
                    {
                        await UnitOfWork.AssignmentRepository.AddAsync(new Assignment
                        {
                            SessionId = sessionId,
                            StaffRole = StaffRole.Ta.ToString(),
                            Status = (short)AssignmentStatus.Pending,
                            AssignedByMemberId = leaderId
                        });
                    }
                }

                await UnitOfWork.SaveChangesAsync();

                // Thông báo cho từng Team Leader
                if (leaderIds.Any())
                {
                    string sessionType = session.SubjectSessionId.HasValue
                        ? "buổi học"
                        : session.EventSessionId.HasValue ? "buổi sự kiện" : "buổi";

                    var request = await UnitOfWork.RequestRepository.GetByIdAsync(session.RequestId);
                    string requestCode = request?.RequestCode ?? "N/A";

                    await _notificationService.SendPushToMembersAsync(
                        memberIds: leaderIds,
                        type: "ASSIGNMENT",
                        title: "Có phân công mới",
                        message: $"Bạn được giao quản lý {sessionType} thứ {session.SessionNo} của yêu cầu {requestCode}. Vui lòng tiến hành phân công nhân sự."
                    );
                }

                // ===== UPDATE ATTENDANCE CỦA TEACHER =====
                var firstTeamLeaderId = leaderIds.FirstOrDefault();
                if (firstTeamLeaderId > 0)
                {
                    var teacherMemberIds = await UnitOfWork.AssignmentRepository
                        .GetStaffMemberIdsBySessionAndRoleAsync(sessionId, StaffRole.Teacher.ToString());

                    if (teacherMemberIds.Any())
                    {
                        var sessionAttendances = await UnitOfWork.AttendanceRepository.GetBySessionIdAsync(sessionId);
                        foreach (var attendance in sessionAttendances.Where(a => teacherMemberIds.Contains(a.MemberId)))
                        {
                            attendance.AttendanceByMemberId = firstTeamLeaderId;
                            UnitOfWork.AttendanceRepository.Update(attendance);
                        }
                        await UnitOfWork.SaveChangesAsync();
                    }
                }

                await transaction.CommitAsync();

                // Map lại sang BM (không include details để tránh query dư)
                return _mapper.Map<IReadOnlyList<TeamSessionBM>>(entities);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<IReadOnlyList<TeamSessionBM>> ReplaceForSessionAsync(long sessionId, IReadOnlyList<TeamSessionBM> items)
        {
            if (items == null || !items.Any())
                throw new ArgumentException("Danh sách phân công đội không được để trống.");

            if (items.Any(x => x.TeamId <= 0))
                throw new ArgumentException("Mã đội không hợp lệ.");

            // Validate duplicate team trong request
            var duplicateTeamIds = items
                .GroupBy(x => x.TeamId)
                .Where(g => g.Count() > 1)
                .Select(g => g.Key)
                .ToList();

            if (duplicateTeamIds.Any())
                throw new ArgumentException("Các đội bị phân trùng lặp với nhau trong một buổi");

            // Validate Team tồn tại
            var teamIds = items.Select(x => x.TeamId).Distinct().ToList();
            var existingIds = await UnitOfWork.TeamRepository.GetExistingIdsAsync(teamIds);
            var invalidIds = teamIds.Except(existingIds).ToList();
            if (invalidIds.Any())
                throw new NotFoundException("Có đội không tồn tại trong hệ thống.");

            // Validate số lượng TasRequired (không được âm)
            if (items.Any(x => (x.TasRequired ?? 0) < 0))
                throw new ArgumentException("Số lượng sinh viên không được âm.");

            // Tách items: TasRequired = 0 → xem như xóa team, TasRequired > 0 → giữ lại
            var itemsToRemove = items.Where(x => (x.TasRequired ?? 0) == 0).ToList();
            var itemsToKeep = items.Where(x => (x.TasRequired ?? 0) > 0).ToList();

            // Chỉ validate member count cho team giữ lại
            var teamMemberCounts = await UnitOfWork.TeamRepository.GetTeamMemberCountsAsync(teamIds);
            foreach (var item in itemsToKeep)
            {
                var team = teamMemberCounts[item.TeamId];
                var requiredTas = item.TasRequired ?? 0;
                if (team.Tas < requiredTas)
                    throw new ArgumentException(
                        $"Đội {item.TeamId} không đủ sinh viên. Yêu cầu: {requiredTas}, hiện có: {team.Tas}");
            }

            // Validate session
            var session = await UnitOfWork.SessionRepository.GetByIdAsync(sessionId);
            if (session == null)
                throw new ArgumentException("Buổi tổ chức này không tồn tại");

            // Validate tổng số lượng TA
            var sessionTasRequired = session.TasRequired ?? 0;
            var totalTas = items.Sum(x => x.TasRequired ?? 0);
            if (totalTas != sessionTasRequired)
                throw new ArgumentException(
                    $"Tổng số sinh viên ({totalTas}) của các đội phải bằng tổng số sinh viên được yêu cầu cho buổi này ({sessionTasRequired}).");

            // Lấy TeamSession hiện tại và tất cả TA assignments của session
            var existingTeamSessions = await UnitOfWork.TeamSessionRepository.GetBySessionAsync(sessionId);
            var allAssignments = await UnitOfWork.AssignmentRepository.GetBySessionIdAsync(sessionId);

            // Chỉ xét TA assignments
            var taAssignments = allAssignments
                .Where(a => string.Equals(a.StaffRole, StaffRole.Ta.ToString(), StringComparison.OrdinalIgnoreCase))
                .ToList();

            // Lấy LeaderId của từng team hiện tại (để map assignments theo team)
            var existingTeamLeaderMap = new Dictionary<long, long?>(); // teamId → leaderId
            foreach (var ts in existingTeamSessions)
            {
                var teamDetail = await UnitOfWork.TeamRepository.GetTeamDetailAsync(ts.TeamId);
                existingTeamLeaderMap[ts.TeamId] = teamDetail?.LeaderMemberId;
            }

            // Lấy LeaderId của từng team mới
            var newTeamLeaderMap = new Dictionary<long, long?>(); // teamId → leaderId
            foreach (var item in items)
            {
                var teamDetail = await UnitOfWork.TeamRepository.GetTeamDetailAsync(item.TeamId);
                newTeamLeaderMap[item.TeamId] = teamDetail?.LeaderMemberId;
            }

            // Map assignments theo AssignedByMemberId (leaderId của team cũ)
            // assignments của team X = assignments có AssignedByMemberId = leaderId của team X
            var assignmentsByTeam = new Dictionary<long, List<Assignment>>(); // teamId → assignments
            foreach (var ts in existingTeamSessions)
            {
                var leaderId = existingTeamLeaderMap[ts.TeamId];
                var teamAsms = taAssignments
                    .Where(a => a.AssignedByMemberId == leaderId)
                    .ToList();
                assignmentsByTeam[ts.TeamId] = teamAsms;
            }

            // ===== BƯỚC 1: Tính delta và build pool =====
            var pool = new List<Assignment>(); // assignments có thể reassign

            // Chỉ xử lý team còn trong itemsToKeep nhưng bị giảm số lượng
            foreach (var ts in existingTeamSessions)
            {
                // Bỏ qua team bị xóa hoàn toàn (sẽ xử lý ở removedTeamIds bên dưới)
                var newItem = itemsToKeep.FirstOrDefault(i => i.TeamId == ts.TeamId);
                if (newItem == null) continue;

                var oldTasRequired = ts.TasRequired ?? 0;
                var newTasRequired = newItem.TasRequired ?? 0;
                var delta = newTasRequired - oldTasRequired;

                if (delta >= 0) continue; // Tăng hoặc giữ nguyên → không cần pool

                // Team giảm → cần đưa |delta| assignments vào pool
                var reduceCount = Math.Abs(delta);
                var teamAsms = assignmentsByTeam.TryGetValue(ts.TeamId, out var asms) ? asms : new List<Assignment>();

                // Assignments đủ điều kiện vào pool:
                // - Rejected (bất kể StaffMemberId)
                // - Pending VÀ StaffMemberId = null
                var eligible = teamAsms
                    .Where(a =>
                        a.Status == (short)AssignmentStatus.Rejected ||
                        (a.Status == (short)AssignmentStatus.Pending && !a.StaffMemberId.HasValue))
                    .OrderBy(a => a.Status == (short)AssignmentStatus.Rejected ? 0 : 1) // Rejected trước
                    .ToList();

                if (eligible.Count < reduceCount)
                    throw new ArgumentException(
                        $"Đội {ts.TeamId} không thể giảm {reduceCount} sinh viên vì chỉ có {eligible.Count} phân công có thể tái phân công (các phân công còn lại đã được duyệt hoặc đã có người).");

                pool.AddRange(eligible.Take(reduceCount));
            }

            // Xử lý team bị xóa hoàn toàn khỏi session
            // (bao gồm cả team có TasRequired = 0 từ request)
            var removedTeamIds = existingTeamSessions
                .Select(ts => ts.TeamId)
                .Except(itemsToKeep.Select(i => i.TeamId))
                .ToList();

            foreach (var removedTeamId in removedTeamIds)
            {
                var teamAsms = assignmentsByTeam.TryGetValue(removedTeamId, out var asms) ? asms : new List<Assignment>();

                // Nếu còn Approved → throw lỗi
                var hasApproved = teamAsms.Any(a => a.Status == (short)AssignmentStatus.Approved);
                if (hasApproved)
                    throw new ArgumentException(
                        $"Không thể xóa đội {removedTeamId} khỏi buổi vì có phân công đã được duyệt.");

                // Đưa tất cả Pending null + Rejected vào pool
                var eligible = teamAsms
                    .Where(a =>
                        a.Status == (short)AssignmentStatus.Rejected ||
                        (a.Status == (short)AssignmentStatus.Pending && !a.StaffMemberId.HasValue))
                    .ToList();

                pool.AddRange(eligible);
            }

            await using var transaction = await UnitOfWork.BeginTransactionAsync();
            try
            {
                // ===== BƯỚC 2: Phân phối pool cho team tăng / team mới =====
                var poolQueue = new Queue<Assignment>(pool);
                var assignmentsToCreate = new List<(long SessionId, long? LeaderId)>();

                foreach (var item in itemsToKeep)
                {
                    var oldTs = existingTeamSessions.FirstOrDefault(ts => ts.TeamId == item.TeamId);
                    var oldTasRequired = oldTs?.TasRequired ?? 0;
                    var newTasRequired = item.TasRequired ?? 0;
                    var delta = newTasRequired - oldTasRequired;

                    if (delta <= 0) continue; // Giảm hoặc giữ nguyên → không cần thêm

                    var leaderId = newTeamLeaderMap.TryGetValue(item.TeamId, out var lid) ? lid : null;

                    for (var i = 0; i < delta; i++)
                    {
                        if (poolQueue.Count > 0)
                        {
                            // Reassign từ pool
                            var asmToReassign = poolQueue.Dequeue();
                            asmToReassign.AssignedByMemberId = leaderId;
                            asmToReassign.StaffMemberId = null;
                            asmToReassign.Status = (short)AssignmentStatus.Pending;
                            asmToReassign.Reason = null;
                            UnitOfWork.AssignmentRepository.Update(asmToReassign);
                        }
                        else
                        {
                            // Pool hết → tạo mới
                            assignmentsToCreate.Add((sessionId, leaderId));
                        }
                    }
                }

                // ===== BƯỚC 3: Xóa assignments dư trong pool (nếu còn) =====
                while (poolQueue.Count > 0)
                {
                    var leftover = poolQueue.Dequeue();
                    UnitOfWork.AssignmentRepository.Delete(leftover);
                }

                // ===== BƯỚC 4: Tạo mới assignments nếu pool không đủ =====
                foreach (var (sid, leaderId) in assignmentsToCreate)
                {
                    await UnitOfWork.AssignmentRepository.AddAsync(new Assignment
                    {
                        SessionId = sid,
                        StaffRole = StaffRole.Ta.ToString(),
                        Status = (short)AssignmentStatus.Pending,
                        AssignedByMemberId = leaderId
                    });
                }

                // Xóa TeamSession cũ và tạo mới (chỉ cho team có TasRequired > 0)
                foreach (var ts in existingTeamSessions)
                    UnitOfWork.TeamSessionRepository.Delete(ts);

                var newEntities = itemsToKeep.Select(x => new TeamSession
                {
                    TeamId = x.TeamId,
                    SessionId = sessionId,
                    TeachersRequired = 0,
                    TasRequired = x.TasRequired ?? 0
                }).ToList();

                foreach (var entity in newEntities)
                    await UnitOfWork.TeamSessionRepository.AddAsync(entity);

                await UnitOfWork.SaveChangesAsync();

                // Notify Team Leaders mới hoặc bị thay đổi
                var notifyLeaderIds = new List<long>();
                foreach (var item in itemsToKeep)
                {
                    var oldTs = existingTeamSessions.FirstOrDefault(ts => ts.TeamId == item.TeamId);
                    var oldTasRequired = oldTs?.TasRequired ?? 0;
                    var newTasRequired = item.TasRequired ?? 0;

                    // Notify nếu team mới hoặc số lượng thay đổi
                    if (oldTs == null || oldTasRequired != newTasRequired)
                    {
                        var leaderId = newTeamLeaderMap.TryGetValue(item.TeamId, out var lid) ? lid : null;
                        if (leaderId.HasValue && !notifyLeaderIds.Contains(leaderId.Value))
                            notifyLeaderIds.Add(leaderId.Value);
                    }
                }

                if (notifyLeaderIds.Any())
                {
                    string sessionType = session.SubjectSessionId.HasValue
                        ? "buổi học"
                        : session.EventSessionId.HasValue ? "buổi sự kiện" : "buổi";

                    var request = await UnitOfWork.RequestRepository.GetByIdAsync(session.RequestId);
                    string requestCode = request?.RequestCode ?? "N/A";

                    await _notificationService.SendPushToMembersAsync(
                        memberIds: notifyLeaderIds,
                        type: "ASSIGNMENT",
                        title: "Phân công đã được cập nhật",
                        message: $"Số lượng sinh viên của bạn trong {sessionType} thứ {session.SessionNo} của yêu cầu {requestCode} đã được cập nhật. Vui lòng kiểm tra lại."
                    );
                }

                // ===== UPDATE ATTENDANCE CỦA TEACHER =====
                var firstLeaderIdForAttendance = newTeamLeaderMap.Values
                    .Where(lid => lid.HasValue)
                    .Select(lid => lid!.Value)
                    .FirstOrDefault();

                if (firstLeaderIdForAttendance > 0)
                {
                    var teacherMemberIds = await UnitOfWork.AssignmentRepository
                        .GetStaffMemberIdsBySessionAndRoleAsync(sessionId, StaffRole.Teacher.ToString());

                    if (teacherMemberIds.Any())
                    {
                        var sessionAttendances = await UnitOfWork.AttendanceRepository.GetBySessionIdAsync(sessionId);
                        foreach (var attendance in sessionAttendances.Where(a => teacherMemberIds.Contains(a.MemberId)))
                        {
                            attendance.AttendanceByMemberId = firstLeaderIdForAttendance;
                            UnitOfWork.AttendanceRepository.Update(attendance);
                        }
                        await UnitOfWork.SaveChangesAsync();
                    }
                }

                await transaction.CommitAsync();
                return _mapper.Map<IReadOnlyList<TeamSessionBM>>(newEntities);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }
    }
}
