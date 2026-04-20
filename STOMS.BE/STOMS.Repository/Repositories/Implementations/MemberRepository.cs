using Microsoft.EntityFrameworkCore;
using STOMS.Repository.DBContext;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Repository.Repositories.Implementations
{
    public class MemberRepository : EntityRepository<Member>, IMemberRepository
    {
        private readonly STOMSContext _dbContext;

        public MemberRepository(STOMSContext dbContext) : base(dbContext)
        {
            _dbContext = dbContext;
        }

        public override async Task<Member?> GetByIdWithDetailsAsync(long id)
        {
            return await _dbContext.Members
                .AsNoTracking()
                .Include(x => x.User)
                .Include(x => x.Team)
                 .ThenInclude(x => x.LeaderMember)
                .Include(x => x.MemberSkills)
                .ThenInclude(x => x.Skill)
                .FirstOrDefaultAsync(x => x.MemberId == id);
        }

        public override async Task<(IReadOnlyList<Member> Items, int Total)>
GetPagedWithDetailsAsync(
    Member? filter,
    int pageNumber,
    int pageSize)
        {
            var query = _dbContext.Members
                .AsNoTracking()
                .Include(x => x.User)
                .Include(x => x.Team)
                .AsQueryable();

            if (filter != null)
            {
                // ===== ID =====
                if (filter.MemberId > 0)
                {
                    query = query.Where(x =>
                        x.MemberId == filter.MemberId);
                }

                if (filter.UserId > 0)
                {
                    query = query.Where(x =>
                        x.UserId == filter.UserId);
                }

                if (filter.TeamId > 0)
                {
                    query = query.Where(x =>
                        x.TeamId == filter.TeamId);
                }

                if (filter.RoleId > 0)
                {
                    query = query.Where(x => x.RoleId == filter.RoleId);
                }

                // ===== String contains =====
                if (!string.IsNullOrWhiteSpace(filter.FullName))
                {
                    query = query.Where(x =>
                        x.FullName.ToLower()
                        .Contains(filter.FullName.ToLower()));
                }

                if (!string.IsNullOrWhiteSpace(filter.Phone))
                {
                    query = query.Where(x =>
                        x.Phone.Contains(filter.Phone));
                }

                if (!string.IsNullOrWhiteSpace(filter.Address))
                {
                    query = query.Where(x =>
                        x.Address.ToLower()
                        .Contains(filter.Address.ToLower()));
                }

                if (!string.IsNullOrWhiteSpace(filter.Cin))
                {
                    query = query.Where(x =>
                        x.Cin.Contains(filter.Cin));
                }

                if (!string.IsNullOrWhiteSpace(filter.BankCode))
                {
                    query = query.Where(x =>
                        x.BankCode.Contains(filter.BankCode));
                }

                if (!string.IsNullOrWhiteSpace(filter.BankName))
                {
                    query = query.Where(x =>
                        x.BankName.ToLower()
                        .Contains(filter.BankName.ToLower()));
                }

                if (!string.IsNullOrWhiteSpace(filter.TaxNumber))
                {
                    query = query.Where(x =>
                        x.TaxNumber.Contains(filter.TaxNumber));
                }

                // ===== Date =====
                if (filter.CreatedAt.HasValue)
                {
                    query = query.Where(x =>
                        x.CreatedAt.HasValue &&
                        x.CreatedAt.Value.Date ==
                        filter.CreatedAt.Value.Date);
                }

                if (filter.UpdatedAt.HasValue)
                {
                    query = query.Where(x =>
                        x.UpdatedAt.HasValue &&
                        x.UpdatedAt.Value.Date ==
                        filter.UpdatedAt.Value.Date);
                }
            }

            // ===== Total =====
            var total = await query.CountAsync();

            // ===== Paging + Sort =====
            var items = await query
                .OrderByDescending(x => x.CreatedAt)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, total);
        }

        public Task<Member?> GetByUserIdAsync(long userId)
        {
            return _dbContext.Members
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.UserId == userId);
        }

        public Task<Member?> GetByEmailAsync(string email, bool trackChanges = false)
        {
            if (string.IsNullOrWhiteSpace(email))
                return Task.FromResult<Member?>(null);

            email = email.Trim();
            var normalized = email.ToLower();

            var query = _dbContext.Members.AsQueryable();
            if (!trackChanges)
                query = query.AsNoTracking();

            return query.FirstOrDefaultAsync(m => m.Email.ToLower() == normalized);
        }
        public async Task<bool> ExistsByIdAsync(long memberId)
        {
            return await _dbContext.Members
                .AnyAsync(x => x.MemberId == memberId);
        }
        public async Task<Member?> GetByIdAsync(long memberId)
        {
            return await _dbContext.Members
                .Include(m => m.User)
                    .ThenInclude(u => u.Role)
                .FirstOrDefaultAsync(x => x.MemberId == memberId);
        }

        public async Task<IReadOnlyList<Member>> GetTeamMembersWithSkillsAsync(long teamId, long roleId)
        {
            return await _dbContext.Members
                .AsNoTracking()
                .Where(m => m.TeamId == teamId && m.RoleId == roleId && m.User != null && m.User.IsActive)
                .Include(m => m.User)
                    .ThenInclude(u => u.Role)
                .Include(m => m.MemberSkills)
                    .ThenInclude(ms => ms.Skill)
                .ToListAsync();
        }

        public async Task<IReadOnlyList<Member>> GetMembersWithSkillsByRoleAsync(long roleId)
        {
            return await _dbContext.Members
                .AsNoTracking()
                .Include(m => m.User)
                    .ThenInclude(u => u.Role)
                .Include(m => m.MemberSkills)
                    .ThenInclude(ms => ms.Skill)
                .Where(m => m.RoleId == roleId
                            && m.User != null
                            && m.User.IsActive)
                .ToListAsync();
        }


        public async Task<(List<Session> Sessions, int TotalItems)> GetMemberTeachingScheduleAsync(
                 long memberId,
                 DateTime? fromDate,
                 DateTime? toDate,
                 string? keyword,
                 List<short>? statuses,
                 int pageNumber,
                 int pageSize)
        {
            var query = _dbContext.Assignments
                        .AsNoTracking()
                        .Where(a =>
                            a.StaffMemberId == memberId &&
                            a.Status == 2 &&
                            (
                                a.Session.Request.Status == 5 ||
                                a.Session.Request.Status == 6 ||
                                a.Session.Request.Status == 7
                            ))
                        .Include(a => a.Session)
                            .ThenInclude(s => s.Request)
                        .Include(a => a.Session)    
                            .ThenInclude(s => s.SubjectSession)
                        .Include(a => a.Session)
                            .ThenInclude(s => s.EventSession)
                        .Include(a => a.Session)
                            .ThenInclude(s => s.Assignments)
                                .ThenInclude(x => x.StaffMember)
                                    .ThenInclude(m => m.User)
                        .Include(a => a.Session)
                            .ThenInclude(s => s.Assignments)
                                .ThenInclude(x => x.StaffMember)
                                    .ThenInclude(m => m.Team)
                        .Select(a => a.Session)
                        .AsQueryable();

            // Filter Date
            if (fromDate.HasValue)
                query = query.Where(s => s.StartAt >= fromDate.Value);

            if (toDate.HasValue)
                query = query.Where(s => s.StartAt <= toDate.Value);

            // Filter Status
            if (statuses != null && statuses.Any())
            {
                query = query.Where(s => statuses.Contains(s.Status));
            }

            // Filter Keyword
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                keyword = keyword.Trim();

                query = query.Where(s =>
                    s.Request.RequestCode.Contains(keyword) ||
                    s.Request.RequestName.Contains(keyword) ||
                    (s.SubjectSession != null && s.SubjectSession.Title.Contains(keyword)) ||
                    (s.EventSession != null && s.EventSession.Title.Contains(keyword)));
            }

            var totalItems = await query.CountAsync();

            var sessions = await query
                .OrderBy(s => s.StartAt)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (sessions, totalItems);
        }

        public async Task<bool> IsPhoneDuplicateAsync(long memberId, string phone)
        {
            if (string.IsNullOrWhiteSpace(phone))
                return false;

            phone = phone.Trim();

            return await _dbContext.Members
                .AsNoTracking()
                .AnyAsync(x => x.Phone == phone && x.MemberId != memberId);
        }

        public async Task<bool> IsCinDuplicateAsync(long memberId, string cin)
        {
            if (string.IsNullOrWhiteSpace(cin))
                return false;

            cin = cin.Trim();

            return await _dbContext.Members
                .AsNoTracking()
                .AnyAsync(x => x.Cin == cin && x.MemberId != memberId);
        }

        public async Task<bool> HasMembersAsync(long teamId)
        {
            if (teamId <= 0)
                return false;

            return await _dbContext.Members
                .AsNoTracking()
                .AnyAsync(m => m.TeamId == teamId);
        }

        public async Task<int> CountByTeamIdAsync(long teamId)
        {
            if (teamId <= 0)
                return 0;

            return await _dbContext.Members
                .AsNoTracking()
                .CountAsync(m => m.TeamId == teamId);
        }

        public async Task<int> CountActiveUsersByTeamIdAsync(long teamId)
        {
            if (teamId <= 0)
                return 0;

            return await _dbContext.Members
                .AsNoTracking()
                .CountAsync(m =>
                    m.TeamId == teamId &&
                    m.UserId.HasValue &&
                    m.User != null &&
                    m.User.IsActive);
        }

        public async Task<List<Member>> GetMembersByRoleAsync(long roleId)
        {
            return await _dbContext.Members
                .AsNoTracking()
                .Include(m => m.User)
                .Where(m => m.User != null
                            && m.User.RoleId == roleId
                            && m.User.IsActive)
                .ToListAsync();
        }

        public async Task<List<(long MemberId, long UserId)>> GetActiveUserIdsByMemberIdsAsync(List<long> memberIds)
        {
            return await _dbContext.Members
                .Include(m => m.User)
                .AsNoTracking()
                .Where(m => memberIds.Contains(m.MemberId) &&
                            m.UserId.HasValue &&
                            m.User != null &&
                            m.User.IsActive)
                .Select(m => new ValueTuple<long, long>(m.MemberId, m.UserId!.Value))
                .ToListAsync();
        }
    }

}
