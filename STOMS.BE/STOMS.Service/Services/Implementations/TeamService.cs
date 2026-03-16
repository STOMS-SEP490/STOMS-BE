using AutoMapper;
using Microsoft.EntityFrameworkCore;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;
using STOMS.Repository.UnitOfWork;
using STOMS.Service.BussinessModel;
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

        public TeamService(IUnitOfWork unitOfWork, IMapper mapper)
            : base(unitOfWork, mapper)
        {
            _mapper = mapper;
        }

        protected override IEntityRepository<Team> GetRepository()
            => UnitOfWork.TeamRepository;

        public async Task<TeamBM?> AssignLeaderAsync(long teamId, long leaderMemberId)
        {
            var team = await UnitOfWork.TeamRepository.GetByIdAsync(teamId, trackChanges: true);
            if (team == null)
                return null;

            var member = await UnitOfWork.MemberRepository.GetByIdAsync(leaderMemberId);
            if (member == null)
                throw new ArgumentException($"Thành viên {leaderMemberId} không tồn tại.");
            
            if (member.User.RoleId != 2)
                throw new ArgumentException($"Người dùng phải là leader để được gán.");
            
            if (member.TeamId != null && member.TeamId != teamId)
                throw new ArgumentException($"Thành viên {leaderMemberId} phải thuộc team {teamId} trước khi được gán làm leader.");

            
            member.TeamId = teamId;
            team.LeaderMemberId = leaderMemberId;
            team.UpdatedAt = VietnamTimeHelper.Now();
            UnitOfWork.TeamRepository.Update(team);
            await UnitOfWork.SaveChangesAsync();

            return await GetByIdAsync(teamId, includeDetails: true);
        }

        public async Task AddMembersAsync(long teamId, IReadOnlyList<long> memberIds)
        {
            if (memberIds == null || memberIds.Count == 0)
                return;

            var team = await UnitOfWork.TeamRepository.GetByIdAsync(teamId);
            if (team == null)
                throw new ArgumentException($"Team {teamId} không tồn tại.");

            foreach (var memberId in memberIds.Distinct())
            {
                var member = await UnitOfWork.MemberRepository.GetByIdAsync(memberId, trackChanges: true);
                if (member == null)
                    throw new ArgumentException($"Thành viên {memberId} không tồn tại.");

                member.TeamId = teamId;
                member.UpdatedAt = VietnamTimeHelper.Now();
                UnitOfWork.MemberRepository.Update(member);
            }

            await UnitOfWork.SaveChangesAsync();
        }

        public async Task RemoveMembersAsync(IReadOnlyList<long> memberIds)
        {
            if (memberIds == null || memberIds.Count == 0)
                return;

            foreach (var memberId in memberIds.Distinct())
            {
                var member = await UnitOfWork.MemberRepository.GetByIdAsync(memberId, trackChanges: true);
                if (member == null)
                    throw new ArgumentException($"Thành viên {memberId} không tồn tại.");

                member.TeamId = null;
                member.UpdatedAt = VietnamTimeHelper.Now();
                UnitOfWork.MemberRepository.Update(member);
            }

            await UnitOfWork.SaveChangesAsync();
        }
    }
}
