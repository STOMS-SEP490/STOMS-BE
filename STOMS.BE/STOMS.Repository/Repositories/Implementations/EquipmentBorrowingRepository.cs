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
    public class EquipmentBorrowingRepository : EntityRepository<EquipmentBorrowing>, IEquipmentBorrowingRepository
    {
        private readonly STOMSContext _dbContext;

        public EquipmentBorrowingRepository(STOMSContext dbContext) : base(dbContext)
        {
            _dbContext = dbContext;
        }
        public override async Task<(IReadOnlyList<EquipmentBorrowing> Items, int Total)>
    GetPagedWithDetailsAsync(
        EquipmentBorrowing? filter,
        int pageNumber,
        int pageSize)
        {
            var query = _dbContext.EquipmentBorrowings
                .AsNoTracking()
                .Include(x => x.Borrowing)
                .Include(x => x.Equipment)
                .Include(x => x.ReceivedByMember)
                .AsQueryable();

            if (filter != null)
            {
                // Filter theo EquipmentBorrowingId
                if (filter.EquipmentBorrowingId > 0)
                {
                    query = query.Where(x =>
                        x.EquipmentBorrowingId ==
                        filter.EquipmentBorrowingId);
                }

                // Filter theo BorrowingId
                if (filter.BorrowingId > 0)
                {
                    query = query.Where(x =>
                        x.BorrowingId == filter.BorrowingId);
                }

                // Filter theo EquipmentId
                if (filter.EquipmentId > 0)
                {
                    query = query.Where(x =>
                        x.EquipmentId == filter.EquipmentId);
                }

                // Filter theo Status (SMALLINT enum)
                if (filter.Status > 0)
                {
                    query = query.Where(x =>
                        x.Status == filter.Status);
                }

                // Filter theo CheckoutAt
                if (filter.CheckoutAt.HasValue)
                {
                    query = query.Where(x =>
                        x.CheckoutAt.HasValue &&
                        x.CheckoutAt.Value.Date ==
                        filter.CheckoutAt.Value.Date);
                }

                // Filter theo CheckinAt
                if (filter.CheckinAt.HasValue)
                {
                    query = query.Where(x =>
                        x.CheckinAt.HasValue &&
                        x.CheckinAt.Value.Date ==
                        filter.CheckinAt.Value.Date);
                }

                // Filter theo ReceivedByMemberId
                if (filter.ReceivedByMemberId.HasValue &&
                    filter.ReceivedByMemberId > 0)
                {
                    query = query.Where(x =>
                        x.ReceivedByMemberId ==
                        filter.ReceivedByMemberId);
                }
            }

            // Tổng record
            var total = await query.CountAsync();

            // Paging + sort mới nhất checkout
            var items = await query
                .OrderByDescending(x => x.CheckoutAt)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, total);
        }
        public async Task<bool> IsEquipmentBorrowedAsync(long equipmentId)
        {
            return await _dbContext.EquipmentBorrowings.AnyAsync(x =>
                x.EquipmentId == equipmentId &&
                x.Status == 1);
        }

        public async Task<List<EquipmentBorrowing>> GetBorrowingConflictsAsync(
    List<long> equipmentIds,
    DateTime startAt,
    DateTime endAt)
        {
            return await _dbContext.EquipmentBorrowings
                .Include(b => b.Equipment)
                .Include(b => b.Borrowing)
                .Where(b =>
                    equipmentIds.Contains(b.EquipmentId) &&
                    b.Status == 1 &&
                    b.CheckoutAt < endAt &&
                    b.Borrowing.ReturnedDueDate > startAt)
                .ToListAsync();
        }

        public async Task<IReadOnlyList<EquipmentBorrowing>> GetByBorrowingIdAsync(long borrowingId)
        {
            return await _dbContext.EquipmentBorrowings
                .AsNoTracking()
                .Include(eb => eb.Equipment)
                .Where(eb => eb.BorrowingId == borrowingId)
                .ToListAsync();
        }
    }
}
