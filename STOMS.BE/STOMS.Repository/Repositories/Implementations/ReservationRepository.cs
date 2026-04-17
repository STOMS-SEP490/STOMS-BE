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
                .Include(x => x.CreatedByMember)
                .AsQueryable();

            if (filter != null)
            {
                // ===== ReservationId =====
                if (filter.ReservationId > 0)
                {
                    query = query.Where(x =>
                        x.ReservationId == filter.ReservationId);
                }

                // ===== CreatedByMember =====
                if (filter.CreatedByMemberId.HasValue &&
                    filter.CreatedByMemberId > 0)
                {
                    query = query.Where(x =>
                        x.CreatedByMemberId ==
                        filter.CreatedByMemberId);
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
                   .Include(x => x.CreatedByMember)
                          .ThenInclude(e => e.User)
                   .Include(x => x.EquipmentReservations)
                       .ThenInclude(er => er.Equipment)
                           .ThenInclude(e => e.Category)
                   .Include(x => x.Sessions)
                   .FirstOrDefaultAsync(e => e.ReservationId == id);
        }
        public async Task<Reservation?> GetReservationWithEquipmentsAsync(long reservationId)
        {
            return await _dbContext.Reservations
                .Include(r => r.EquipmentReservations)
                  .Include(r => r.EquipmentReservations)
                    .ThenInclude(er => er.Equipment) 
                .Include(r => r.Sessions)
                    .ThenInclude(s => s.Request)
                .FirstOrDefaultAsync(r => r.ReservationId == reservationId);
        }

        public IQueryable<Reservation> GetReservationQuery()
        {
            return _dbContext.Reservations
                .AsNoTracking()
                .Include(x => x.CreatedByMember)
                      .ThenInclude(x => x.User)
                .Include(x => x.EquipmentReservations)
                .AsQueryable();
        }

        public async Task<List<Reservation>> GetByIdsAsync(List<long> ids)
        {
            return await _dbContext.Reservations
                .Where(x => ids.Contains(x.ReservationId))
                .Include(x => x.EquipmentReservations)
                .ThenInclude(er => er.Equipment)
                .ToListAsync();
        }

        public async Task<List<Reservation>> GetReservationsWithReservedEquipmentTodayAsync(DateTime today, DateTime tomorrow)
        {
            return await _dbContext.Reservations
                .Where(r => r.StartAt >= today && r.StartAt < tomorrow)
                .Where(r => r.EquipmentReservations.Any(er => er.IsTemporarilyCancelled != true))
                .ToListAsync();
        }
    }
}
