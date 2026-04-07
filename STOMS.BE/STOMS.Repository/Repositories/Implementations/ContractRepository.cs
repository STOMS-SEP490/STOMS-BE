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
    public class ContractRepository : EntityRepository<Contract>, IContractRepository
    {
        private readonly STOMSContext _dbContext;

        public ContractRepository(STOMSContext dbContext) : base(dbContext)
        {
            _dbContext = dbContext;
        }

        public override async Task<(IReadOnlyList<Contract> Items, int Total)>
    GetPagedWithDetailsAsync(
        Contract? filter,
        int pageNumber,
        int pageSize)
        {
            var query = _dbContext.Contracts
                .AsNoTracking()
                .Include(x => x.Session)
                .ThenInclude(x => x.Request)
                .Include(x => x.Session)
                .ThenInclude(x => x.SubjectSession)
                .Include(x => x.Session)
                .ThenInclude(x => x.EventSession)
                .Include(x => x.CreatedByMember)
                .ThenInclude(x => x.User)
                .AsQueryable();

            if (filter != null)
            {
                // Filter theo CreatedByMemberId
                if (filter.CreatedByMemberId > 0)
                {
                    query = query.Where(x =>
                        x.CreatedByMemberId ==
                        filter.CreatedByMemberId);
                }

                // Filter theo SessionId
                if (filter.SessionId > 0)
                {
                    query = query.Where(x =>
                        x.SessionId == filter.SessionId);
                }

                // Filter theo ContractCode
                if (!string.IsNullOrWhiteSpace(filter.ContractCode))
                {
                    query = query.Where(x =>
                        x.ContractCode.ToLower()
                        .Contains(filter.ContractCode.ToLower()));
                }

                // Filter theo Amount
                if (filter.Amount.HasValue)
                {
                    query = query.Where(x =>
                        x.Amount == filter.Amount);
                }

                // Filter theo IsPaid
                if (filter.IsPaid.HasValue)
                {
                    query = query.Where(x =>
                        x.IsPaid == filter.IsPaid);
                }

                // Filter theo CreatedAt
                if (filter.CreatedAt.HasValue)
                {
                    query = query.Where(x =>
                        x.CreatedAt.HasValue &&
                        x.CreatedAt.Value.Date ==
                        filter.CreatedAt.Value.Date);
                }

                // Filter theo UpdatedAt
                if (filter.UpdatedAt.HasValue)
                {
                    query = query.Where(x =>
                        x.UpdatedAt.HasValue &&
                        x.UpdatedAt.Value.Date ==
                        filter.UpdatedAt.Value.Date);
                }
            }

            // Tổng record
            var total = await query.CountAsync();

            // Paging + sort mới nhất
            var items = await query
                .OrderByDescending(x => x.CreatedAt)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, total);
        }

        public async Task<(IReadOnlyList<Contract> Items, int Total)> GetPagedWithDetailsByCreatedAtRangeAsync(
            Contract? filter,
            DateTime? startAt,
            DateTime? endAt,
            int pageNumber,
            int pageSize)
        {
            var query = _dbContext.Contracts
                .AsNoTracking()
                .Include(x => x.Session)
                .ThenInclude(x => x.Request)
                .Include(x => x.Session)
                .ThenInclude(x => x.SubjectSession)
                .Include(x => x.Session)
                .ThenInclude(x => x.EventSession)
                .Include(x => x.CreatedByMember)
                .ThenInclude(x => x.User)
                .AsQueryable();

            if (filter != null)
            {
                if (filter.CreatedByMemberId > 0)
                    query = query.Where(x => x.CreatedByMemberId == filter.CreatedByMemberId);

                if (filter.SessionId > 0)
                    query = query.Where(x => x.SessionId == filter.SessionId);

                if (!string.IsNullOrWhiteSpace(filter.ContractCode))
                    query = query.Where(x => x.ContractCode.ToLower().Contains(filter.ContractCode.ToLower()));

                if (filter.Amount.HasValue)
                    query = query.Where(x => x.Amount == filter.Amount);

                if (filter.IsPaid.HasValue)
                    query = query.Where(x => x.IsPaid == filter.IsPaid);
            }

            // Range filter theo created_at
            if (startAt.HasValue)
                query = query.Where(x => x.CreatedAt.HasValue && x.CreatedAt.Value >= startAt.Value);

            if (endAt.HasValue)
                query = query.Where(x => x.CreatedAt.HasValue && x.CreatedAt.Value <= endAt.Value);

            var total = await query.CountAsync();

            var items = await query
                .OrderByDescending(x => x.CreatedAt)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, total);
        }

        public override async Task<Contract> GetByIdWithDetailsAsync(long id)
        {
            return await _dbContext.Contracts
                .Include(x => x.Session)
                .ThenInclude(x => x.Request)
                .Include(x => x.Session)
                .ThenInclude(x => x.SubjectSession)
                .Include(x => x.Session)
                .ThenInclude(x => x.EventSession)
                .Include(x => x.CreatedByMember)
                .ThenInclude(x => x.User)
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.ContractId == id);
        }
        public async Task<bool> IsContractCodeExistsAsync(string contractCode)
        {
            contractCode = contractCode.Trim();

            return await _dbContext.Contracts.AnyAsync(x =>
                x.ContractCode == contractCode);
        }

        public async Task<bool> ExistsByMemberAndSessionAsync(long sessionId, long memberId)
        {
            return await _dbContext.Contracts.AnyAsync(x =>
                x.SessionId == sessionId &&
                x.CreatedByMemberId == memberId);
        }

        public async Task<bool> IsContractCodeDuplicateAsync(long id, string contractCode)
        {
            contractCode = contractCode.Trim();

            return await _dbContext.Contracts.AnyAsync(x =>
                x.ContractId != id &&
                x.ContractCode == contractCode);
        }
    }
}
