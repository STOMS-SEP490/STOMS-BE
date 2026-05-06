using AutoMapper;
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
    public class SessionService : CrudService<Session, SessionBM>, ISessionService
    {
        private readonly IMapper _mapper;
        private readonly INotificationService _notificationService;

        public SessionService(IUnitOfWork unitOfWork, IMapper mapper, INotificationService notificationService)
            : base(unitOfWork, mapper)
        {
            _mapper = mapper;
            _notificationService = notificationService;
        }

        protected override IEntityRepository<Session> GetRepository()
            => UnitOfWork.SessionRepository;

        //public override async Task<bool> DeleteAsync(long id)
        //{
        //    var session = await UnitOfWork.DbContext.Sessions
        //        .AsNoTracking()
        //        .Include(s => s.Request)
        //        .FirstOrDefaultAsync(s => s.SessionId == id);

        //    if (session == null)
        //        return false;

        //    if (session.Request != null &&
        //        session.Request.Status == (short)RequestStatus.Completed)
        //        throw new System.ArgumentException(
        //            "Không thể xóa phiên khi yêu cầu đã hoàn thành. Hãy xóa cả yêu cầu nếu cần.");

        //    await using var transaction =
        //        await UnitOfWork.DbContext.Database.BeginTransactionAsync();

        //    try
        //    {
        //        var result = await base.DeleteAsync(id);
        //        await transaction.CommitAsync();
        //        return result;
        //    }
        //    catch
        //    {
        //        await transaction.RollbackAsync();
        //        throw;
        //    }
        //}

        public async Task<IReadOnlyList<SuitableTeamSuggestionBM>?> SuggestSuitableTeamsAsync(long sessionId)
        {
            // 1. Validate input
            if (sessionId <= 0)
                throw new ArgumentException("Mã buổi tổ chức không hợp lệ.");

            // 2. Check session tồn tại
            var session = await UnitOfWork.SessionRepository.GetByIdWithTopicAndSkillDataAsync(sessionId);
            if (session == null)
                throw new NotFoundException("Buổi tổ chức này không tồn tại trong hệ thống.");

            var (topicIds, skillIds) = ExtractSessionSuggestionCriteria(session);
            var teams = await UnitOfWork.TeamRepository.GetTeamsWithMembersAndSkillsAsync(topicIds);
            if (teams == null || teams.Count == 0)
                return Array.Empty<SuitableTeamSuggestionBM>();

            var requiredSkillSet = skillIds.Count > 0 ? new HashSet<long>(skillIds) : null;
            var teamIds = teams.Select(t => t.TeamId).ToList();
            var overlappingSessions = await UnitOfWork.SessionRepository
                .GetOverlappingSessionsForSuggestedTeamsAsync(
                    session.SessionId,
                    session.StartAt,
                    session.EndAt,
                    teamIds);

            // NOTE(2026-04): TẠM THỜI TẮT LUỒNG GỢI Ý GIẢNG VIÊN (Teacher).
            // API team-suggestions hiện chỉ gợi ý TA. Giữ lại code teacher để dễ bật lại sau.
            //
            // var teacherRoleId = (long)StaffRole.Teacher;
            var taRoleId = (long)StaffRole.Ta;
            // var requiredTeachers = session.TeachersRequired ?? 0;
            var requiredTas = session.TasRequired ?? 0;
            var occupancyByTeamId = BuildTeamOccupancyMap(overlappingSessions);

            var result = new List<SuitableTeamSuggestionBM>();
            foreach (var team in teams)
            {
                var rosterMembers = GetTeamRosterMembers(team);
                occupancyByTeamId.TryGetValue(team.TeamId, out var occupancy);
                occupancy ??= new TeamOccupancySummary();

                // ===== TEACHER (TẮT TẠM THỜI) =====
                // var totalTeacherCount = CountMembersByRole(rosterMembers, teacherRoleId);
                var totalTaCount = CountMembersByRole(rosterMembers, taRoleId);
                // var availableTeacherCount = Math.Max(totalTeacherCount - occupancy.ReservedTeacherCount, 0);
                var availableTaCount = Math.Max(totalTaCount - occupancy.ReservedTaCount, 0);
                var conflictedMemberIds = occupancy.ConflictSessionsByMemberId.Keys.ToHashSet();

                // var matchingSkillTeacherCount = Math.Min(
                //     CountMatchingMembersByRole(rosterMembers, requiredSkillSet, teacherRoleId, conflictedMemberIds),
                //     availableTeacherCount);
                var matchingSkillTaCount = Math.Min(
                    CountMatchingMembersByRole(rosterMembers, requiredSkillSet, taRoleId, conflictedMemberIds),
                    availableTaCount);

                var memberItems = rosterMembers
                    // TA-only: chỉ lấy member role TA
                    .Where(member => member?.RoleId == taRoleId)
                    .Where(member => team.LeaderMember == null || member.MemberId != team.LeaderMember.MemberId)
                    .Select(member => BuildMemberSuggestionItem(member, occupancy))
                    .ToList();

                var leaderItem = team.LeaderMember == null
                    ? null
                    : memberItems.FirstOrDefault(m => m.MemberId == team.LeaderMember.MemberId)
                        ?? BuildMemberSuggestionItem(team.LeaderMember, occupancy);

                result.Add(new SuitableTeamSuggestionBM
                {
                    TeamId = team.TeamId,
                    TeamName = team.TeamName ?? string.Empty,
                    LeaderMemberId = team.LeaderMemberId,
                    CreatedAt = team.CreatedAt,
                    UpdatedAt = team.UpdatedAt,
                    Leader = leaderItem,
                    Members = memberItems,
                    TotalTaCount = totalTaCount,
                    AvailableTaCount = availableTaCount,
                    MatchingSkillTaCount = matchingSkillTaCount,
                    Topics = team.TeamTopics?
                            .Select(t => new TeamTopicItemBM
                            {
                                TopicId = t.TopicId,
                                TopicName = t.Topic.TopicName,
                                IsActive = t.Topic.IsActive
                            })
                            .ToList() ?? new List<TeamTopicItemBM>()
                });
            }

            /*
            // ===== SORT CŨ (TEACHER + TA) — TẮT TẠM THỜI =====
            return result
                .OrderByDescending(x => x.AvailableTeacherCount >= requiredTeachers)
                .ThenByDescending(x => x.AvailableTaCount >= requiredTas)
                .ThenByDescending(x => x.MatchingSkillTeacherCount + x.MatchingSkillTaCount)
                .ThenByDescending(x => x.AvailableTeacherCount + x.AvailableTaCount)
                .ToList();
            */

            // ===== SORT TA-ONLY =====
            return result
                .OrderByDescending(x => x.AvailableTaCount >= requiredTas)
                .ThenByDescending(x => x.MatchingSkillTaCount)
                .ThenByDescending(x => x.AvailableTaCount)
                .ToList();
        }

        private static (IReadOnlyList<long>? TopicIds, IReadOnlyList<long> SkillIds) ExtractSessionSuggestionCriteria(Session session)
        {
            IReadOnlyList<long>? topicIds = null;
            IReadOnlyList<long> skillIds;

            if (session.EventSessionId.HasValue && session.EventSession != null)
            {
                var eventSession = session.EventSession;
                var topics = eventSession.EventSessionTopics?
                    .Where(est => est.IsActive)
                    .Select(est => est.TopicId)
                    .Distinct()
                    .ToList();
                topicIds = topics != null && topics.Count > 0 ? topics : null;

                var skills = eventSession.EventSessionSkills?
                    .Where(ess => ess.IsActive)
                    .Select(ess => ess.SkillId)
                    .Distinct()
                    .ToList();
                skillIds = skills ?? (IReadOnlyList<long>)Array.Empty<long>();
            }
            else if (session.SubjectSessionId.HasValue && session.SubjectSession?.Subject != null)
            {
                var subject = session.SubjectSession.Subject;
                topicIds = subject.TopicId.HasValue
                    ? new List<long> { subject.TopicId.Value }
                    : null;

                var skills = subject.SubjectSkills?
                    .Where(ss => ss.IsActive)
                    .Select(ss => ss.SkillId)
                    .Distinct()
                    .ToList();
                skillIds = skills ?? (IReadOnlyList<long>)Array.Empty<long>();
            }
            else
            {
                skillIds = Array.Empty<long>();
            }

            return (topicIds, skillIds);
        }

        private static Dictionary<long, TeamOccupancySummary> BuildTeamOccupancyMap(
            IReadOnlyList<Session> overlappingSessions)
        {
            var result = new Dictionary<long, TeamOccupancySummary>();

            foreach (var overlapSession in overlappingSessions ?? Array.Empty<Session>())
            {
                if (!ShouldAffectAvailability(overlapSession.Status))
                    continue;

                var conflictSession = new MemberConflictSessionBM
                {
                    SessionId = overlapSession.SessionId,
                    StartAt = overlapSession.StartAt,
                    EndAt = overlapSession.EndAt,
                    Status = (SessionStatus)overlapSession.Status
                };

                foreach (var teamSession in overlapSession.TeamSessions ?? Enumerable.Empty<TeamSession>())
                {
                    if (!result.TryGetValue(teamSession.TeamId, out var occupancy))
                    {
                        occupancy = new TeamOccupancySummary();
                        result[teamSession.TeamId] = occupancy;
                    }

                    var validAssignments = (overlapSession.Assignments ?? Enumerable.Empty<Assignment>())
                        .Where(a =>
                            a.StaffMemberId.HasValue &&
                            a.StaffMember != null &&
                            a.StaffMember.TeamId == teamSession.TeamId &&
                            a.Status != (short)AssignmentStatus.Rejected &&
                            a.Status != (short)AssignmentStatus.Cancelled)
                        .ToList();

                    var assignedTeacherCount = 0;
                    var assignedTaCount = 0;

                    foreach (var assignment in validAssignments)
                    {
                        var memberId = assignment.StaffMemberId!.Value;
                        var assignedRoleId = assignment.StaffMember?.User?.RoleId;

                        if (assignedRoleId == (long)StaffRole.Teacher)
                        {
                            if (occupancy.ConflictedTeacherMemberIds.Add(memberId))
                                occupancy.ReservedTeacherCount++;
                            assignedTeacherCount++;
                        }
                        else if (assignedRoleId == (long)StaffRole.Ta)
                        {
                            if (occupancy.ConflictedTaMemberIds.Add(memberId))
                                occupancy.ReservedTaCount++;
                            assignedTaCount++;
                        }

                        if (!occupancy.ConflictSessionsByMemberId.TryGetValue(memberId, out var conflicts))
                        {
                            conflicts = new List<MemberConflictSessionBM>();
                            occupancy.ConflictSessionsByMemberId[memberId] = conflicts;
                        }

                        if (!conflicts.Any(c => c.SessionId == conflictSession.SessionId))
                            conflicts.Add(conflictSession);
                    }

                    occupancy.ReservedTeacherCount += Math.Max((teamSession.TeachersRequired ?? 0) - assignedTeacherCount, 0);
                    occupancy.ReservedTaCount += Math.Max((teamSession.TasRequired ?? 0) - assignedTaCount, 0);
                }
            }

            return result;
        }

        private static bool ShouldAffectAvailability(short sessionStatus)
        {
            return sessionStatus != (short)SessionStatus.Pending &&
                   sessionStatus != (short)SessionStatus.Rejected &&
                   sessionStatus != (short)SessionStatus.Cancelled;
        }

        private static List<Member> GetTeamRosterMembers(Team team)
        {
            var roster = new List<Member>();

            if (team.LeaderMember != null)
                roster.Add(team.LeaderMember);

            foreach (var member in team.Members ?? Enumerable.Empty<Member>())
            {
                if (roster.Any(existing => existing.MemberId == member.MemberId))
                    continue;

                roster.Add(member);
            }

            return roster;
        }

        private static int CountMembersByRole(IEnumerable<Member> members, long roleId)
        {
            return members.Count(member => member.RoleId == roleId);
        }

        private static int CountMatchingMembersByRole(
            IEnumerable<Member> members,
            HashSet<long>? requiredSkillSet,
            long roleId,
            ISet<long> conflictedMemberIds)
        {
            var count = 0;

            foreach (var member in members)
            {
                if (member.RoleId != roleId)
                    continue;

                if (conflictedMemberIds.Contains(member.MemberId))
                    continue;

                if (requiredSkillSet == null || requiredSkillSet.Count == 0)
                {
                    count++;
                    continue;
                }

                var memberSkillIds = member.MemberSkills?
                    .Where(ms => ms.IsActive)
                    .Select(ms => ms.SkillId)
                    .ToHashSet() ?? new HashSet<long>();

                if (memberSkillIds.Overlaps(requiredSkillSet))
                    count++;
            }

            return count;
        }

        private MemberSuggestionItemBM BuildMemberSuggestionItem(Member member, TeamOccupancySummary occupancy)
        {
            var item = _mapper.Map<MemberSuggestionItemBM>(member);

            if (item.Skills == null)
                item.Skills = Array.Empty<MemberSuggestionSkillBM>();

            if (!occupancy.ConflictSessionsByMemberId.TryGetValue(member.MemberId, out var conflicts))
            {
                item.IsScheduleConflict = false;
                item.ScheduleConflictNote = string.Empty;
                item.ConflictSessions = Array.Empty<MemberConflictSessionBM>();
                return item;
            }

            item.IsScheduleConflict = true;
            item.ScheduleConflictNote = "Da bi trung lich";
            item.ConflictSessions = conflicts
                .OrderBy(c => c.StartAt)
                .ToList();

            return item;
        }

        private sealed class TeamOccupancySummary
        {
            public int ReservedTeacherCount { get; set; }
            public int ReservedTaCount { get; set; }
            public HashSet<long> ConflictedTeacherMemberIds { get; } = new();
            public HashSet<long> ConflictedTaMemberIds { get; } = new();
            public Dictionary<long, List<MemberConflictSessionBM>> ConflictSessionsByMemberId { get; } = new();
        }


        public async Task<PagedResult<SessionBM>> GetSessionsForMemberWithContractFilterAsync(
    long memberId,
    bool? hasContract,
    int pageNumber,
    int pageSize)
        {
            if (memberId <= 0)
                throw new ArgumentException("MemberId người dùng là bắt buộc");

            var memberExists = await UnitOfWork.MemberRepository.ExistsByIdAsync(memberId);

            if (!memberExists)
                throw new ArgumentException("MemberId không tồn tại");

            var sessions = await UnitOfWork.SessionRepository
                .GetSessionsForMemberWithContractFilterAsync(memberId, hasContract);

            var totalItems = sessions.Count;

            var pagedItems = sessions
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            var items = _mapper.Map<IReadOnlyList<SessionBM>>(pagedItems);

            return new PagedResult<SessionBM>
            {
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalItems = totalItems,
                TotalPages = (int)Math.Ceiling(totalItems / (double)pageSize),
                Items = items
            };
        }

        public async Task<IReadOnlyList<SessionBM>> GetByTeamIdAsync(long teamId)
        {
            if (teamId <= 0)
                throw new ArgumentException("TeamId phải lớn hơn 0.");

            var team = await UnitOfWork.TeamRepository.GetByIdAsync(teamId);
            if (team == null)
                throw new ArgumentException($"Team với Id {teamId} không tồn tại.");

            var sessions = await UnitOfWork.SessionRepository.GetByTeamIdAsync(teamId);
            return _mapper.Map<IReadOnlyList<SessionBM>>(sessions);
        }

        public async Task<IReadOnlyList<SessionBM>> GetByRequestAndTeamAsync(long requestId, long teamId)
        {
            if (requestId <= 0)
                throw new ArgumentException("RequestId phải lớn hơn 0.");
            if (teamId <= 0)
                throw new ArgumentException("TeamId phải lớn hơn 0.");

            var request = await UnitOfWork.RequestRepository.GetByIdAsync(requestId);
            if (request == null)
                throw new ArgumentException($"Yêu cầu với Id {requestId} không tồn tại.");

            var team = await UnitOfWork.TeamRepository.GetByIdAsync(teamId);
            if (team == null)
                throw new ArgumentException($"Team với Id {teamId} không tồn tại.");

            var sessions = await UnitOfWork.SessionRepository.GetByRequestAndTeamAsync(requestId, teamId);
            return _mapper.Map<IReadOnlyList<SessionBM>>(sessions);
        }

        public async Task<IReadOnlyList<SessionBM>> GetByRequestAndMemberAsync(long requestId, long memberId)
        {
            if (requestId <= 0)
                throw new ArgumentException("RequestId phải lớn hơn 0.");
            if (memberId <= 0)
                throw new ArgumentException("MemberId phải lớn hơn 0.");

            var request = await UnitOfWork.RequestRepository.GetByIdAsync(requestId);
            if (request == null)
                throw new ArgumentException($"Yêu cầu với Id {requestId} không tồn tại.");

            var memberExists = await UnitOfWork.MemberRepository.ExistsByIdAsync(memberId);
            if (!memberExists)
                throw new ArgumentException($"Member với Id {memberId} không tồn tại.");

            var sessions = await UnitOfWork.SessionRepository.GetByRequestAndMemberAsync(requestId, memberId);
            return _mapper.Map<IReadOnlyList<SessionBM>>(sessions);
        }

        public async Task<SessionBM?> GetDetailsByIdAsync(long id, long memberId, long? roleId)
        {
            if (id <= 0)
                throw new ArgumentException("SessionId phải lớn hơn 0.");

            var entity = await UnitOfWork.SessionRepository
                .GetByIdWithFullDetailsAsync(id);

            if (entity == null)
                return null;

            var bm = _mapper.Map<SessionBM>(entity);

            var isManagerOrPc =
                roleId == (long)StaffRole.Manager ||
                roleId == (long)StaffRole.ProgramCoordinator;

            if (!isManagerOrPc)
            {
                bm.TaskReports = (bm.TaskReports ?? Enumerable.Empty<TaskReportBM>())
                    .Where(tr => tr.MemberId == memberId)
                    .ToList();

                bm.Contracts = (bm.Contracts ?? Enumerable.Empty<ContractBM>())
                    .Where(c => c.CreatedByMemberId == memberId)
                    .ToList();
            }

            return bm;
        }

        public async Task CancelSessionsAsync(CancelSessionsBM request, long memberId)
        {
            // 1. Null / empty
            if (request.SessionIds == null || !request.SessionIds.Any())
                throw new ArgumentException("Danh sách các buổi cần hủy không được rỗng");

            // 3. Invalid value
            if (request.SessionIds.Any(x => x <= 0))
                throw new ArgumentException("Danh sách các buổi cần hủy không hợp lệ");

            // 2. Duplicate
            if (request.SessionIds.Count != request.SessionIds.Distinct().Count())
                throw new ArgumentException("Danh sách các buổi cần hủy chứa mã bị trùng.");


            var sessions = await UnitOfWork.SessionRepository
                .GetSessionsForCancelAsync(request.SessionIds);

            if (sessions.Count != request.SessionIds.Distinct().Count())
                throw new NotFoundException("Có buổi không tồn tại trong danh sách.");
            var requestIds = sessions.Select(s => s.RequestId)
                            .Distinct()
                            .ToList();

            if (requestIds.Count > 1)
                throw new ArgumentException("Các buổi cần hủy phải thuộc cùng một yêu cầu.");
            await using var transaction = await UnitOfWork.BeginTransactionAsync();

            // ===== AUDIT LOG =====
            var member = await UnitOfWork.MemberRepository.GetByIdWithDetailsAsync(memberId);
            var actorName = member?.FullName ?? "Unknown";
            
            // ===== LƯU ORIGINAL STATUS =====
            var assignmentsWithOriginalStatus = new List<(Assignment Assignment, short OriginalStatus, short OriginalRequestStatus)>();
            
            try
            {
                foreach (var session in sessions)
                {
                    // check status hợp lệ
                    if (session.Status != (short)SessionStatus.Assigning && session.Status != (short)SessionStatus.Assigned && session.Status != (short)SessionStatus.Approved && session.Status != (short)SessionStatus.AssignmentRejected)
                        throw new ArgumentException(
                            $"Không thể hủy buổi thứ {session.SessionNo}. " +
                            $"Chỉ cho phép hủy khi buổi ở các trạng thái: Duyệt phân công, Đã phân công, Đã duyệt hoặc Từ chối phân công."
                        );
                    // check valid date
                    if (session.StartAt <= VietnamTimeHelper.Now())
                        throw new ArgumentException($"Buổi thứ {session.SessionNo} đã bắt đầu hoặc đã kết thúc, nên không thể hủy.");

                    // Lưu original status của assignments
                    foreach (var assignment in session.Assignments)
                    {
                        assignmentsWithOriginalStatus.Add((
                            assignment,
                            assignment.Status,
                            session.Request?.Status ?? 0
                        ));
                    }

                    // cancel session
                    session.Status = (short)SessionStatus.Cancelled;
                    await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                        member.UserId ?? throw new NotFoundException("UserId không tồn tại."),
                        (short)AuditEntityType.Session,
                        "CANCEL_SESSION",
                        $"{actorName} đã cancel session \"Buổi {session.SessionNo}\" (Time: {session.StartAt:HH:mm}) thuộc request {session.Request?.RequestCode}(Id: {session.RequestId})",
                        session.SessionId
                    );

                    // cancel assignments
                    foreach (var assignment in session.Assignments)
                    {
                        assignment.Status = (short)AssignmentStatus.Cancelled;

                        await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                            member.UserId ?? throw new NotFoundException("UserId không tồn tại."),
                            (short)AuditEntityType.Assignment,
                            "CANCEL_ASSIGNMENT",
                           $"{actorName} đã huỷ phân công (AssignmentId: {assignment.AssignmentId}) do session \"Buổi {session.SessionNo}\" bị huỷ (Request: {session.Request?.RequestCode})",
                            assignment.AssignmentId
                        );
                    }

                    // cancel reservation
                    if (session.Reservation?.EquipmentReservations != null)
                    {
                        foreach (var equipment in session.Reservation.EquipmentReservations)
                        {
                            equipment.IsTemporarilyCancelled = true;

                            await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                                member.UserId ?? throw new NotFoundException("UserId không tồn tại."),
                                (short)AuditEntityType.Reservation,
                                "CANCEL_RESERVATION",
                                $"{actorName} đã huỷ đơn yêu cầu thiết bị (EquipmentId: {equipment.EquipmentId}) do session \"Buổi {session.SessionNo}\" bị huỷ (Request: {session.Request?.RequestCode})",
                                equipment.ReservationId
                            );
                        }
                    }

                    // delete attendance
                    var attendances = await UnitOfWork.AttendanceRepository.GetBySessionIdAsync(session.SessionId);

                    if (attendances.Any())
                    {
                        UnitOfWork.AttendanceRepository.DeleteRange(attendances);
                    }

                }
                await UnitOfWork.SaveChangesAsync();
                var now = VietnamTimeHelper.Now();
                var managers = await UnitOfWork.MemberRepository
                  .GetMembersByRoleAsync((short)StaffRole.Manager);
                // lấy tất cả request bị ảnh hưởng
                var affectedRequests = sessions
                    .Select(s => s.RequestId)
                    .Distinct();

                var cancelledRequestIds = new List<long>();
                foreach (var requestId in affectedRequests)
                {
                    var requestEntity = await UnitOfWork.RequestRepository
                        .GetByIdWithSessionsAsync(requestId); // include Sessions

                    if (requestEntity == null) continue;

                    var sessionsOfRequest = requestEntity.Sessions;

                    // ===== LOGIC CŨ (GIỮ NGUYÊN) =====
                    var futureSessions = sessionsOfRequest
                        .Where(x => x.StartAt > now && x.Status != (short)SessionStatus.Cancelled)
                        .ToList();

					var managerIds = managers.Select(m => m.MemberId).ToList();
					var hasStartedSession = sessionsOfRequest.Any(s =>
                        s.Status == (short)SessionStatus.Ongoing ||
                        s.Status == (short)SessionStatus.Completed);
                    // ===== APPLY =====
                    if (!futureSessions.Any())
                    {
                        //  GIỮ NGUYÊN LOGIC CŨ
                        requestEntity.Status = hasStartedSession
                            ? (short)RequestStatus.Completed
                            : (short)RequestStatus.Cancelled;

                        requestEntity.UpdatedAt = now;
                        cancelledRequestIds.Add(requestEntity.RequestId);
                    }
                    else
                    {
                        var allSessions = sessionsOfRequest;

                        var allAssignedOrCancelled = allSessions.All(s =>
                            s.Status == (short)SessionStatus.Assigned ||
                            s.Status == (short)SessionStatus.Cancelled);

                        var allAssigningOrCancelled = allSessions.All(s =>
                            s.Status == (short)SessionStatus.Assigning ||
                            s.Status == (short)SessionStatus.Cancelled);

                        if (allAssignedOrCancelled)
                        {
                            requestEntity.Status = (short)RequestStatus.Published;
                            requestEntity.UpdatedAt = now;

							// ===== NOTIFICATION: REQUEST PUBLISHED =====
							try
							{
								// ===== NOTIFY ALL STAFF IN THIS REQUEST =====
								var listSessions = await UnitOfWork.SessionRepository
									.GetAllAsync(s => s.RequestId == requestEntity.RequestId);

								var sessionIds = sessions.Select(s => s.SessionId).ToList();

								var assignments = await UnitOfWork.AssignmentRepository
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

                await UnitOfWork.SaveChangesAsync();


                // 2. Log request nếu bị cancel toàn bộ
                foreach (var requestId in cancelledRequestIds.Distinct())
                {
                    var req = await UnitOfWork.RequestRepository
                        .GetByIdAsync(requestId);

                    if (req == null) continue;

                     var action = req.Status == (short)RequestStatus.Completed
                     ? "COMPLETE_REQUEST"
                     : "CANCEL_REQUEST";

                    await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                        member.UserId ?? throw new NotFoundException("UserId không tồn tại."),
                        (short)AuditEntityType.Request,
                        action,
                        req.Status == (short)RequestStatus.Completed
                            ? $"{actorName} đã hoàn thành yêu cầu \"{req.RequestCode}\" (Id: {req.RequestId}) do tất cả buổi còn lại đã bị huỷ"
                            : $"{actorName} đã hủy yêu cầu \"{req.RequestCode}\" (Id: {req.RequestId}) do tất cả buổi còn lại đã bị huỷ",
                        req.RequestId
                    );
                }   
                await UnitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();

                // ===== NOTIFICATION (NGOÀI TRANSACTION) =====
                try
                {
                    var notifyIds = new HashSet<long>();

                    // 1. Program Coordinator (từ các sessions bị cancel)
                    foreach (var session in sessions)
                    {
                        if (session.Request?.ProgramCoordinatorId != null)
                            notifyIds.Add(session.Request.ProgramCoordinatorId.Value);
                    }

                    // 2. Assignments đã bị cancel (chỉ những người thực sự tham gia)
                    foreach (var (assignment, originalStatus, originalRequestStatus) in assignmentsWithOriginalStatus)
                    {
                        // Luôn thông báo cho người phân công (vì họ đã tham gia vào việc phân công)
                        if (assignment.AssignedByMemberId.HasValue)
                            notifyIds.Add(assignment.AssignedByMemberId.Value);

                        // Chỉ thông báo cho staff khi:
                        // - Request ban đầu đã Published (đã công bố cho staff)
                        // - VÀ Assignment ban đầu đã Approved (staff đã được duyệt chính thức tham gia)
                        // Không notify assignments Pending (chưa được duyệt)
                        if (assignment.StaffMemberId.HasValue &&
                            originalRequestStatus == (short)RequestStatus.Published &&
                            originalStatus == (short)AssignmentStatus.Approved)
                        {
                            notifyIds.Add(assignment.StaffMemberId.Value);
                        }
                    }

                    // 3. Reservation owner (commented out)
                    //foreach (var session in sessions)
                    //{
                    //    if (session.Reservation?.CreatedByMemberId != null)
                    //    {
                    //        notifyIds.Add(session.Reservation.CreatedByMemberId.Value);
                    //    }
                    //}

                    // 4. Managers
                    foreach (var manager in managers)
                    {
                        notifyIds.Add(manager.MemberId);
                    }

                    // Không loại bỏ người hủy session - họ cũng cần nhận thông báo
                    // notifyIds.Remove(memberId);

                    // ===== BUILD MESSAGE =====
                    var firstSession = sessions.FirstOrDefault();
                    var requestCode = firstSession?.Request?.RequestCode ?? "N/A";

                    string sessionType = firstSession?.SubjectSessionId.HasValue == true
                        ? "Buổi học"
                        : firstSession?.EventSessionId.HasValue == true
                            ? "Buổi sự kiện"
                            : "Buổi";

                    // format danh sách session
                    var sessionInfos = sessions
                        .Select(s => $"{sessionType} thứ {s.SessionNo}")
                        .ToList();

                    var sessionText = string.Join(", ", sessionInfos);

                    // phân biệt 1 hay nhiều session
                    var message = sessions.Count == 1
                        ? $"{sessionType} thứ {firstSession.SessionNo} (yêu cầu {requestCode}) đã bị huỷ bởi {actorName}. " +
                          $"Các phân công và lịch liên quan đã được cập nhật. " +
                          $"Vui lòng kiểm tra lại công việc, lịch làm việc hoặc tài nguyên bạn đang phụ trách."
                        : $"Các {sessionType.ToLower()} {string.Join(", ", sessions.Select(s => $"thứ {s.SessionNo}"))} (yêu cầu {requestCode}) đã bị huỷ bởi {actorName}. " +
                          $"Các phân công và lịch liên quan đã được cập nhật. " +
                          $"Vui lòng kiểm tra lại công việc, lịch làm việc hoặc tài nguyên bạn đang phụ trách.";

                    string title = sessions.Count == 1
                        ? $"{sessionType} đã bị huỷ"
                        : $"Các {sessionType.ToLower()} đã bị huỷ";

                    // ===== SEND NOTIFICATION =====
                    if (notifyIds.Any())
                    {
                        await _notificationService.SendPushToMembersAsync(
                            memberIds: notifyIds.ToList(),
                            type: "SESSION",
                            title: title,
                            message: message
                        );
                    }

                    // ===== NOTIFICATION CHO REQUEST BỊ CANCEL/COMPLETE =====
                    var requestNotifyIds = new HashSet<long>();
                    foreach (var requestId in cancelledRequestIds.Distinct())
                    {
                        var req = await UnitOfWork.RequestRepository.GetByIdAsync(requestId);
                        if (req == null) continue;

                        // reset list cho từng request (tránh bị dồn)
                        requestNotifyIds.Clear();

                        // 1. Program Coordinator
                        if (req.ProgramCoordinatorId.HasValue)
                            requestNotifyIds.Add(req.ProgramCoordinatorId.Value);

                        // 2. Managers
                        foreach (var manager in managers)
                        {
                            requestNotifyIds.Add(manager.MemberId);
                        }

                        // Không loại bỏ người hủy - họ cũng cần nhận thông báo
                        // requestNotifyIds.Remove(memberId);

                        if (!requestNotifyIds.Any()) continue;

                        // ===== BUILD MESSAGE THEO STATUS =====
                        string titleRequest;
                        string messageRequest;
                        if (req.Status == (short)RequestStatus.Cancelled)
                        {
                            titleRequest = "Yêu cầu đã bị huỷ";

                            messageRequest = $"Yêu cầu {req.RequestCode} đã bị huỷ bởi {actorName}. " +
                                      $"Toàn bộ các buổi chưa diễn ra, phân công nhân sự và đơn yêu cầu thiết liên quan đã được huỷ. " +
                                      $"Vui lòng kiểm tra lại các nhiệm vụ, lịch làm việc hoặc tài nguyên bạn phụ trách!";
                        }
                        else if (req.Status == (short)RequestStatus.Completed)
                        {
                            titleRequest = "Yêu cầu đã hoàn thành";

                            messageRequest = $"Yêu cầu {req.RequestCode} đã hoàn thành. " +
                                      $"Vui lòng hãy vào kiểm tra thông tin!";
                        }
                        else
                        {
                            continue; // không gửi nếu không phải 2 trạng thái này
                        }

                        // ===== SEND =====
                        await _notificationService.SendPushToMembersAsync(
                            memberIds: requestNotifyIds.ToList(),
                            type: "REQUEST",
                            title: titleRequest,
                            message: messageRequest
                        );
                    }
                }
                catch (Exception ex)
                {
                    // Log notification error nhưng không throw (transaction đã commit thành công)
                    // TODO: Add proper logging here
                }

            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }
        public async Task<PagedResult<SessionBM>> GetPublishedSessionsForManagerAsync(
            int pageNumber,
            int pageSize)
        {
            if (pageNumber <= 0)
                pageNumber = 1;
            if (pageSize <= 0)
                pageSize = 10;

            var (entities, total) = await UnitOfWork.SessionRepository
                .GetPublishedAsync(pageNumber, pageSize);

            var items = _mapper.Map<IReadOnlyList<SessionBM>>(entities);
            var totalPages = (int)Math.Ceiling(total / (double)pageSize);

            return new PagedResult<SessionBM>
            {
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalItems = total,
                TotalPages = totalPages,
                Items = items
            };
        }

        public async Task<PagedResult<SessionBM>> GetPublishedSessionsForTeamLeaderAsync(
            long leaderMemberId,
            int pageNumber,
            int pageSize)
        {
            if (leaderMemberId <= 0)
                throw new ArgumentException("MemberId người dùng là bắt buộc.");

            var team = await UnitOfWork.TeamRepository.GetByLeaderMemberIdAsync(leaderMemberId);
            if (team == null)
                throw new ArgumentException("Bạn chưa được gán làm Team Leader của đội nào.");

            if (pageNumber <= 0)
                pageNumber = 1;
            if (pageSize <= 0)
                pageSize = 10;

            var (entities, total) = await UnitOfWork.SessionRepository
                .GetPublishedByTeamAsync(team.TeamId, pageNumber, pageSize);

            var items = _mapper.Map<IReadOnlyList<SessionBM>>(entities);
            var totalPages = (int)Math.Ceiling(total / (double)pageSize);

            return new PagedResult<SessionBM>
            {
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalItems = total,
                TotalPages = totalPages,
                Items = items
            };
        }

        public async Task<PagedResult<SessionBM>> GetPagedFilteredWithExtrasAsync(
            SessionBM filter,
            int pageNumber,
            int pageSize)
        {
            if (pageNumber <= 0) pageNumber = 1;
            if (pageSize <= 0) pageSize = 10;

            // Map SessionBM filter-only fields → SessionExtrasFilter (Repository DTO)
            var repoFilter = new SessionExtrasFilter
            {
                SessionId = filter.SessionId > 0 ? filter.SessionId : (long?)null,
                RequestId = filter.RequestId > 0 ? filter.RequestId : (long?)null,
                SessionNo = filter.SessionNo > 0 ? filter.SessionNo : (int?)null,
                Statuses = filter.FilterStatuses?.Select(s => (short)s).ToList(),
                SubjectSessionId = filter.SubjectSessionId,
                EventSessionId = filter.EventSessionId,
                BorrowingId = filter.BorrowingId,
                ReservationId = filter.ReservationId,
                Location = filter.Location,
                IsOnline = filter.IsOnline,
                TeamId = filter.FilterTeamId,
                MemberId = filter.FilterMemberId,
                ProgramCoordinatorId = filter.FilterProgramCoordinatorId,
                HasContract = filter.FilterHasContract,
                ContractMemberId = filter.FilterContractMemberId,
                StartAt = filter.StartAt > DateTime.MinValue ? filter.StartAt : (DateTime?)null,
                EndAt = filter.EndAt > DateTime.MinValue ? filter.EndAt : (DateTime?)null,
            };

            var (entities, total) = await UnitOfWork.SessionRepository
                .GetPagedFilteredWithExtrasAsync(repoFilter, pageNumber, pageSize);

            var items = _mapper.Map<IReadOnlyList<SessionBM>>(entities);

            return new PagedResult<SessionBM>
            {
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalItems = total,
                TotalPages = (int)Math.Ceiling(total / (double)pageSize),
                Items = items
            };
        }
    }
}
