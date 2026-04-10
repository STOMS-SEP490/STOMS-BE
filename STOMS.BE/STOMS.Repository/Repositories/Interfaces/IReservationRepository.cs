using Microsoft.EntityFrameworkCore;
using STOMS.Repository.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Repository.Repositories.Interfaces
{
    public interface IReservationRepository : IEntityRepository<Reservation>
    {
        Task<Reservation?> GetReservationWithEquipmentsAsync(long reservationId);
        IQueryable<Reservation> GetReservationQuery();
        Task<List<Reservation>> GetReservationsWithReservedEquipmentTodayAsync(DateTime today, DateTime tomorrow);
        Task<List<Reservation>> GetByIdsAsync(List<long> ids);
    }
}
