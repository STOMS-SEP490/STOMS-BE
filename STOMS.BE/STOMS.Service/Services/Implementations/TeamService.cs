using AutoMapper;
using Microsoft.EntityFrameworkCore;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Implementations;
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

        public async Task<TeamDetailBM> GetTeamByMemberIdAsync(long memberId)
        {
            if (memberId <= 0)
                throw new ArgumentException("MemberId không hợp lệ");

            var member = await UnitOfWork.MemberRepository.GetByIdAsync(memberId);

            if (member == null)
                throw new ArgumentException("Member không tìm thấy");

            if (member.TeamId == null)
                throw new ArgumentException("Member không thuộc về team nào hết");

            var team = await UnitOfWork.TeamRepository.GetTeamDetailAsync(member.TeamId.Value);

            if (team == null)
                throw new ArgumentException("Team không tìm thấy");

            var result = new TeamDetailBM
            {
                TeamId = team.TeamId,
                TeamName = team.TeamName,

                Members = team.Members.Select(m => new TeamMemberBM
                {
                    MemberId = m.MemberId,
                    UserId = m.UserId,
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
                    Email = m.User.Email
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
    }
}
