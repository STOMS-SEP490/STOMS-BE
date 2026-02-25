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
    public class ReservationRepository : EntityRepository<Reservation>, IReservationRepository
    {
        private readonly STOMSContext _dbContext;

        public ReservationRepository(STOMSContext dbContext) : base(dbContext)
        {
            _dbContext = dbContext;
        }

        public override async Task<(IReadOnlyList<Reservation> Items, int Total)>
GetPagedWithDetailsAsync(
    Reservation? filter,
    int pageNumber,
    int pageSize)
        {
            var query = _dbContext.Reservations
                .AsNoTracking()
                //.Include(x => x.EquipmentReservations)
                //.Include(x => x.Sessions)
                .Include(x => x.CreatedByUser)
                                 .ThenInclude(x => x.Member)

                .AsQueryable();

            if (filter != null)
            {
                // ===== ReservationId =====
                if (filter.ReservationId > 0)
                {
                    query = query.Where(x =>
                        x.ReservationId == filter.ReservationId);
                }

                // ===== CreatedByUser =====
                if (filter.CreatedByUserId.HasValue &&
                    filter.CreatedByUserId > 0)
                {
                    query = query.Where(x =>
                        x.CreatedByUserId ==
                        filter.CreatedByUserId);
                }

                // ===== StartAt =====
                if (filter.StartAt.HasValue)
                {
                    query = query.Where(x =>
                        x.StartAt.HasValue &&
                        x.StartAt.Value.Date >=
                        filter.StartAt.Value.Date);
                }

                // ===== EndAt =====
                if (filter.EndAt.HasValue)
                {
                    query = query.Where(x =>
                        x.EndAt.HasValue &&
                        x.EndAt.Value.Date <=
                        filter.EndAt.Value.Date);
                }

                // ===== CreatedAt =====
                if (filter.CreatedAt.HasValue)
                {
                    query = query.Where(x =>
                        x.CreatedAt.HasValue &&
                        x.CreatedAt.Value.Date ==
                        filter.CreatedAt.Value.Date);
                }
            }

            // ===== Total =====
            var total = await query.CountAsync();

            // ===== Paging =====
            var items = await query
                .OrderByDescending(x => x.CreatedAt)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, total);
        }

        public override async Task<Reservation> GetByIdWithDetailsAsync(long id)
        {
            return await _dbContext.Reservations
                   .AsNoTracking()
                   .Include(x => x.CreatedByUser)
                       .ThenInclude(x => x.Member)

                   .Include(x => x.EquipmentReservations)
                       .ThenInclude(er => er.Equipment)
                           .ThenInclude(e => e.Category)   

                   .Include(x => x.Sessions)

                   .FirstOrDefaultAsync(e => e.ReservationId == id);
        }
    }
}
