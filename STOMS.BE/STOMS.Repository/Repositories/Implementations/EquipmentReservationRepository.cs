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

                    if (filter.IsTemporarilyCancelled.HasValue)
                    {
                        query = query.Where(x =>
                            x.IsTemporarilyCancelled == filter.IsTemporarilyCancelled);
                    }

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

        public async Task<List<EquipmentReservation>> GetOverlappingReservationsAsync(List<long> equipmentIds,DateTime borrowStart, DateTime borrowEnd)
        {
            return await _dbContext.EquipmentReservations
                .Include(x => x.Equipment)
                .Include(x => x.Reservation)
                    .ThenInclude(r => r.Sessions)
                .Where(er =>
                    equipmentIds.Contains(er.EquipmentId) &&
                    er.IsTemporarilyCancelled != true &&
                    borrowEnd > er.Reservation.StartAt &&
                    borrowStart < er.Reservation.EndAt)
                .ToListAsync();
        }

        public async Task<Reservation?> GetOverlappingReservationAsync( long equipmentId,  DateTime borrowStart,  DateTime borrowEnd)
        {
            return await _dbContext.EquipmentReservations
                .Where(er =>
                    er.EquipmentId == equipmentId &&
                    er.IsTemporarilyCancelled != true &&
                    borrowEnd > er.Reservation.StartAt &&
                    borrowStart < er.Reservation.EndAt)
                .Select(er => er.Reservation)
                .FirstOrDefaultAsync();
        }
        public async Task<List<EquipmentReservation>> GetFutureReservationsAsync(long equipmentId, DateTime now)
        {
            return await _dbContext.EquipmentReservations
                .Include(er => er.Reservation)
                    .ThenInclude(r => r.Sessions)
                        .ThenInclude(s => s.Request)
                .Where(er =>
                    er.EquipmentId == equipmentId &&
                    er.Reservation.StartAt >= now &&
                    er.IsTemporarilyCancelled != true)
                .ToListAsync();
        }
        public async Task<List<EquipmentReservation>> GetReservationConflictsAsync( List<long> equipmentIds,  DateTime startAt, DateTime endAt)
        {
            return await _dbContext.EquipmentReservations
                .AsNoTracking()
                .Include(er => er.Equipment)
                .Include(er => er.Reservation)
                .Where(er =>
                    equipmentIds.Contains(er.EquipmentId) &&
                    er.IsTemporarilyCancelled == false &&
                    er.Reservation.StartAt < endAt &&
                    er.Reservation.EndAt > startAt)
                .ToListAsync();
        }

        public async Task<List<EquipmentReservation>> GetReservationConflictsAsync(
    List<long> equipmentIds,
    long reservationId,
    DateTime startAt,
    DateTime endAt)
        {
            return await _dbContext.EquipmentReservations
                .AsNoTracking()
                .Include(x => x.Equipment)
                .Include(x => x.Reservation)
                .Where(er =>
                    equipmentIds.Contains(er.EquipmentId) &&
                    er.ReservationId != reservationId &&
                    er.IsTemporarilyCancelled == false &&
                    er.Reservation.StartAt < endAt &&
                    er.Reservation.EndAt > startAt)
                .ToListAsync();
        }

        public void RemoveRange(IEnumerable<EquipmentReservation> entities)
        {
            _dbContext.EquipmentReservations.RemoveRange(entities);
        }

        public async Task<List<EquipmentReservation>> GetByReservationIdAsync(long reservationId)
        {
            return await _dbContext.EquipmentReservations
                .Where(x => x.ReservationId == reservationId)
                .ToListAsync();
        }
    }
}
