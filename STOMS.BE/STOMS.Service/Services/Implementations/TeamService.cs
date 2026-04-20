using AutoMapper;
using Microsoft.EntityFrameworkCore;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Implementations;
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
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Implementations
{
    public class TeamService : CrudService<Team, TeamBM>, ITeamService
    {
        private readonly IMapper _mapper;
        private readonly INotificationService _notificationService;

        public TeamService(IUnitOfWork unitOfWork, IMapper mapper, INotificationService notificationService)
            : base(unitOfWork, mapper)
        {
            _mapper = mapper;
            _notificationService = notificationService;
        }

        protected override IEntityRepository<Team> GetRepository()
            => UnitOfWork.TeamRepository;

        public override async Task<TeamBM> GetByIdAsync(long id, bool includeDetails = true)
        {
            var entity = includeDetails
                ? await UnitOfWork.TeamRepository.GetByIdWithDetailsAsync(id)
                : await UnitOfWork.TeamRepository.GetByIdAsync(id);

            if (entity == null)
                return null;

            var bm = _mapper.Map<TeamBM>(entity);

            // TotalMembers phải khớp DB: chỉ tính member có user hoạt động
            bm.TotalMembers = await UnitOfWork.MemberRepository.CountActiveUsersByTeamIdAsync(bm.TeamId);

            return bm;
        }

        public override async Task<PagedResult<TeamBM>> GetPagedFilteredAsync(
            TeamBM filter,
            int pageNumber,
            int pageSize)
        {
            var result = await base.GetPagedFilteredAsync(filter, pageNumber, pageSize);
            foreach (var item in result.Items)
            {
                item.TotalMembers =
                    await UnitOfWork.MemberRepository.CountActiveUsersByTeamIdAsync(item.TeamId);
            }

            return result;
        }

        //public async Task<TeamBM?> AssignLeaderAsync(long teamId, long leaderMemberId)
        //{
        //    var team = await UnitOfWork.TeamRepository.GetByIdAsync(teamId, trackChanges: true);
        //    if (team == null)
        //        return null;

        //    var member = await UnitOfWork.MemberRepository.GetByIdAsync(leaderMemberId);
        //    if (member == null)
        //        throw new NotFoundException($"Thành viên {leaderMemberId} không tồn tại.");

        //    if (member.User.RoleId != 2)
        //        throw new ArgumentException($"Người dùng phải là leader để được gán.");

        //    if (member.TeamId != null && member.TeamId != teamId)
        //        throw new ArgumentException($"Thành viên {leaderMemberId} phải thuộc team {teamId} trước khi được gán làm leader.");


        //    member.TeamId = teamId;
        //    team.LeaderMemberId = leaderMemberId;
        //    team.UpdatedAt = VietnamTimeHelper.Now();
        //    UnitOfWork.TeamRepository.Update(team);
        //    await UnitOfWork.SaveChangesAsync();

        //    return await GetByIdAsync(teamId, includeDetails: true);
        //}

        public async Task AddMembersAsync(long teamId, IReadOnlyList<long> memberIds, long actorMemberId)
        {
            if (memberIds == null || memberIds.Count == 0)
                return;

            if (teamId <= 0)
                throw new ArgumentException("TeamId không hợp lệ.");

            if (memberIds.Any(x => x <= 0))
                throw new ArgumentException("MemberIds không hợp lệ.");

            var now = VietnamTimeHelper.Now();

            // ===== GET TEAM =====
            var team = await UnitOfWork.TeamRepository.GetByIdAsync(teamId);
            if (team == null)
                throw new NotFoundException($"Nhóm với Id {teamId} không tồn tại.");

            // ===== GET ACTOR =====
            var actor = await UnitOfWork.MemberRepository.GetByIdAsync(actorMemberId);
            if (actor == null)
                throw new NotFoundException("Người thực hiện không tồn tại.");
            var actorName = actor.FullName ?? "Unknown";

            var members = new List<Member>();
            var addedMembersLog = new List<string>();

            // ===== VALIDATE ALL (atomic) =====
            foreach (var memberId in memberIds.Distinct())
            {
                var member = await UnitOfWork.MemberRepository
                    .GetByIdAsync(memberId, trackChanges: true);

                if (member == null)
                    throw new NotFoundException($"Thành viên {memberId} không tồn tại.");

                // thuộc team khác → chặn
                //if (member.TeamId != null && member.TeamId != teamId)
                //    throw new ArgumentException($"Thành viên {member.FullName} {member.MemberId} đã thuộc team khác.");

                // Member có thể chưa gắn user (UserId = null).
                // Chỉ validate user tồn tại/active/role khi UserId != null.
                if (member.UserId.HasValue)
                {
                    if (member.User == null)
                        throw new ArgumentException($"Không tìm thấy thông tin tài khoản của thành viên {member.FullName}.");

                    if (!member.User.IsActive)
                        throw new ArgumentException($"Tài khoản của thành viên {member.FullName} đang bị khóa hoặc không hoạt động.");

                    //  CHẶN ROLE KHÔNG HỢP LỆ (chỉ áp dụng khi có user)
                    if (member.User.RoleId != (short)StaffRole.Teacher && member.User.RoleId != (short)StaffRole.Ta)
                        throw new ArgumentException($"Chỉ được thêm Teacher hoặc TA. Member {member.FullName} không hợp lệ.");
                }

                //  thuộc chính team này → bỏ qua
                if (member.TeamId == teamId)
                    continue;

                members.Add(member);
            }

            // ===== UPDATE =====
            foreach (var member in members)
            {
                member.TeamId = teamId;
                member.UpdatedAt = now;
                UnitOfWork.MemberRepository.Update(member);

                addedMembersLog.Add($"{member.FullName} (ID: {member.MemberId})");
            }

            if (members.Any())
            {
                // Notification: gửi sau khi commit
                var addedMemberIds = members.Select(m => m.MemberId).ToList();
                var notifyLeaderId = team.LeaderMemberId;
                var teamName = team.TeamName;

                await using var transaction = await UnitOfWork.BeginTransactionAsync();
                try
                {
                    // ===== AUDIT LOG =====
                    var membersText = string.Join(", ", addedMembersLog);

                    await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                        actor.UserId ?? throw new NotFoundException("UserId không tồn tại."),
                        (short)AuditEntityType.Team,
                        "ADD_TEAM_MEMBERS",
                        $"{actorName} đã thêm các thành viên [{membersText}] vào nhóm {teamName}(Id: {teamId})",
                        teamId
                    );

                    await UnitOfWork.SaveChangesAsync();
                    await transaction.CommitAsync();
                }
                catch
                {
                    try { await transaction.RollbackAsync(); } catch { }
                    throw;
                }

                // ===== SEND NOTIFICATIONS (after commit) =====
                await _notificationService.SendPushToMembersAsync(
                    memberIds: addedMemberIds,
                    type: "TEAM",
                    title: "Bạn đã được thêm vào nhóm",
                    message: $"{actorName} đã thêm bạn vào nhóm '{teamName}' (ID: {teamId}). Hãy vào kiểm tra thông tin nhóm bạn!"
                );

                if (notifyLeaderId.HasValue)
                {
                    await _notificationService.SendPushToMembersAsync(
                        memberIds: new List<long> { notifyLeaderId.Value },
                        type: "TEAM",
                        title: "Nhóm của bạn có thành viên mới",
                        message: $"{actorName} đã thêm thành viên mới vào nhóm '{teamName}' (ID: {teamId}) mà bạn đang quản lý. Hãy vào kiểm tra thông tin nhóm bạn!"
                    );
                }
            }
        }

        public async Task RemoveMembersAsync(IReadOnlyList<long> memberIds, long actorMemberId)
        {
            if (memberIds == null || memberIds.Count == 0)
                return;

            var now = VietnamTimeHelper.Now();

            // ===== GET ACTOR =====
            var actor = await UnitOfWork.MemberRepository.GetByIdAsync(actorMemberId);
            if (actor == null)
                throw new NotFoundException("Người thực hiện không tồn tại.");
            var actorName = actor.FullName ?? "Unknown";

            var removedMembers = new List<string>();

            foreach (var memberId in memberIds.Distinct())
            {
                var member = await UnitOfWork.MemberRepository
                    .GetByIdAsync(memberId, trackChanges: true);
                // ===== BỎ QUA NẾU KHÔNG CÓ TEAM =====
                if (member.TeamId == null)
                    continue;

                var oldTeamId = member.TeamId;
                var memberName = member.FullName;

                // ===== CHECK LEADER =====
                var team = await UnitOfWork.TeamRepository
                    .GetByIdAsync(oldTeamId.Value, trackChanges: true);
                var isLeader = team != null && team.LeaderMemberId == member.MemberId;
                var roleText = isLeader ? " (TeamLeader)" : "(Member)";
                if (team != null && team.LeaderMemberId == member.MemberId)
                {
                    team.LeaderMemberId = null;
                    team.UpdatedAt = now;
                    UnitOfWork.TeamRepository.Update(team);
                }

                // ===== UPDATE =====
                member.TeamId = null;
                member.UpdatedAt = now;
                UnitOfWork.MemberRepository.Update(member);



                // ===== AUDIT LOG =====
                await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                    actor.UserId ?? throw new NotFoundException("UserId không tồn tại."),
                    (short)AuditEntityType.Team,
                    "REMOVE_TEAM_MEMBER",
                    $"{actorName} đã xóa thành viên {memberName}{roleText} (ID: {member.MemberId}) khỏi team (TeamId: {oldTeamId})",
                   oldTeamId
                );
            }

            await UnitOfWork.SaveChangesAsync();
        }

        public async Task<TeamDetailBM> GetTeamByMemberIdAsync(long memberId)
        {
            if (memberId <= 0)
                throw new ArgumentException("MemberId không hợp lệ");

            var member = await UnitOfWork.MemberRepository.GetByIdAsync(memberId);

            if (member == null)
                throw new NotFoundException("Member không tìm thấy");

            if (member.TeamId == null)
                throw new ArgumentException("Member không thuộc về team nào hết");

            var team = await UnitOfWork.TeamRepository.GetTeamDetailAsync(member.TeamId.Value);

            if (team == null)
                throw new NotFoundException("Team không tìm thấy");

            var result = new TeamDetailBM
            {
                TeamId = team.TeamId,
                TeamName = team.TeamName,

                Members = team.Members
                .Where(m => m.UserId.HasValue && m.User != null)
                .Select(m => new TeamMemberBM
                {
                    MemberId = m.MemberId,
                    UserId = m.UserId!.Value,
                    TeamId = m.TeamId,
                    RoleId = m.User.RoleId,
                    AvatarUrl = m.AvatarUrl,
                    FullName = m.FullName,
                    Phone = m.Phone,
                    Address = m.Address,
                    Cin = m.Cin,
                    BankCode = m.BankCode,
                    BankName = m.BankName,
                    TaxNumber = m.TaxNumber,
                    Email = m.Email ?? m.User.Email
                }).ToList(),

                Topics = team.TeamTopics
                .Where(x => x.IsActive)
                .Select(t => new TeamTopicItemBM
                {
                    TopicId = t.TopicId,
                    TopicName = t.Topic.TopicName
                }).ToList()
            };

            return result;
        }

        public async Task<bool> DeleteAsync(long teamId, long actorMemberId)
        {
            if (teamId <= 0)
                throw new ArgumentException("TeamId không hợp lệ.");

            var team = await UnitOfWork.TeamRepository
                .GetByIdAsync(teamId, trackChanges: true);

            if (team == null)
                return false;

            // ===== CHECK TEAM CÓ MEMBER KHÔNG =====
            var hasMembers = await UnitOfWork.MemberRepository.HasMembersAsync(teamId);

            if (hasMembers)
                throw new ConflictException("Không thể xóa team khi vẫn còn thành viên.");

            // ===== GET ACTOR =====
            var actor = await UnitOfWork.MemberRepository.GetByIdAsync(actorMemberId);
            if (actor == null)
                throw new NotFoundException("Người thực hiện không tồn tại.");
            var actorName = actor.FullName ?? "Unknown";

            // ===== REMOVE =====
            UnitOfWork.TeamRepository.Delete(team);

            // ===== AUDIT LOG =====
            await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                actor.UserId ?? throw new NotFoundException("UserId không tồn tại."),
                (short)AuditEntityType.Team,
                "DELETE_TEAM",
                $"{actorName} đã xóa team (ID: {team.TeamId}, Name: '{team.TeamName}')",
                team.TeamId
            );

            await UnitOfWork.SaveChangesAsync();

            return true;
        }

        public async Task<TeamBM> CreateAsync(TeamBM model, long actorMemberId)
        {
            if (string.IsNullOrWhiteSpace(model.TeamName))
                throw new ArgumentException("Tên nhóm không được để trống.");

            var now = VietnamTimeHelper.Now();

            // ===== CHECK TEAM NAME DUPLICATE =====
            var isExist = await UnitOfWork.TeamRepository.IsTeamNameExistsAsync(model.TeamName);

            if (isExist)
                throw new ConflictException("Tên nhóm đã tồn tại.");

            // ===== GET ACTOR =====
            var actor = await UnitOfWork.MemberRepository.GetByIdWithDetailsAsync(actorMemberId);
            if (actor == null)
                throw new NotFoundException("Người thực hiện không tồn tại.");

            var actorName = actor.FullName ?? "Unknown";

            // ===== VALIDATE LEADER =====
            Member? leader = null;

            if (model.LeaderMemberId.HasValue)
            {
                leader = await UnitOfWork.MemberRepository
                    .GetByIdAsync(model.LeaderMemberId.Value, trackChanges: true);

                if (leader == null)
                    throw new NotFoundException("Trưởng nhóm không tồn tại.");

                // không phải team leader
                var leaderUser = await UnitOfWork.UserRepository.GetByIdAsync(leader.UserId);

                if (leaderUser == null || leaderUser.RoleId != (long)StaffRole.TeamLeader)
                    throw new ArgumentException("Trưởng nhóm phải có role TeamLeader.");

            }

            // Notification: gửi sau khi commit
            long? notifyLeaderId = null;
            string notifyMessage = "";

            await using var transaction = await UnitOfWork.BeginTransactionAsync();
            try
            {
                // ===== CREATE TEAM =====
                var team = new Team
                {
                    TeamName = model.TeamName,
                    LeaderMemberId = model.LeaderMemberId,
                    CreatedAt = now,
                    UpdatedAt = now
                };

                await UnitOfWork.TeamRepository.AddAsync(team);
                await UnitOfWork.SaveChangesAsync(); // lấy TeamId

                // ===== ASSIGN LEADER TO TEAM =====
                if (leader != null)
                {
                    // Nếu member đang là leader team khác, set team cũ LeaderMemberId = null
                    // và chuyển các assignment (status 1, 3) do leader này tạo sang assigned_by = null
                    if (leader.TeamId.HasValue)
                    {
                        var oldTeamId = leader.TeamId.Value;
                        var oldTeam = await UnitOfWork.TeamRepository.GetByIdAsync(oldTeamId, trackChanges: true);
                        if (oldTeam != null && oldTeam.LeaderMemberId == leader.MemberId)
                        {
                            oldTeam.LeaderMemberId = null;
                            oldTeam.UpdatedAt = now;
                            UnitOfWork.TeamRepository.Update(oldTeam);
                        }

                        // Reassign các assignment của team cũ do leader tạo (status 1, 3) → null
                        await UnitOfWork.AssignmentRepository.ReassignAssignedByMemberForTeamAsync(
                            oldTeamId,
                            leader.MemberId,
                            newAssignedByMemberId: null,
                            new short[] { 1, 3 });
                    }
                    leader.TeamId = team.TeamId;
                    leader.UpdatedAt = now;
                    UnitOfWork.MemberRepository.Update(leader);

                    notifyLeaderId = leader.MemberId;
                    notifyMessage = $"{actorName} đã gán bạn làm trưởng nhóm cho nhóm '{team.TeamName}' (ID: {team.TeamId}). Hãy vào kiểm tra thông tin nhóm!";
                }

                string description;
                if (leader != null)
                {
                    description = $"{actorName} đã tạo team (ID: {team.TeamId}, Name: '{team.TeamName}', LeaderName: {leader.FullName}(Id: {leader.MemberId}))";
                }
                else
                {
                    description = $"{actorName} đã tạo team (ID: {team.TeamId}, Name: '{team.TeamName}')";
                }

                await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                    actor.UserId ?? throw new NotFoundException("UserId không tồn tại."),
                    (short)AuditEntityType.Team,
                    "CREATE_TEAM",
                    description,
                    team.TeamId
                );

                await UnitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();

                // ===== SEND NOTIFICATION TO NEW LEADER (after commit) =====
                if (notifyLeaderId.HasValue)
                {
                    await _notificationService.SendPushToMembersAsync(
                        memberIds: new List<long> { notifyLeaderId.Value },
                        type: "TEAM",
                        title: "Bạn đã được gán làm Trưởng Nhóm",
                        message: notifyMessage
                    );
                }

                return _mapper.Map<TeamBM>(team);
            }
            catch
            {
                try { await transaction.RollbackAsync(); } catch { }
                throw;
            }
        }

        public async Task<TeamBM?> UpdateAsync(long teamId, TeamBM model, long actorMemberId)
        {
            if (teamId <= 0)
                throw new ArgumentException("TeamId không hợp lệ.");

            if (string.IsNullOrWhiteSpace(model.TeamName))
                throw new ArgumentException("TeamName không được để trống.");

            var now = VietnamTimeHelper.Now();

            // ===== GET TEAM =====
            var team = await UnitOfWork.TeamRepository.GetByIdAsync(teamId, trackChanges: true);
            if (team == null)
                throw new NotFoundException("Team không tìm thấy.");

            // ===== CHECK DUPLICATE NAME =====
            var isExist = await UnitOfWork.TeamRepository
                .IsTeamNameExistsAsync(model.TeamName, teamId);

            if (isExist)
                throw new ConflictException("TeamName đã tồn tại.");

            // ===== GET ACTOR =====
            var actor = await UnitOfWork.MemberRepository.GetByIdWithDetailsAsync(actorMemberId);
            if (actor == null)
                throw new NotFoundException("Người thực hiện không tồn tại.");
            var actorName = actor.FullName ?? "Unknown";

            // ===== LƯU GIÁ TRỊ CŨ =====
            var oldName = team.TeamName;
            var oldLeaderId = team.LeaderMemberId;
            // ===== VALIDATE LEADER =====
            Member? newLeader = null;

            if (model.LeaderMemberId.HasValue)
            {
                newLeader = await UnitOfWork.MemberRepository
                    .GetByIdAsync(model.LeaderMemberId.Value, trackChanges: true);

                if (newLeader == null)
                    throw new NotFoundException("Truởng nhóm không tồn tại.");

                // phải có role TeamLeader
                var leaderUser = await UnitOfWork.UserRepository.GetByIdAsync(newLeader.UserId);
                if (leaderUser == null || leaderUser.RoleId != (long)StaffRole.TeamLeader)
                    throw new ArgumentException("Leader phải có role TeamLeader.");
            }

            // ===== CHECK CÓ THAY ĐỔI =====
            bool isChanged =
                oldName != model.TeamName ||
                oldLeaderId != model.LeaderMemberId;

            if (!isChanged)
                return _mapper.Map<TeamBM>(team);

            // Notification: gửi sau khi commit
            long? notifyLeaderId = null;
            string notifyMessage = "";

            await using var transaction = await UnitOfWork.BeginTransactionAsync();
            try
            {
            // ===== UPDATE TEAM NAME =====
            team.TeamName = model.TeamName.Trim();
            team.UpdatedAt = now;

            // ===== HANDLE LEADER =====
            if (oldLeaderId != model.LeaderMemberId)
            {
                // remove leader cũ khỏi team
                if (oldLeaderId.HasValue)
                {
                    var oldLeader = await UnitOfWork.MemberRepository
                        .GetByIdAsync(oldLeaderId.Value, trackChanges: true);

                    if (oldLeader != null)
                    {
                        oldLeader.TeamId = null;
                        oldLeader.UpdatedAt = now;
                        UnitOfWork.MemberRepository.Update(oldLeader);
                    }
                }

                // set leader mới
                if (newLeader != null)
                {
                    // Nếu member này đang là leader của team khác, xoá leader cũ
                    if (newLeader.TeamId.HasValue && newLeader.TeamId != teamId)
                    {
                        var oldTeam = await UnitOfWork.TeamRepository.GetByIdAsync(newLeader.TeamId.Value, trackChanges: true);
                        if (oldTeam != null && oldTeam.LeaderMemberId == newLeader.MemberId)
                        {
                            oldTeam.LeaderMemberId = null;
                            oldTeam.UpdatedAt = now;
                            UnitOfWork.TeamRepository.Update(oldTeam);
                        }
                    }

                    newLeader.TeamId = teamId;
                    newLeader.UpdatedAt = now;
                    UnitOfWork.MemberRepository.Update(newLeader);

                    team.LeaderMemberId = newLeader.MemberId;

                    // ===== REASSIGN ASSIGNMENTS: assignment của team hiện tại do leader cũ tạo (status 1, 3) → chuyển sang leader mới =====
                    if (oldLeaderId.HasValue)
                    {
                        await UnitOfWork.AssignmentRepository.ReassignAssignedByMemberForTeamAsync(
                            teamId,
                            oldLeaderId.Value,
                            newLeader.MemberId,
                            new short[] { 1, 3 });
                    }
                }
                else
                {
                    // xoá leader
                    team.LeaderMemberId = null;
                }
            }

            UnitOfWork.TeamRepository.Update(team);

            // ===== BUILD CHANGE LOG =====
            var changes = new List<string>();

            if (oldName != model.TeamName)
                changes.Add($"TeamName: từ '{oldName}' thành '{model.TeamName}'");

            if (oldLeaderId != model.LeaderMemberId)
            {
                changes.Add($"LeaderMemberId: từ '{oldLeaderId}' thành '{model.LeaderMemberId}'");
            }

            var changeLog = string.Join("; ", changes);

            // ===== AUDIT LOG =====
            await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                actor.UserId ?? throw new NotFoundException("UserId không tồn tại."),
                (short)AuditEntityType.Team,
                "UPDATE_TEAM",
                $"{actorName} đã cập nhật team {model.TeamName}(ID: {team.TeamId}). Thay đổi: {changeLog}",
                team.TeamId
            );

            // ===== PREPARE NOTIFICATION =====
            if (oldLeaderId != model.LeaderMemberId && newLeader != null)
            {
                // Case 1: leader mới được gán
                notifyLeaderId = newLeader.MemberId;
                notifyMessage = $"{actorName} đã gán bạn làm trưởng nhóm cho nhóm '{team.TeamName}' (ID: {team.TeamId}). Hãy vào kiểm tra thông tin nhóm!";
            }
            else if (oldLeaderId.HasValue && oldName != model.TeamName)
            {
                // Case 2: chỉ đổi tên team, gửi cho leader hiện tại
                notifyLeaderId = oldLeaderId.Value;
                notifyMessage = $"{actorName} đã cập nhật tên nhóm thành '{team.TeamName}' (ID: {team.TeamId}) mà bạn đang làm trưởng nhóm. Hãy vào kiểm tra thông tin nhóm!";
            }

            await UnitOfWork.SaveChangesAsync();
            await transaction.CommitAsync();

            // ===== SEND NOTIFICATION (after commit) =====
            if (notifyLeaderId.HasValue)
            {
                await _notificationService.SendPushToMembersAsync(
                    memberIds: new List<long> { notifyLeaderId.Value },
                    type: "TEAM",
                    title: "Cập nhật thông tin nhóm",
                    message: notifyMessage
                );
            }

            return _mapper.Map<TeamBM>(team);
            }
            catch
            {
                try { await transaction.RollbackAsync(); } catch { }
                throw;
            }
        }

        public async Task<TeamBM?> GetTeamsByTokenAsync(long id, List<long>? roles)
        {
            var team = await UnitOfWork.TeamRepository.GetByIdWithDetailsAsync(id);

            if (team == null)
                return null;

            var teamBM = _mapper.Map<TeamBM>(team);
            // TotalMembers phải khớp DB: chỉ tính member có user hoạt động
            teamBM.TotalMembers = await UnitOfWork.MemberRepository.CountActiveUsersByTeamIdAsync(teamBM.TeamId);

            if (roles == null || !roles.Any())
                return teamBM;

            // Chỉ cho phép filter theo RoleId của member: 4 (Teacher) hoặc 5 (TA/Sinh viên theo yêu cầu).
            var allowedRoleIds = new HashSet<long> { (long)StaffRole.Teacher, (long)StaffRole.Ta };
            var requestedRoleIds = roles.Distinct().ToList();
            var invalidRoleIds = requestedRoleIds.Where(r => !allowedRoleIds.Contains(r)).ToList();
            if (invalidRoleIds.Any())
                throw new ArgumentException($"RoleId không hợp lệ: {string.Join(", ", invalidRoleIds)}");

            var filteredMembers = team.Members
                .Where(m => m.RoleId.HasValue && requestedRoleIds.Contains(m.RoleId.Value))
                .ToList();

            teamBM.Members = _mapper.Map<List<MemberBM>>(filteredMembers);

            return teamBM;
        }
    }
}
