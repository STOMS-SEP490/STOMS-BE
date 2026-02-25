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
    public class EquipmentReservationRepository : EntityRepository<EquipmentReservation>, IEquipmentReservationRepository
    {
        private readonly STOMSContext _dbContext;

        public EquipmentReservationRepository(STOMSContext dbContext) : base(dbContext)
        {
            _dbContext = dbContext;
        }
        public override async Task<(IReadOnlyList<EquipmentReservation> Items, int Total)>
        GetPagedWithDetailsAsync(
            EquipmentReservation? filter,
            int pageNumber,
            int pageSize)
            {
                var query = _dbContext.EquipmentReservations
                    .AsNoTracking()
                    .Include(x => x.Equipment)
                    .Include(x => x.Reservation)
                    .AsQueryable();

                if (filter != null)
                {
                    // Filter theo ReservationId
                    if (filter.ReservationId > 0)
                    {
                        query = query.Where(x =>
                            x.ReservationId == filter.ReservationId);
                    }

                    query = query.Where(x =>
                                            x.IsTemporarilyCancelled == filter.IsTemporarilyCancelled);

                    // Filter theo EquipmentId
                    if (filter.EquipmentId > 0)
                    {
                        query = query.Where(x =>
                            x.EquipmentId == filter.EquipmentId);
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

                // Paging + sort mới nhất
                var items = await query
                    .OrderByDescending(x => x.CreatedAt)
                    .Skip((pageNumber - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync();

                return (items, total);
            }

        }
}
