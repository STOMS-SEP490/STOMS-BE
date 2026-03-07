using AutoMapper;
using Microsoft.EntityFrameworkCore;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;
using STOMS.Repository.UnitOfWork;
using STOMS.Service.BussinessModel;
using STOMS.Service.Common;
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

        public SessionService(IUnitOfWork unitOfWork, IMapper mapper)
            : base(unitOfWork, mapper)
        {
            _mapper = mapper;
        }

        protected override IEntityRepository<Session> GetRepository()
            => UnitOfWork.SessionRepository;

        public override async Task<bool> DeleteAsync(long id)
        {
            var session = await UnitOfWork.DbContext.Sessions
                .AsNoTracking()
                .Include(s => s.Request)
                .FirstOrDefaultAsync(s => s.SessionId == id);

            if (session == null)
                return false;

            if (session.Request != null &&
                session.Request.Status == (short)RequestStatus.Completed)
                throw new System.ArgumentException(
                    "Không thể xóa phiên khi yêu cầu đã hoàn thành. Hãy xóa cả yêu cầu nếu cần.");

            await using var transaction =
                await UnitOfWork.DbContext.Database.BeginTransactionAsync();

            try
            {
                var result = await base.DeleteAsync(id);
                await transaction.CommitAsync();
                return result;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<IReadOnlyList<SuitableTeamSuggestionBM>> SuggestSuitableTeamsAsync(long sessionId)
        {
            var session = await UnitOfWork.SessionRepository.GetByIdWithTopicAndSkillDataAsync(sessionId);
            if (session == null)
                return Array.Empty<SuitableTeamSuggestionBM>();

            IReadOnlyList<long> topicIds = null;
            IReadOnlyList<long> skillIds;

            if (session.EventSessionId.HasValue && session.EventSession != null)
            {
                var eventSession = session.EventSession;
                var topics = eventSession.EventSessionTopics?
                    .Where(est => est.IsActive)
                    .Select(est => est.TopicId)
                    .ToList();
                topicIds = topics != null && topics.Count > 0 ? topics : null;
                var skills = eventSession.EventSessionSkills?
                    .Where(ess => ess.IsActive)
                    .Select(ess => ess.SkillId)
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
                    .ToList();
                skillIds = skills ?? (IReadOnlyList<long>)Array.Empty<long>();
            }
            else
            {
                skillIds = Array.Empty<long>();
            }

            var teams = await UnitOfWork.TeamRepository.GetTeamsWithMembersAndSkillsAsync(topicIds);
            var requiredSkillSet = skillIds.Count > 0 ? new HashSet<long>(skillIds) : null;
            const string teacherRoleName = "Teacher";
            const string taRoleName = "TA";

            var result = new List<SuitableTeamSuggestionBM>();
            foreach (var team in teams)
            {
                var members = team.Members ?? new List<Member>();
                int matchingSkillTeacherCount = 0;
                int matchingSkillTaCount = 0;

                if (requiredSkillSet != null && requiredSkillSet.Count > 0)
                {
                    foreach (var member in members)
                    {
                        var memberSkillIds = member.MemberSkills?
                            .Where(ms => ms.IsActive)
                            .Select(ms => ms.SkillId)
                            .ToHashSet() ?? new HashSet<long>();
                        if (!memberSkillIds.Overlaps(requiredSkillSet))
                            continue;
                        var roleName = member.User?.Role?.RoleName?.Trim() ?? string.Empty;
                        if (string.Equals(roleName, teacherRoleName, StringComparison.OrdinalIgnoreCase))
                            matchingSkillTeacherCount++;
                        else if (string.Equals(roleName, taRoleName, StringComparison.OrdinalIgnoreCase))
                            matchingSkillTaCount++;
                    }
                }
                else
                {
                    foreach (var member in members)
                    {
                        var roleName = member.User?.Role?.RoleName?.Trim() ?? string.Empty;
                        if (string.Equals(roleName, teacherRoleName, StringComparison.OrdinalIgnoreCase))
                            matchingSkillTeacherCount++;
                        else if (string.Equals(roleName, taRoleName, StringComparison.OrdinalIgnoreCase))
                            matchingSkillTaCount++;
                    }
                }

                var memberItems = members
                    .Select(m => _mapper.Map<MemberSuggestionItemBM>(m))
                    .ToList();
                var leaderItem = team.LeaderMember != null
                    ? _mapper.Map<MemberSuggestionItemBM>(team.LeaderMember)
                    : null;

                result.Add(new SuitableTeamSuggestionBM
                {
                    TeamId = team.TeamId,
                    TeamName = team.TeamName ?? string.Empty,
                    LeaderMemberId = team.LeaderMemberId,
                    CreatedAt = team.CreatedAt,
                    UpdatedAt = team.UpdatedAt,
                    Leader = leaderItem,
                    Members = memberItems,
                    MatchingSkillTeacherCount = matchingSkillTeacherCount,
                    MatchingSkillTaCount = matchingSkillTaCount
                });
            }

            return result
                .OrderByDescending(x => x.MatchingSkillTeacherCount + x.MatchingSkillTaCount)
                .ToList();
        }
    }
}
