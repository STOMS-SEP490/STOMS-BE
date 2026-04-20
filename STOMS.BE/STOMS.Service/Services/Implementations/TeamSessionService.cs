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

        public TeamSessionService(IUnitOfWork unitOfWork, IMapper mapper)
            : base(unitOfWork, mapper)
        {
            _mapper = mapper;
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
                foreach (var entity in entities)
                {
                    await UnitOfWork.TeamSessionRepository.AddAsync(entity);
                }

                await UnitOfWork.SaveChangesAsync();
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

            // 5. Validate số lượng
            if (items.Any(x =>
             (x.TasRequired ?? 0) < 0 ||
             (x.TasRequired ?? 0) == 0))
            {
                throw new ArgumentException(
                    "Mỗi đội phải có ít nhất 1 sinh viên và số lượng sinh viên không được âm.");
            }




            var teamMemberCounts = await UnitOfWork.TeamRepository.GetTeamMemberCountsAsync(teamIds);

            foreach (var item in items)
            {
                var team = teamMemberCounts[item.TeamId];

                var requiredTas = item.TasRequired ?? 0;

                if (team.Tas < requiredTas)
                    throw new ArgumentException(
                        $"Đội {item.TeamId} không đủ sinh viên. Yêu cầu: {requiredTas}, hiện có: {team.Tas}");
            }

            // 1. Validate session

            if (items.Any(x => x.SessionId <= 0))
                throw new ArgumentException("Buổi tổ chức không hợp lệ.");

            var session = await UnitOfWork.SessionRepository.GetByIdAsync(sessionId);
            if (session == null)
                throw new ArgumentException("Buổi tổ chức này không tồn tại");

            // 2. Không cho tạo nếu đã có TeamSession
            var hasExisting = await UnitOfWork.TeamSessionRepository
                .CountBySessionAsync(sessionId) > 0;

            if (hasExisting)
                throw new ArgumentException(
                    "Buổi này đã có đội được phân công. Vui lòng cập nhật hoặc xóa trước khi gán lại.");

            var sessionTasRequired = session.TasRequired ?? 0;

            var totalTas = items.Sum(x => x.TasRequired ?? 0);

            if (totalTas != sessionTasRequired)
                throw new ArgumentException(
                    $"Tổng số sinh viên ({totalTas}) của các đội phải bằng tổng số sinh viên được yêu cầu cho buổi này ({sessionTasRequired}).");

            var existingTeamSessions = await UnitOfWork.TeamSessionRepository
                .GetBySessionAsync(sessionId);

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
                if (existingTeamSessions.Any())
                {
                    foreach (var ts in existingTeamSessions)
                    {
                        UnitOfWork.TeamSessionRepository.Delete(ts);
                    }
                }

                foreach (var entity in entities)
                {
                    await UnitOfWork.TeamSessionRepository.AddAsync(entity);
                }

                await UnitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();

                return _mapper.Map<IReadOnlyList<TeamSessionBM>>(entities);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }
    }
}
