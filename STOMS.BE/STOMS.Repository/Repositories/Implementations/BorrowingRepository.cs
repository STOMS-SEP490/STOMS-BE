using Microsoft.EntityFrameworkCore;
using STOMS.Repository.DBContext;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;

namespace STOMS.Repository.Repositories.Implementations
{
    public class BorrowingRepository : EntityRepository<Borrowing>, IBorrowingRepository
    {
        private readonly STOMSContext _dbContext;

        public BorrowingRepository(STOMSContext dbContext) : base(dbContext)
        {
            _dbContext = dbContext;
        }

        public override async Task<(IReadOnlyList<Borrowing> Items, int Total)>
    GetPagedWithDetailsAsync(
        Borrowing? filter,
        int pageNumber,
        int pageSize)
        {
            var query = _dbContext.Borrowings
            .AsNoTracking()
            .Include(x => x.BorrowedByMember)
                .ThenInclude(x => x.Team)
            .Include(x => x.BorrowedByMember)
                .ThenInclude(x => x.User)
             .Include(x => x.EquipmentBorrowings)
            .Include(x => x.LentByMember)
                .ThenInclude(x => x.Team)
            .Include(x => x.LentByMember)
                .ThenInclude(x => x.User)

            .AsQueryable();

            if (filter != null)
            {
                // Filter theo BorrowingId
                //if (filter.BorrowingId > 0)
                //    query = query.Where(x =>
                //        x.BorrowingId == filter.BorrowingId);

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

                // Filter theo Note
                if (!string.IsNullOrWhiteSpace(filter.Note))
                {
                    query = query.Where(x =>
                        x.Note.ToLower()
                        .Contains(filter.Note.ToLower()));
                }

                // Filter theo BorrowedByMemberId
                if (filter.BorrowedByMemberId > 0)
                    query = query.Where(x =>
                        x.BorrowedByMemberId ==
                        filter.BorrowedByMemberId);

                // Filter theo LentByMemberId
                if (filter.LentByMemberId > 0)
                    query = query.Where(x =>
                        x.LentByMemberId ==
                        filter.LentByMemberId);

                // Filter theo ReturnedDueDate
                if (filter.ReturnedDueDate.HasValue)
                {
                    query = query.Where(x =>
                        x.ReturnedDueDate.HasValue &&
                        x.ReturnedDueDate.Value.Date ==
                        filter.ReturnedDueDate.Value.Date);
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

        public async Task<(IReadOnlyList<Borrowing> Items, int Total)> GetPagedWithDetailsAsync(
            Borrowing? filter,
            long? equipmentId,
            int pageNumber,
            int pageSize)
        {
            var query = _dbContext.Borrowings
                .AsNoTracking()
                .Include(x => x.BorrowedByMember).ThenInclude(x => x.Team)
                .Include(x => x.BorrowedByMember).ThenInclude(x => x.User)
                .Include(x => x.EquipmentBorrowings)
                .Include(x => x.LentByMember).ThenInclude(x => x.Team)
                .Include(x => x.LentByMember).ThenInclude(x => x.User)
                .AsQueryable();

            if (filter != null)
            {
                if (filter.Status > 0)
                    query = query.Where(x => x.Status == filter.Status);

                if (!string.IsNullOrWhiteSpace(filter.Description))
                    query = query.Where(x => x.Description.ToLower().Contains(filter.Description.ToLower()));

                if (!string.IsNullOrWhiteSpace(filter.Note))
                    query = query.Where(x => x.Note.ToLower().Contains(filter.Note.ToLower()));

                if (filter.BorrowedByMemberId > 0)
                    query = query.Where(x => x.BorrowedByMemberId == filter.BorrowedByMemberId);

                if (filter.LentByMemberId > 0)
                    query = query.Where(x => x.LentByMemberId == filter.LentByMemberId);

                if (filter.ReturnedDueDate.HasValue)
                    query = query.Where(x =>
                        x.ReturnedDueDate.HasValue &&
                        x.ReturnedDueDate.Value.Date == filter.ReturnedDueDate.Value.Date);

                if (filter.CreatedAt.HasValue)
                    query = query.Where(x =>
                        x.CreatedAt.HasValue &&
                        x.CreatedAt.Value.Date == filter.CreatedAt.Value.Date);
            }

            if (equipmentId.HasValue && equipmentId.Value > 0)
                query = query.Where(x =>
                    x.EquipmentBorrowings.Any(eb => eb.EquipmentId == equipmentId.Value));

            var total = await query.CountAsync();
            var items = await query
                .OrderByDescending(x => x.CreatedAt)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, total);
        }

        public override async Task<Borrowing> GetByIdWithDetailsAsync(long id)
        {
            return await _dbContext.Borrowings
                .AsNoTracking()
                 .Include(x => x.BorrowedByMember)
                    .ThenInclude(x => x.Team)
                .Include(x => x.BorrowedByMember)
                    .ThenInclude(x => x.User)

                .Include(x => x.LentByMember)
                    .ThenInclude(x => x.Team)
                .Include(x => x.LentByMember)
                    .ThenInclude(x => x.User)

                .Include(x => x.EquipmentBorrowings)
                    .ThenInclude(x => x.Equipment)
                       .ThenInclude(x => x.Category)


                .Include(x => x.EquipmentBorrowings)
                    .ThenInclude(x => x.ReceivedByMember)
                        .ThenInclude(x => x.Team)

                .Include(x => x.Sessions)
                 .ThenInclude(x => x.SubjectSession)
                    .ThenInclude(ss => ss.Subject)
                        .ThenInclude(s => s.Topic)
                .Include(x => x.Sessions)
                      .ThenInclude(x => x.EventSession)
                          .ThenInclude(x => x.EventSessionTopics)
                              .ThenInclude(x => x.Topic)

                .FirstOrDefaultAsync(x => x.BorrowingId == id);
        }
        public async Task<Borrowing?> GetBorrowingWithEquipmentsAsync(long borrowingId)
        {
            return await _dbContext.Borrowings
                .Include(b => b.EquipmentBorrowings)
                    .ThenInclude(x => x.Equipment)
                 .Include(x => x.Sessions)
                    .ThenInclude(s => s.Request)
                .FirstOrDefaultAsync(b => b.BorrowingId == borrowingId);
        }
        public async Task<Borrowing?> GetDetailAsync(long borrowingId)
        {
            return await _dbContext.Borrowings
                .Include(x => x.EquipmentBorrowings)
                    .ThenInclude(x => x.Equipment)
                .Include(x => x.Sessions)
                    .ThenInclude(s => s.Request)
                .FirstOrDefaultAsync(x => x.BorrowingId == borrowingId);
        }
        public async Task<Borrowing?> GetFullDetailAsync(long borrowingId)
        {
            return await _dbContext.Borrowings
                .Include(x => x.BorrowedByMember)
                    .ThenInclude(x => x.Team)

                .Include(x => x.LentByMember)
                    .ThenInclude(x => x.Team)

                .Include(x => x.EquipmentBorrowings)
                    .ThenInclude(x => x.Equipment)
                        .ThenInclude(x => x.Category)

                .Include(x => x.EquipmentBorrowings)
                    .ThenInclude(x => x.ReceivedByMember)
                        .ThenInclude(x => x.Team)

                .AsSplitQuery()
                .FirstOrDefaultAsync(x => x.BorrowingId == borrowingId);
        }
    }
}
