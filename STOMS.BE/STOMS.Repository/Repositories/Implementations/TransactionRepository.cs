using Microsoft.EntityFrameworkCore;
using STOMS.Repository.DBContext;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;
using System.Collections.Generic;
using System.Linq;
using System;
using System.Threading.Tasks;

namespace STOMS.Repository.Repositories.Implementations;

public class TransactionRepository : EntityRepository<Transaction>, ITransactionRepository
{
    private readonly STOMSContext _dbContext;

    public TransactionRepository(STOMSContext dbContext) : base(dbContext)
    {
        _dbContext = dbContext;
    }

    public override async Task<Transaction> GetByIdWithDetailsAsync(long id)
    {
        return await _dbContext.Transactions
            .AsNoTracking()
            .Include(x => x.Wallet)
                .ThenInclude(w => w.Member)
            .Include(x => x.CreatedByNavigation)
            .Include(x => x.Contributions)
                .ThenInclude(c => c.Member)
                    .ThenInclude(m => m.User)
            .Include(x => x.Expenses)
                .ThenInclude(e => e.ApprovedByMember)
                    .ThenInclude(m => m.User)
            .Include(x => x.Expenses)
                .ThenInclude(e => e.TaskReport)
                    .ThenInclude(tr => tr.Session)
                        .ThenInclude(s => s.Request)
            .FirstOrDefaultAsync(x => x.TransactionId == id);
    }

    public override async Task<(IReadOnlyList<Transaction> Items, int Total)> GetPagedWithDetailsAsync(
        Transaction? filter,
        int pageNumber,
        int pageSize)
    {
        var query = _dbContext.Transactions
            .AsNoTracking()
            .Include(x => x.Wallet)
                .ThenInclude(w => w.Member)
            .Include(x => x.CreatedByNavigation)
            .Include(x => x.Contributions)
            .Include(x => x.Expenses)
            .AsQueryable();

        if (filter != null)
        {
            if (filter.TransactionId > 0)
            {
                query = query.Where(x => x.TransactionId == filter.TransactionId);
            }

            if (filter.WalletId > 0)
            {
                query = query.Where(x => x.WalletId == filter.WalletId);
            }

            if (filter.CreatedBy.HasValue && filter.CreatedBy > 0)
            {
                query = query.Where(x => x.CreatedBy == filter.CreatedBy);
            }

            if (filter.Amount > 0)
            {
                query = query.Where(x => x.Amount == filter.Amount);
            }

            if (filter.Transactiontype > 0)
            {
                query = query.Where(x => x.Transactiontype == filter.Transactiontype);
            }

            if (!string.IsNullOrWhiteSpace(filter.Description))
            {
                var desc = filter.Description.ToLower();
                query = query.Where(x =>
                    x.Description.ToLower().Contains(desc));
            }

            if (filter.TransactionDate.HasValue)
            {
                var date = filter.TransactionDate.Value.Date;
                query = query.Where(x =>
                    x.TransactionDate.HasValue &&
                    x.TransactionDate.Value.Date == date);
            }

            if (filter.CreatedAt.HasValue)
            {
                var createdDate = filter.CreatedAt.Value.Date;
                query = query.Where(x =>
                    x.CreatedAt.HasValue &&
                    x.CreatedAt.Value.Date == createdDate);
            }
        }

        var total = await query.CountAsync();

        var items = await query
            .OrderByDescending(x => x.TransactionId)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, total);
    }

    public async Task<List<Transaction>> GetTransactionsForExportAsync(DateTime? startAt, DateTime? endAt)
    {
        var query = _dbContext.Transactions
            .AsNoTracking()
            .Include(x => x.Wallet)
            .Include(x => x.CreatedByNavigation)
                .ThenInclude(m => m.User)
                .ThenInclude(u => u.Role)
            .Include(x => x.CreatedByNavigation)
                .ThenInclude(m => m.Team)
            // Expense → TaskReport → Session → Request (cho MÃ YÊU CẦU, BUỔI, TIÊU ĐỀ CÔNG VIỆC)
            .Include(x => x.Expenses)
                .ThenInclude(e => e.TaskReport)
                    .ThenInclude(tr => tr.Session)
                        .ThenInclude(s => s.Request)
            .Include(x => x.Expenses)
                .ThenInclude(e => e.TaskReport)
            // Contribution → Member (cho TÊN THÀNH VIÊN)
            .Include(x => x.Contributions)
                .ThenInclude(c => c.Member)
                    .ThenInclude(m => m.User)
                    .ThenInclude(u => u.Role)
            .Include(x => x.Contributions)
                .ThenInclude(c => c.Member)
                    .ThenInclude(m => m.Team)
            .OrderBy(x => x.Wallet.WalletName)
                .ThenByDescending(x => x.TransactionDate)
            .AsQueryable();

        if (startAt.HasValue)
            query = query.Where(x => x.TransactionDate >= startAt.Value);
        if (endAt.HasValue)
            query = query.Where(x => x.TransactionDate < endAt.Value.AddDays(1));

        return await query.ToListAsync();
    }

    public async Task<List<Wallet>> GetAllWalletsWithStatsAsync()
    {
        return await _dbContext.Wallets
            .AsNoTracking()
            .Include(w => w.Transactions)
                .ThenInclude(t => t.Contributions)
            .OrderBy(w => w.WalletName)
            .ToListAsync();
    }

    public async Task<(IReadOnlyList<Transaction> Items, int Total)> GetPagedWithDetailsByTransactionDateRangeAsync(
        Transaction? filter,
        DateTime? startAt,
        DateTime? endAt,
        int pageNumber,
        int pageSize)
    {
        var query = _dbContext.Transactions
            .AsNoTracking()
            .Include(x => x.Wallet)
                .ThenInclude(w => w.Member)
            .Include(x => x.CreatedByNavigation)
            .Include(x => x.Contributions)
            .Include(x => x.Expenses)
            .AsQueryable();

        if (filter != null)
        {
            if (filter.TransactionId > 0)
                query = query.Where(x => x.TransactionId == filter.TransactionId);

            if (filter.WalletId > 0)
                query = query.Where(x => x.WalletId == filter.WalletId);

            if (filter.CreatedBy.HasValue && filter.CreatedBy > 0)
                query = query.Where(x => x.CreatedBy == filter.CreatedBy);

            if (filter.Amount > 0)
                query = query.Where(x => x.Amount == filter.Amount);

            if (filter.Transactiontype > 0)
                query = query.Where(x => x.Transactiontype == filter.Transactiontype);

            if (!string.IsNullOrWhiteSpace(filter.Description))
            {
                var desc = filter.Description.ToLower();
                query = query.Where(x => x.Description.ToLower().Contains(desc));
            }
        }

        // Range filter theo transaction_date
        if (startAt.HasValue)
            query = query.Where(x => x.TransactionDate.HasValue && x.TransactionDate.Value >= startAt.Value);

        if (endAt.HasValue)
            query = query.Where(x => x.TransactionDate.HasValue && x.TransactionDate.Value <= endAt.Value);

        var total = await query.CountAsync();

        var items = await query
            .OrderByDescending(x => x.TransactionId)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, total);
    }
}

