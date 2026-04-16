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
    public class EquipmentRepository : EntityRepository<Equipment>, IEquipmentRepository
    {
        private readonly STOMSContext _dbContext;

        public EquipmentRepository(STOMSContext dbContext) : base(dbContext)
        {
            _dbContext = dbContext;
        }

        public override async Task<(IReadOnlyList<Equipment> Items, int Total)>
    GetPagedWithDetailsAsync(
        Equipment? filter,
        int pageNumber,
        int pageSize)
        {
            var query = _dbContext.Equipment
                .AsNoTracking()
                .Include(x => x.Category)
                //.Include(x => x.EquipmentReservations)
                .AsQueryable();

            if (filter != null)
            {
                // Filter theo EquipmentId
                //if (filter.EquipmentId > 0)
                //{
                //    query = query.Where(x =>
                //        x.EquipmentId == filter.EquipmentId);
                //}

                // Filter theo CategoryId
                if (filter.CategoryId > 0)
                {
                    query = query.Where(x =>
                        x.CategoryId == filter.CategoryId);
                }

                // Filter theo EquipmentName
                if (!string.IsNullOrWhiteSpace(filter.EquipmentName))
                {
                    query = query.Where(x =>
                        x.EquipmentName.ToLower()
                        .Contains(filter.EquipmentName.ToLower()));
                }

                // Filter theo EquipmentCode
                if (!string.IsNullOrWhiteSpace(filter.EquipmentCode))
                {
                    query = query.Where(x =>
                        x.EquipmentCode.ToLower()
                        .Contains(filter.EquipmentCode.ToLower()));
                }

                // Filter theo SponsoredBy
                if (!string.IsNullOrWhiteSpace(filter.SponsoredBy))
                {
                    query = query.Where(x =>
                        x.SponsoredBy.ToLower()
                        .Contains(filter.SponsoredBy.ToLower()));
                }


                // Filter theo Status (SMALLINT enum)
                if (filter.Status > 0)
                {
                    query = query.Where(x =>
                        x.Status == filter.Status);
                }

                // Filter theo Description
                if (!string.IsNullOrWhiteSpace(filter.Description))
                {
                    query = query.Where(x =>
                        x.Description.ToLower()
                        .Contains(filter.Description.ToLower()));
                }

                // Filter theo CreatedAt
                if (filter.CreatedAt.HasValue)
                {
                    query = query.Where(x =>
                        x.CreatedAt.HasValue &&
                        x.CreatedAt.Value.Date ==
                        filter.CreatedAt.Value.Date);
                }
            }

            // Tổng record
            var total = await query.CountAsync();

            // Paging + sort newest
            var items = await query
                .OrderByDescending(x => x.CreatedAt)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, total);
        }

        public override async Task<Equipment> GetByIdWithDetailsAsync(long id)
        {
            return await _dbContext.Equipment
                .Include(e => e.Category)
                .Include(e => e.EquipmentBorrowings)
                    .ThenInclude(eb => eb.Borrowing)
                .Include(e => e.EquipmentBorrowings)
                    .ThenInclude(eb => eb.Borrowing)
                        .ThenInclude(b => b.BorrowedByMember)
                .Include(e => e.EquipmentBorrowings)
                    .ThenInclude(eb => eb.Borrowing)
                        .ThenInclude(b => b.LentByMember)
                .Include(e => e.EquipmentBorrowings)
                    .ThenInclude(eb => eb.Borrowing)
                        .ThenInclude(b => b.Sessions)
                            .ThenInclude(s => s.Request)
                .Include(e => e.EquipmentBorrowings)
                    .ThenInclude(eb => eb.ReceivedByMember)
                .Include(e => e.EquipmentReservations)
                    .ThenInclude(r => r.Reservation)
                        .ThenInclude(res => res.CreatedByMember)
                .Include(e => e.EquipmentReservations)
                    .ThenInclude(r => r.Reservation)
                        .ThenInclude(res => res.Sessions)
                            .ThenInclude(s => s.Request)
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.EquipmentId == id);
        }
        public async Task<List<long>> GetExistingEquipmentIdsAsync(List<long> equipmentIds)
        {
            return await _dbContext.Equipment
                .Where(e => equipmentIds.Contains(e.EquipmentId))
                .Select(e => e.EquipmentId)
                .ToListAsync();
        }

        public async Task<List<Equipment>> GetBorrowedEquipmentsAsync(List<long> equipmentIds)
        {
            return await _dbContext.EquipmentBorrowings
                .Where(x => equipmentIds.Contains(x.EquipmentId) &&
                            x.Status == 1)
                .Select(x => x.Equipment)
                .Distinct()
                .ToListAsync();
        }

        public async Task<List<Equipment>> GetInvalidEquipmentAsync(List<long> equipmentIds)
        {
            return await _dbContext.Equipment
                .Where(e =>
                    equipmentIds.Contains(e.EquipmentId) &&
                    e.Status != 1)
                .ToListAsync();
        }

        public async Task<List<Equipment>> GetByIdsAsync(List<long> equipmentIds)
        {
            return await _dbContext.Equipment
                .Where(e => equipmentIds.Contains(e.EquipmentId))
                .ToListAsync();
        }

        public async Task<bool> ExistsByCodeAsync(string equipmentCode)
        {

            return await _dbContext.Equipment.AnyAsync(x =>
                x.EquipmentCode == equipmentCode);
        }
        public async Task<bool> IsCodeDuplicateAsync(long equipmentId, string equipmentCode)
        {

            return await _dbContext.Equipment.AnyAsync(x =>
                x.EquipmentId != equipmentId &&
                x.EquipmentCode == equipmentCode);
        }

        public IQueryable<Equipment> GetQuery()
        {
            return _dbContext.Equipment
                .AsNoTracking()
                  .Include(eb => eb.Category)
                .AsQueryable();
        }

        public async Task<List<Equipment>> GetInvalidEquipmentsAsync(List<long> equipmentIds)
        {
            return await _dbContext.Equipment
                .Where(e =>
                    equipmentIds.Contains(e.EquipmentId) &&
                    e.Status != 1 &&
                    e.Status != 2)
                .ToListAsync();
        }

        public async Task<bool> IsCategoryInUseAsync(long categoryId)
        {
            return await _dbContext.Equipment
                .AnyAsync(x => x.CategoryId == categoryId);
        }
    }
}
