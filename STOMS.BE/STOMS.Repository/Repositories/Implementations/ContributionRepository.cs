using Microsoft.EntityFrameworkCore;
using STOMS.Repository.DBContext;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;

namespace STOMS.Repository.Repositories.Implementations;

public class ContributionRepository : EntityRepository<Contribution>, IContributionRepository
{
    private readonly STOMSContext _dbContext;

    public ContributionRepository(STOMSContext dbContext) : base(dbContext)
    {
        _dbContext = dbContext;
    }

    public override Task<Contribution> GetByIdWithDetailsAsync(long id)
    {
        return _dbContext.Contributions
            .Include(x => x.Member)
            .Include(x => x.Transaction)
            .FirstOrDefaultAsync(x => x.ContributionId == id);
    }

    public async Task<List<Contribution>> GetContributionsForExportAsync(DateTime? startAt, DateTime? endAt)
    {
        var query = _dbContext.Contributions
            .AsNoTracking()
            .Include(x => x.Member)
                .ThenInclude(m => m.User)
                .ThenInclude(u => u.Role)
            .Include(x => x.Member)
                .ThenInclude(m => m.Team)
            .Include(x => x.Transaction)
                .ThenInclude(t => t.Wallet)
            .OrderByDescending(x => x.Transaction.TransactionDate)
            .AsQueryable();

        if (startAt.HasValue)
            query = query.Where(x => x.Transaction.TransactionDate >= startAt.Value);

        if (endAt.HasValue)
            query = query.Where(x => x.Transaction.TransactionDate < endAt.Value.AddDays(1));

        return await query.ToListAsync();
    }

    public override async Task<(IReadOnlyList<Contribution> Items, int Total)> GetPagedWithDetailsAsync(
        Contribution? filter,
        int pageNumber,
        int pageSize)
    {
        var query = _dbContext.Contributions
            .AsNoTracking()
            .Include(x => x.Member)
            .Include(x => x.Transaction)
            .AsQueryable();

        if (filter != null)
        {
            if (filter.ContributionId > 0)
            {
                query = query.Where(x => x.ContributionId == filter.ContributionId);
            }

            if (filter.MemberId > 0)
            {
                query = query.Where(x => x.MemberId == filter.MemberId);
            }

            if (filter.TransactionId > 0)
            {
                query = query.Where(x => x.TransactionId == filter.TransactionId);
            }

            if (filter.Amount.HasValue && filter.Amount > 0)
            {
                query = query.Where(x => x.Amount == filter.Amount);
            }

            if (!string.IsNullOrWhiteSpace(filter.Description))
            {
                var desc = filter.Description.ToLower();
                query = query.Where(x => x.Description.ToLower().Contains(desc));
            }

            if (filter.CreatedAt.HasValue)
            {
                var createdDate = filter.CreatedAt.Value.Date;
                query = query.Where(x => x.CreatedAt.HasValue && x.CreatedAt.Value.Date == createdDate);
            }
        }

        var total = await query.CountAsync();

        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, total);
    }
}

