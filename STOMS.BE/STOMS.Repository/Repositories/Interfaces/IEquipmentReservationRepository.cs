using Microsoft.EntityFrameworkCore;
using STOMS.Repository.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Repository.Repositories.Interfaces
{
    public interface IEquipmentReservationRepository : IEntityRepository<EquipmentReservation>
    {
        Task<List<EquipmentReservation>> GetOverlappingReservationsAsync(List<long> equipmentIds, DateTime borrowStart,DateTime borrowEnd);

        Task<Reservation?> GetOverlappingReservationAsync(long equipmentId, DateTime borrowStart, DateTime borrowEnd);
        Task<List<EquipmentReservation>> GetFutureReservationsAsync(long equipmentId, DateTime now);

        Task<List<EquipmentReservation>> GetReservationConflictsAsync(
    List<long> equipmentIds,
    DateTime startAt,
    DateTime endAt);

        Task<List<EquipmentReservation>> GetReservationConflictsAsync(
    List<long> equipmentIds,
    long reservationId,
    DateTime startAt,
    DateTime endAt);
        void RemoveRange(IEnumerable<EquipmentReservation> entities);

        Task<List<EquipmentReservation>> GetByReservationIdAsync(long reservationId);
    }
}
