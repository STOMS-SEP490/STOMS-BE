using STOMS.Repository.Models;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Interfaces
{
    public interface IReservationService : ICrudService<ReservationBM>
    {
        Task<PagedResult<EquipmentBM>> GetPagedAvailabilityAsync(
           CheckAvailabilityBM filter,
           int pageNumber,
           int pageSize);

        Task<PagedResult<ReservationBM>> GetPagedFilteredAsync(
                                ReservationBM filter,
                                int pageNumber,
                                int pageSize);

        Task<ReservationBM> CancelEquipmentReservationsAsync(long reservationId, List<long> equipmentIds, long userId);

        Task<ReservationBM> UncancelEquipmentReservationsAsync(long reservationId, List<long> equipmentIds, long userId);

        Task<List<ReservationBM>> CreateAsync(List<ReservationBM>? model, long userId);
        Task<ReservationBM> UpdateAsync(long id, ReservationBM model, long userId);

        Task<bool> DeleteAsync(long reservationId, long userId);
    }
}
