using AutoMapper;
using Microsoft.EntityFrameworkCore;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;
using STOMS.Repository.UnitOfWork;
using STOMS.Service.BussinessModel;
using STOMS.Service.Common;
using STOMS.Service.Services.Common;
using STOMS.Service.Services.Helpers;
using STOMS.Service.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Implementations
{
    public class ReservationService : CrudService<Reservation, ReservationBM>, IReservationService
    {
        private readonly IMapper _mapper;

        public ReservationService(IUnitOfWork unitOfWork, IMapper mapper)
            : base(unitOfWork, mapper)
        {
            _mapper = mapper;
        }

        protected override IEntityRepository<Reservation> GetRepository()
            => UnitOfWork.ReservationRepository;

        public async Task<PagedResult<EquipmentBM>> GetPagedAvailabilityAsync(
    CheckAvailabilityBM filter,
    int pageNumber,
    int pageSize)
        {
            if (!filter.StartAt.HasValue)
                throw new ArgumentException("StartAt is required");

            if (!filter.EndAt.HasValue)
                throw new ArgumentException("EndAt is required");

            if (filter.StartAt >= filter.EndAt)
                throw new ArgumentException("EndAt must be greater than StartAt");

         

            var query = UnitOfWork.DbContext.Equipment
                .AsNoTracking()
                .AsQueryable();

            // STATUS FILTER: chỉ lấy thiết bị AVAILABLE hoặc BORROWED
            query = query.Where(e =>
                e.Status == (short)EquipmentStatus.Available ||
                e.Status == (short)EquipmentStatus.Borrowed);

            // CATEGORY LIST
            if (filter.CategoryIds != null && filter.CategoryIds.Any())
            {
                query = query.Where(e => filter.CategoryIds.Contains(e.CategoryId));
            }

            // NAME
            if (!string.IsNullOrWhiteSpace(filter.EquipmentName))
            {
                var name = filter.EquipmentName.Trim().ToLower();
                query = query.Where(e => e.EquipmentName.ToLower().Contains(name));
            }

            // CODE
            if (!string.IsNullOrWhiteSpace(filter.EquipmentCode))
            {
                var code = filter.EquipmentCode.Trim().ToLower();
                query = query.Where(e => e.EquipmentCode.ToLower().Contains(code));
            }

            // RESERVATION OVERLAP
            query = query.Where(e =>
                !e.EquipmentReservations.Any(er =>
                    !er.IsTemporarilyCancelled &&
                    er.Reservation.StartAt < filter.EndAt &&
                    er.Reservation.EndAt > filter.StartAt));

            // BORROWING OVERLAP
            query = query.Where(e =>
                !e.EquipmentBorrowings.Any(b =>
                    b.Status == (short)EquipmentBorrowingStatus.Borrowed &&
                    b.CheckinAt < filter.EndAt &&
                    b.Borrowing.ReturnedDueDate > filter.StartAt));

            var totalItems = await query.CountAsync();

            var items = await query
                .OrderBy(e => e.EquipmentName)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .Select(e => new EquipmentBM
                {
                    EquipmentId = e.EquipmentId,
                    CategoryId = e.CategoryId,
                    EquipmentName = e.EquipmentName,
                    EquipmentCode = e.EquipmentCode,
                    Status = (EquipmentStatus)e.Status,
                    ImgLink = e.ImgLink,
                    CreatedAt = e.CreatedAt
                })
                .ToListAsync();

            return new PagedResult<EquipmentBM>
            {
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalItems = totalItems,
                TotalPages = (int)Math.Ceiling(totalItems / (double)pageSize),
                Items = items
            };
        }

        public override async Task<ReservationBM> CreateAsync(ReservationBM model)
        {
            var now = VietnamTimeHelper.Now();

            // 1. Validate Required

            if (model.CreatedByMemberId <= 0)
                throw new ArgumentException("CreatedByMemberId là bắt buộc");

            if (!model.StartAt.HasValue)
                throw new ArgumentException("StartAt là bắt buộc");

            if (!model.EndAt.HasValue)
                throw new ArgumentException("EndAt là bắt buộc");

            if (model.StartAt.Value < now)
                throw new ArgumentException("StartAt phải >= thời điểm hiện tại");

            if (model.EndAt.Value <= model.StartAt.Value)
                throw new ArgumentException("EndAt phải > StartAt");

            if (model.EquipmentReservations == null || !model.EquipmentReservations.Any())
                throw new ArgumentException("Phải có ít nhất 1 thiết bị");

            var equipmentIds = model.EquipmentReservations
                .Select(x => x.EquipmentId)
                .ToList();

            // 2.1 Check session nếu có truyền SessionId

            Session session = null;

            if (model.SessionId.HasValue)
            {
                session = await UnitOfWork.DbContext.Sessions
                    .FirstOrDefaultAsync(s => s.SessionId == model.SessionId.Value);

                if (session == null)
                    throw new ArgumentException("Session không tồn tại");

                if (session.ReservationId != null)
                    throw new ArgumentException("Session này đã có reservation");
            }

            // Không được trùng thiết bị
            if (equipmentIds.Count != equipmentIds.Distinct().Count())
                throw new ArgumentException("Danh sách thiết bị bị trùng");


            // 2. Check member tồn tại

            var createdByMember = await UnitOfWork.DbContext.Members
                .FirstOrDefaultAsync(m => m.MemberId == model.CreatedByMemberId);

            if (createdByMember == null)
                throw new ArgumentException("CreatedByMemberId không tồn tại.");


            // 3. Check thiết bị tồn tại

            var existingEquipmentIds = await UnitOfWork.DbContext.Equipment
                .Where(e => equipmentIds.Contains(e.EquipmentId))
                .Select(e => e.EquipmentId)
                .ToListAsync();

            var notFoundIds = equipmentIds.Except(existingEquipmentIds).ToList();

            if (notFoundIds.Any())
                throw new ArgumentException(
                    $"Thiết bị không tồn tại: {string.Join(", ", notFoundIds)}");


            // 4. Check Equipment.Status = AVAILABLE || BORROWED

            var invalidEquipments = await UnitOfWork.DbContext.Equipment
                .Where(e =>
                    equipmentIds.Contains(e.EquipmentId) &&
                    e.Status != (short)EquipmentStatus.Available &&
                    e.Status != (short)EquipmentStatus.Borrowed)
                .Select(e => new
                {
                    e.EquipmentId,
                    e.EquipmentCode,
                    e.EquipmentName,
                    e.Status
                })
                .ToListAsync();

            if (invalidEquipments.Any())
            {
                var message = string.Join(", ",
                    invalidEquipments.Select(x =>
                        $"{x.EquipmentCode} - {x.EquipmentName} ({x.Status})"));

                throw new ArgumentException($"Thiết bị không khả dụng: {message}");
            }


            // 5. Check Borrowing overlap

            var borrowingConflicts = await UnitOfWork.DbContext.EquipmentBorrowings
                .Where(b =>
                    equipmentIds.Contains(b.EquipmentId) &&
                    b.Status == (short)EquipmentBorrowingStatus.Borrowed &&
                    b.CheckinAt < model.EndAt &&
                    (b.Borrowing.ReturnedDueDate > model.StartAt))
                .Select(b => new
                {
                    b.Equipment.EquipmentCode,
                    b.Equipment.EquipmentName
                })
                .Distinct()
                .ToListAsync();

            if (borrowingConflicts.Any())
            {
                var message = string.Join(", ",
                    borrowingConflicts.Select(x =>
                        $"{x.EquipmentCode} - {x.EquipmentName}"));

                throw new ArgumentException($"Thiết bị đang được mượn: {message}");
            }


            // 6. Check Reservation overlap (active only)

            var reservationConflicts = await UnitOfWork.DbContext.EquipmentReservations
                .Where(er =>
                    equipmentIds.Contains(er.EquipmentId) &&
                    er.IsTemporarilyCancelled == false &&
                    er.Reservation.StartAt < model.EndAt &&
                    er.Reservation.EndAt > model.StartAt)
                .Select(er => new
                {
                    er.Equipment.EquipmentCode,
                    er.Equipment.EquipmentName,
                    er.Reservation.StartAt,
                    er.Reservation.EndAt
                })
                .Distinct()
                .ToListAsync();

            if (reservationConflicts.Any())
            {
                var message = string.Join(", ",
                    reservationConflicts.Select(x =>
                        $"{x.EquipmentCode} ({x.StartAt:dd/MM HH:mm}-{x.EndAt:dd/MM HH:mm})"));

                throw new ArgumentException($"Thiết bị đã có lịch đặt: {message}");
            }


            // 7. Transaction

            await using var transaction =
                await UnitOfWork.DbContext.Database.BeginTransactionAsync();

            try
            {
                var entity = new Reservation
                {
                    CreatedByMemberId = createdByMember.MemberId,
                    StartAt = model.StartAt,
                    EndAt = model.EndAt,
                    CreatedAt = now
                };

                foreach (var item in model.EquipmentReservations)
                {
                    entity.EquipmentReservations.Add(new EquipmentReservation
                    {
                        EquipmentId = item.EquipmentId,
                        IsTemporarilyCancelled = false,
                        CreatedAt = now
                    });
                }

                UnitOfWork.DbContext.Reservations.Add(entity);

                await UnitOfWork.SaveChangesAsync();

                // SESSION gán RESERVATION
                if (session != null)
                {
                    session.ReservationId = entity.ReservationId;
                    session.UpdatedAt = now;
                }
                await UnitOfWork.SaveChangesAsync();


                await transaction.CommitAsync();

                return await GetByIdAsync(entity.ReservationId,true);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public override async Task<ReservationBM> UpdateAsync(long id, ReservationBM model)
        {
            var now = VietnamTimeHelper.Now();

            // 1. Validate Required

            if (!model.StartAt.HasValue)
                throw new ArgumentException("StartAt là bắt buộc");

            if (!model.EndAt.HasValue)
                throw new ArgumentException("EndAt là bắt buộc");

            if (model.StartAt.Value < now)
                throw new ArgumentException("StartAt phải >= thời điểm hiện tại");

            if (model.EndAt.Value <= model.StartAt.Value)
                throw new ArgumentException("EndAt phải > StartAt");

            if (model.EquipmentReservations == null || !model.EquipmentReservations.Any())
                throw new ArgumentException("Phải có ít nhất 1 thiết bị");


            var equipmentIds = model.EquipmentReservations
                .Select(x => x.EquipmentId)
                .ToList();


            // Không được trùng
            if (equipmentIds.Count != equipmentIds.Distinct().Count())
                throw new ArgumentException("Danh sách thiết bị bị trùng");


            // 2. Check reservation tồn tại

            var reservation = await UnitOfWork.DbContext.Reservations
                .Include(r => r.EquipmentReservations)
                .FirstOrDefaultAsync(r => r.ReservationId == id);

            if (reservation == null)
                throw new ArgumentException("Reservation không tồn tại");


            if (reservation.StartAt <= now)
                throw new ArgumentException("Reservation đã bắt đầu, không thể chỉnh sửa");


            // 3. Check equipment tồn tại

            var existingEquipmentIds = await UnitOfWork.DbContext.Equipment
                .Where(e => equipmentIds.Contains(e.EquipmentId))
                .Select(e => e.EquipmentId)
                .ToListAsync();

            var notFound = equipmentIds.Except(existingEquipmentIds).ToList();

            if (notFound.Any())
                throw new ArgumentException(
                    $"Thiết bị không tồn tại: {string.Join(", ", notFound)}");


            // 4. Check Status

            var invalidEquipments = await UnitOfWork.DbContext.Equipment
                .Where(e =>
                    equipmentIds.Contains(e.EquipmentId) &&
                    e.Status != (short)EquipmentStatus.Available &&
                    e.Status != (short)EquipmentStatus.Borrowed)
                .Select(e => new
                {
                    e.EquipmentCode,
                    e.EquipmentName,
                    e.Status
                })
                .ToListAsync();

            if (invalidEquipments.Any())
            {
                var message = string.Join(", ",
                    invalidEquipments.Select(x =>
                        $"{x.EquipmentCode} - {x.EquipmentName} ({x.Status})"));

                throw new ArgumentException($"Thiết bị không khả dụng: {message}");
            }


            // 5. Borrowing overlap

            var borrowingConflicts = await UnitOfWork.DbContext.EquipmentBorrowings
                .Where(b =>
                    equipmentIds.Contains(b.EquipmentId) &&
                    b.Status == (short)EquipmentBorrowingStatus.Borrowed &&
                    b.CheckinAt < model.EndAt &&
                    b.Borrowing.ReturnedDueDate > model.StartAt)
                .Select(b => new
                {
                    b.Equipment.EquipmentCode,
                    b.Equipment.EquipmentName
                })
                .Distinct()
                .ToListAsync();

            if (borrowingConflicts.Any())
            {
                var message = string.Join(", ",
                    borrowingConflicts.Select(x =>
                        $"{x.EquipmentCode} - {x.EquipmentName}"));

                throw new ArgumentException($"Thiết bị đang được mượn: {message}");
            }


            // 6. Reservation overlap (exclude itself)

            var reservationConflicts = await UnitOfWork.DbContext.EquipmentReservations
                .Where(er =>
                    equipmentIds.Contains(er.EquipmentId) &&
                    er.ReservationId != id &&
                    er.IsTemporarilyCancelled == false &&
                    er.Reservation.StartAt < model.EndAt &&
                    er.Reservation.EndAt > model.StartAt)
                .Select(er => new
                {
                    er.Equipment.EquipmentCode,
                    er.Reservation.StartAt,
                    er.Reservation.EndAt
                })
                .Distinct()
                .ToListAsync();

            if (reservationConflicts.Any())
            {
                var message = string.Join(", ",
                    reservationConflicts.Select(x =>
                        $"{x.EquipmentCode} ({x.StartAt:dd/MM HH:mm}-{x.EndAt:dd/MM HH:mm})"));

                throw new ArgumentException($"Thiết bị đã có lịch đặt: {message}");
            }


            // 7. Transaction

            await using var transaction =
                await UnitOfWork.DbContext.Database.BeginTransactionAsync();

            try
            {
                // update reservation info
                reservation.StartAt = model.StartAt;
                reservation.EndAt = model.EndAt;


                // remove old equipments
                UnitOfWork.DbContext.EquipmentReservations
                    .RemoveRange(reservation.EquipmentReservations);


                // add new equipments
                foreach (var item in model.EquipmentReservations)
                {
                    reservation.EquipmentReservations.Add(
                        new EquipmentReservation
                        {
                            EquipmentId = item.EquipmentId,
                            IsTemporarilyCancelled = false,
                            CreatedAt = now
                        });
                }


                await UnitOfWork.SaveChangesAsync();

                await transaction.CommitAsync();

                return await GetByIdAsync(id, true);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<PagedResult<ReservationBM>> GetPagedFilteredAsync(
                                ReservationBM filter,
                                int pageNumber,
                                int pageSize)
        {
            var query = UnitOfWork.DbContext.Reservations
                .AsNoTracking()
                .Include(x => x.CreatedByMember)
                .Include(x => x.EquipmentReservations)
                .AsQueryable();

            if (filter != null)
            {
                // ReservationId
                if (filter.ReservationId > 0)
                {
                    query = query.Where(x =>
                        x.ReservationId == filter.ReservationId);
                }

                // CreatedByMemberId
                if (filter.CreatedByMemberId.HasValue &&
                    filter.CreatedByMemberId > 0)
                {
                    query = query.Where(x =>
                        x.CreatedByMemberId == filter.CreatedByMemberId);
                }

                // StartAt
                if (filter.StartAt.HasValue)
                {
                    query = query.Where(x =>
                        x.StartAt >= filter.StartAt);
                }

                // EndAt
                if (filter.EndAt.HasValue)
                {
                    query = query.Where(x =>
                        x.EndAt <= filter.EndAt);
                }

                // CreatedAt
                if (filter.CreatedAt.HasValue)
                {
                    var date = filter.CreatedAt.Value.Date;

                    query = query.Where(x =>
                        x.CreatedAt.HasValue &&
                        x.CreatedAt.Value.Date == date);
                }

                // filter theo EquipmentReservation
                if (filter.IsTemporarilyCancelled.HasValue)
                {
                    query = query.Where(x =>
                        x.EquipmentReservations.Any(er =>
                            er.IsTemporarilyCancelled ==
                            filter.IsTemporarilyCancelled.Value));
                }
            }

            var totalItems = await query.CountAsync();

            var items = await query
                .OrderByDescending(x => x.CreatedAt)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .Select(x => new ReservationBM
                {
                    ReservationId = x.ReservationId,
                    CreatedByMemberId = x.CreatedByMemberId,
                    StartAt = x.StartAt,
                    EndAt = x.EndAt,
                    CreatedAt = x.CreatedAt,
                    CreatedByMember = x.CreatedByMember == null ? null : new MemberBM
                    {
                        MemberId = x.CreatedByMember.MemberId,
                        FullName = x.CreatedByMember.FullName
                    },
                    // nếu muốn biết reservation này có equipment bị cancel hay không
                    IsTemporarilyCancelled = x.EquipmentReservations.Any(er => er.IsTemporarilyCancelled),
                })
                .ToListAsync();

            return new PagedResult<ReservationBM>
            {
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalItems = totalItems,
                TotalPages = (int)Math.Ceiling(totalItems / (double)pageSize),
                Items = items
            };
        }
    }
}
