using Microsoft.EntityFrameworkCore;
using STOMS.Repository.DBContext;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;

namespace STOMS.Repository.Repositories.Implementations;

public class WalletRepository : EntityRepository<Wallet>, IWalletRepository
{
    private readonly STOMSContext _dbContext;

    public WalletRepository(STOMSContext dbContext) : base(dbContext)
    {
        _dbContext = dbContext;
    }

    public override async Task<(IReadOnlyList<Wallet> Items, int Total)> GetPagedWithDetailsAsync(
        Wallet? filter,
        int pageNumber,
        int pageSize)
    {
        var query = _dbContext.Wallets
            .AsNoTracking()
            .Include(x => x.Member)
            .AsQueryable();

        if (filter != null)
        {
            if (filter.WalletId > 0)
            {
                query = query.Where(x => x.WalletId == filter.WalletId);
            }

            if (filter.MemberId > 0)
            {
                query = query.Where(x => x.MemberId == filter.MemberId);
            }

            if (!string.IsNullOrWhiteSpace(filter.WalletName))
            {
                var name = filter.WalletName.ToLower();
                query = query.Where(x => x.WalletName.ToLower().Contains(name));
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

            if (filter.UpdatedAt.HasValue)
            {
                var updatedDate = filter.UpdatedAt.Value.Date;
                query = query.Where(x => x.UpdatedAt.HasValue && x.UpdatedAt.Value.Date == updatedDate);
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

    public override async Task<Wallet> GetByIdWithDetailsAsync(long id)
    {
        // Include để trả về transactions của ví + member tạo transaction (created_by).
        return await _dbContext.Wallets
            .AsNoTracking()
            .Include(w => w.Member)
                .ThenInclude(m => m.User)
            .Include(w => w.Transactions)
                .ThenInclude(t => t.CreatedByNavigation)
                    .ThenInclude(m => m.User)
            .FirstOrDefaultAsync(w => w.WalletId == id);
    }
}

