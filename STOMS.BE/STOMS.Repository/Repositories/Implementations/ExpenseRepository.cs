using Microsoft.EntityFrameworkCore;
using STOMS.Repository.DBContext;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;

namespace STOMS.Repository.Repositories.Implementations;

public class ExpenseRepository : EntityRepository<Expense>, IExpenseRepository
{
    private readonly STOMSContext _dbContext;

    public ExpenseRepository(STOMSContext dbContext) : base(dbContext)
    {
        _dbContext = dbContext;
    }

    public override Task<Expense> GetByIdWithDetailsAsync(long id)
    {
        return _dbContext.Expenses
             .Include(x => x.TaskReport)
                        .ThenInclude(x => x.Member).Include(x => x.ApprovedByMember)
            .Include(x => x.Transaction)
             .Include(x => x.TaskReport)
             .ThenInclude(x => x.Request)
            .Include(x => x.TaskReport)
                         .ThenInclude(x => x.Session)
            .FirstOrDefaultAsync(x => x.ExpenseId == id);
    }

    public async Task<(IReadOnlyList<Expense> Items, int Total)> GetPagedWithDetailsAsync(
        Expense? filter,
           DateTime? startAt,
            DateTime? endAt,
        int pageNumber,
        int pageSize)
    {
        var query = _dbContext.Expenses
            .AsNoTracking()
            .Include(x => x.TaskReport)
                        .ThenInclude(x => x.Member)
            .Include(x => x.ApprovedByMember)
            .Include(x => x.Transaction)
            .AsQueryable();

        if (filter != null)
        {
            if (filter.ExpenseId > 0)
            {
                query = query.Where(x => x.ExpenseId == filter.ExpenseId);
            }

            if (filter.TaskReportId.HasValue && filter.TaskReportId > 0)
            {
                query = query.Where(x => x.TaskReportId == filter.TaskReportId);
            }

            if (filter.TransactionId.HasValue && filter.TransactionId > 0)
            {
                query = query.Where(x => x.TransactionId == filter.TransactionId);
            }

            if (filter.ApprovedByMemberId.HasValue && filter.ApprovedByMemberId > 0)
            {
                query = query.Where(x => x.ApprovedByMemberId == filter.ApprovedByMemberId);
            }

            if (filter.Amount.HasValue && filter.Amount > 0)
            {
                query = query.Where(x => x.Amount == filter.Amount);
            }

            if (filter.Status > 0)
            {
                query = query.Where(x => x.Status == filter.Status);
            }

            if (!string.IsNullOrWhiteSpace(filter.Description))
            {
                var desc = filter.Description.ToLower();
                query = query.Where(x => x.Description.ToLower().Contains(desc));
            }

            if (!string.IsNullOrWhiteSpace(filter.RejectReason))
            {
                var reason = filter.RejectReason.ToLower();
                query = query.Where(x => x.RejectReason.ToLower().Contains(reason));
            }

            if (filter.ApprovedAt.HasValue)
            {
                var date = filter.ApprovedAt.Value.Date;
                query = query.Where(x =>
                    x.ApprovedAt.HasValue &&
                    x.ApprovedAt.Value.Date == date);
            }

            if (filter.CreatedAt.HasValue)
            {
                query = query.Where(x => x.CreatedAt == filter.CreatedAt);
            }

            if (startAt.HasValue)
            {
                query = query.Where(x => x.CreatedAt >= startAt);
            }

            if (endAt.HasValue)
            {
                query = query.Where(x => x.CreatedAt <= endAt);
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

