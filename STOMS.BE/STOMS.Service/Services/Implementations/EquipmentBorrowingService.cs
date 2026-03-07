using AutoMapper;
using Microsoft.EntityFrameworkCore;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;
using STOMS.Repository.UnitOfWork;
using STOMS.Service.BussinessModel;
using STOMS.Service.Common;
using STOMS.Service.Services.Helpers;
using STOMS.Service.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Implementations
{
    public class EquipmentBorrowingService : CrudService<EquipmentBorrowing, EquipmentBorrowingBM>, IEquipmentBorrowingService
    {
        private readonly IMapper _mapper;

        public EquipmentBorrowingService(IUnitOfWork unitOfWork, IMapper mapper)
            : base(unitOfWork, mapper)
        {
            _mapper = mapper;
        }

        protected override IEntityRepository<EquipmentBorrowing> GetRepository()
            => UnitOfWork.EquipmentBorrowingRepository;


        public override async Task<EquipmentBorrowingBM> CreateAsync(EquipmentBorrowingBM request)
        {
            var now = VietnamTimeHelper.Now();

            // 1. Kiểm tra Borrowing tồn tại
            var borrowing = await UnitOfWork.BorrowingRepository
                .GetBorrowingWithEquipmentsAsync(request.BorrowingId);

            if (borrowing == null)
                throw new ArgumentException("Phiếu mượn không tồn tại");

            if (borrowing.Status == (short)BorrowingStatus.Returned)
                throw new ArgumentException("Phiếu mượn không còn hiệu lực");

            if (borrowing.ReturnedDueDate <= now)
                throw new ArgumentException("Phiếu mượn đã hết hạn");

            // 2. Không được thêm trùng thiết bị
            if (borrowing.EquipmentBorrowings
                .Any(x => x.EquipmentId == request.EquipmentId))
            {
                throw new ArgumentException("Thiết bị đã tồn tại trong phiếu mượn");
            }

            // 3. Check thiết bị tồn tại
            var equipment = await UnitOfWork.EquipmentRepository
                .GetByIdAsync(request.EquipmentId);

            if (equipment == null)
                throw new ArgumentException("Thiết bị không tồn tại");

            // 4. Check đang được mượn
            var isBorrowed = await UnitOfWork.EquipmentBorrowingRepository
                .IsEquipmentBorrowedAsync(request.EquipmentId);

            if (isBorrowed)
                throw new ArgumentException("Thiết bị đang được mượn");

            // 5. Check trạng thái thiết bị
            if (equipment.Status != (short)EquipmentStatus.Available)
                throw new ArgumentException("Thiết bị không khả dụng");

            // 6. Check Reservation (Hybrid logic giống CreateBorrowing)

            var borrowStart = now;
            var borrowEnd = borrowing.ReturnedDueDate.Value;

            // Lấy session của borrowing nếu có
            var session = borrowing.Sessions.FirstOrDefault();

            // CASE 1: Borrowing có session + session có reservation
            if (session != null && session.ReservationId != null)
            {
                var reservation =
                    await UnitOfWork.ReservationRepository
                    .GetReservationWithEquipmentsAsync(session.ReservationId.Value);

                if (reservation == null)
                    throw new ArgumentException("Reservation không tồn tại");

                var reservedEquipmentIds = reservation.EquipmentReservations
                    .Where(x => !x.IsTemporarilyCancelled)
                    .Select(x => x.EquipmentId)
                    .ToList();

                // Thiết bị phải nằm trong reservation
                if (!reservedEquipmentIds.Contains(request.EquipmentId))
                {
                    throw new ArgumentException(
                        "Thiết bị không nằm trong reservation của session");
                }

                // Thời gian mượn phải nằm trong reservation
                if (borrowStart < reservation.StartAt ||
                    borrowEnd > reservation.EndAt)
                {
                    throw new ArgumentException(
                        $"Thời gian mượn phải nằm trong khoảng " +
                        $"{reservation.StartAt:HH:mm} - {reservation.EndAt:HH:mm}");
                }
            }
            else
            {
                // CASE 2: Borrowing không có reservation → check conflict

                var overlappingReservation =
                    await UnitOfWork.EquipmentReservationRepository
                    .GetOverlappingReservationAsync(
                        request.EquipmentId,
                        borrowStart,
                        borrowEnd);

                if (overlappingReservation != null)
                {
                    // Reservation thuộc session khác
                    if (overlappingReservation.Sessions.Any() &&
                         (session == null || !overlappingReservation.Sessions
                              .Any(s => s.SessionId == session.SessionId)))
                    {
                        throw new ArgumentException(
                            "Thiết bị đã được đặt trước cho session khác");
                    }

                    // Borrow vượt khung reservation
                    bool insideReservation =
                        borrowStart >= overlappingReservation.StartAt &&
                        borrowEnd <= overlappingReservation.EndAt;

                    if (!insideReservation)
                    {
                        throw new ArgumentException(
                            $"Thiết bị đã có lịch đặt từ " +
                            $"{overlappingReservation.StartAt:HH:mm} đến " +
                            $"{overlappingReservation.EndAt:HH:mm}. " +
                            $"Bạn không thể mượn vượt quá khung giờ này.");
                    }
                }
            }

            // 7. Transaction thêm thiết bị

            await using var transaction =
                await UnitOfWork.BeginTransactionAsync();

            try
            {
                var newEquipmentBorrowing = new EquipmentBorrowing
                {
                    BorrowingId = borrowing.BorrowingId,
                    EquipmentId = request.EquipmentId,
                    Status = (short)EquipmentBorrowingStatus.Borrowed,
                    CheckinAt = null,
                    CheckoutAt = now
                };

                await UnitOfWork.EquipmentBorrowingRepository
                    .AddAsync(newEquipmentBorrowing);

                equipment.Status = (short)EquipmentStatus.Borrowed;

                await UnitOfWork.SaveChangesAsync();

                await transaction.CommitAsync();

                return await GetByIdAsync(newEquipmentBorrowing.EquipmentBorrowingId);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<BorrowingBM> UpdateEquipmentBorrowingsAsync(long borrowingId, EquipmentBorrowingUpdateBM request)
        {
            var now = VietnamTimeHelper.Now();

            await using var transaction =
                await UnitOfWork.BeginTransactionAsync();

            try
            {
                // Validate Member tồn tại
                var memberExists = await UnitOfWork.MemberRepository.ExistsByIdAsync(request.ReceivedByMemberId);

                if (!memberExists)
                    throw new ArgumentException("Người nhận bàn giao không tồn tại");

                // Load Borrowing + EquipmentBorrowings
                var borrowing = await UnitOfWork.BorrowingRepository.GetDetailAsync(borrowingId);

                if (borrowing == null)
                    throw new ArgumentException("Phiếu mượn không tồn tại");

                if (borrowing.Status == (short)BorrowingStatus.Returned)
                    throw new ArgumentException("Phiếu mượn đã hoàn tất");

                if (!borrowing.EquipmentBorrowings.Any())
                    throw new ArgumentException("Phiếu mượn không có thiết bị nào");

                //  Check duplicate
                                var duplicateIds = request.Items
                                    .GroupBy(x => x.EquipmentBorrowingId)
                                    .Where(g => g.Count() > 1)
                                    .Select(g => g.Key)
                                    .ToList();

                if (duplicateIds.Any())
                    throw new ArgumentException(
                        $"Danh sách chứa ID trùng: {string.Join(", ", duplicateIds)}");

                // Validate EquipmentBorrowings thuộc Borrowing
                var requestIds = request.Items
                    .Select(x => x.EquipmentBorrowingId)
                    .ToHashSet();

                var borrowingIds = borrowing.EquipmentBorrowings
                    .Select(x => x.EquipmentBorrowingId)
                    .ToHashSet();

                var invalidIds = requestIds.Except(borrowingIds).ToList();

                if (invalidIds.Any())
                    throw new ArgumentException(
                        $"Thiết bị không thuộc phiếu mượn: {string.Join(", ", invalidIds)}");

                var equipmentBorrowings = borrowing.EquipmentBorrowings
                    .Where(x => requestIds.Contains(x.EquipmentBorrowingId))
                    .ToList();

                //  Update từng thiết bị
                foreach (var item in request.Items)
                {
                    var entity = equipmentBorrowings
                        .First(x => x.EquipmentBorrowingId == item.EquipmentBorrowingId);

                    // Không cho update nếu đã xử lý
                    if (entity.Status != (short)EquipmentBorrowingStatus.Borrowed)
                        throw new ArgumentException(
                            $"Thiết bị {entity.Equipment.EquipmentCode} đã được xử lý trước đó");

                    var newStatus = item.Status;

                    // Không cho set lại BORROWED
                    if (newStatus == EquipmentBorrowingStatus.Borrowed)
                        throw new ArgumentException("Không thể cập nhật trạng thái về BORROWED");

                    entity.Status = (short)newStatus;
                    entity.CheckinAt = now;
                    entity.ReceivedByMemberId = request.ReceivedByMemberId;

                    // Validate Equipment đang BORROWED
                    if (entity.Equipment.Status != (short)EquipmentStatus.Borrowed)
                        throw new ArgumentException(
                            $"Trạng thái thiết bị {entity.EquipmentId} không hợp lệ");

                    // Cập nhật Equipment tương ứng
                    switch (newStatus)
                    {
                        case EquipmentBorrowingStatus.Returned:
                            entity.Equipment.Status = (short)EquipmentStatus.Available;
                            break;

                        case EquipmentBorrowingStatus.Damaged:
                            entity.Equipment.Status = (short)EquipmentStatus.Damaged;
                            break;

                        case EquipmentBorrowingStatus.Lost:
                            entity.Equipment.Status = (short)EquipmentStatus.Lost;
                            break;
                    }
                    var futureReservations = await UnitOfWork.EquipmentReservationRepository.GetFutureReservationsAsync(entity.EquipmentId, now);

                    if (entity.Equipment.Status == (short)EquipmentStatus.Damaged ||
                        entity.Equipment.Status == (short)EquipmentStatus.Lost)
                    {
                        foreach (var er in futureReservations)
                        {
                            er.IsTemporarilyCancelled = true;
                        }
                    }
                    
                }



                // Tính lại BorrowingStatus
                var borrowingStatuses = borrowing.EquipmentBorrowings
                .Select(x => (EquipmentBorrowingStatus)x.Status)
                .ToList();

                var anyBorrowed = borrowingStatuses.Any(x =>
                    x == EquipmentBorrowingStatus.Borrowed);

                var anyLost = borrowingStatuses.Any(x =>
                    x == EquipmentBorrowingStatus.Lost);

                var allReturnedOrDamaged = borrowingStatuses.All(x =>
                    x == EquipmentBorrowingStatus.Returned ||
                    x == EquipmentBorrowingStatus.Damaged);

                if (anyBorrowed)
                {
                    borrowing.Status = (short)BorrowingStatus.Borrowed;
                }
                else if (anyLost)
                {
                    borrowing.Status = (short)BorrowingStatus.PartialReturned;
                }
                else if (allReturnedOrDamaged)
                {
                    borrowing.Status = (short)BorrowingStatus.Returned;
                }

                await UnitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();

                var result = await UnitOfWork.BorrowingRepository.GetFullDetailAsync(borrowing.BorrowingId);

                return _mapper.Map<BorrowingBM>(result);

            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }
    }
}
