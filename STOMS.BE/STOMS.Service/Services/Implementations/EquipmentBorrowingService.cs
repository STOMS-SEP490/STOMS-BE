using AutoMapper;
using Microsoft.EntityFrameworkCore;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;
using STOMS.Repository.UnitOfWork;
using STOMS.Service.BussinessModel;
using STOMS.Service.Common;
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
            var now = DateTime.Now;

            // 1. Kiểm tra Borrowing tồn tại
            var borrowing = await UnitOfWork.DbContext.Borrowings
                .Include(b => b.EquipmentBorrowings)
                .FirstOrDefaultAsync(b => b.BorrowingId == request.BorrowingId);

            if (borrowing == null)
                throw new ArgumentException("Phiếu mượn không tồn tại");

            if (borrowing.Status == BorrowingStatus.RETURNED.ToString())
                throw new ArgumentException("Phiếu mượn không còn hiệu lực");

            if (borrowing.ReturnedDueDate <= now)
                throw new ArgumentException("Phiếu mượn đã hết hạn");

            // 2. Không được thêm trùng thiết bị trong cùng phiếu
            if (borrowing.EquipmentBorrowings
                .Any(x => x.EquipmentId == request.EquipmentId))
            {
                throw new ArgumentException("Thiết bị đã tồn tại trong phiếu mượn");
            }

            // 3. Check thiết bị tồn tại
            var equipment = await UnitOfWork.DbContext.Equipment
                .FirstOrDefaultAsync(e => e.EquipmentId == request.EquipmentId);

            if (equipment == null)
                throw new ArgumentException("Thiết bị không tồn tại");

            // 4. Check đang được mượn
            var isBorrowed = await UnitOfWork.DbContext.EquipmentBorrowings
                .AnyAsync(x =>
                    x.EquipmentId == request.EquipmentId &&
                    x.Status == EquipmentBorrowingStatus.BORROWED.ToString());

            if (isBorrowed)
                throw new ArgumentException("Thiết bị đang được mượn");

            // 5. Check trạng thái AVAILABLE
            if (equipment.Status != EquipmentStatus.AVAILABLE.ToString())
                throw new ArgumentException("Thiết bị không khả dụng");

            // 6. Check Reservation (giống Create)

            var borrowStart = now;
            var borrowEnd = borrowing.ReturnedDueDate.Value;

            var overlappingReservation = await UnitOfWork.DbContext.EquipmentReservations
                .Where(er =>
                    er.EquipmentId == request.EquipmentId &&
                    er.IsTemporarilyCancelled != true &&
                    borrowEnd > er.Reservation.StartAt &&
                    borrowStart < er.Reservation.EndAt)
                .Select(er => new
                {
                    er.Reservation.StartAt,
                    er.Reservation.EndAt
                })
                .FirstOrDefaultAsync();

            if (overlappingReservation != null)
            {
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

            // 7. Transaction thêm thiết bị

            await using var transaction =
                     await UnitOfWork.DbContext.Database.BeginTransactionAsync();

            try
            {
                var newEquipmentBorrowing = new EquipmentBorrowing
                {
                    BorrowingId = borrowing.BorrowingId,
                    EquipmentId = request.EquipmentId,
                    Status = EquipmentBorrowingStatus.BORROWED.ToString(),
                    CheckinAt = now,
                    CheckoutAt = null
                };

                UnitOfWork.DbContext.EquipmentBorrowings.Add(newEquipmentBorrowing);

                equipment.Status = EquipmentStatus.BORROWED.ToString();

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
            var now = DateTime.Now;

            await using var transaction =
                await UnitOfWork.DbContext.Database.BeginTransactionAsync();

            try
            {
                // Validate Member tồn tại
                var memberExists = await UnitOfWork.DbContext.Members
                    .AnyAsync(x => x.MemberId == request.ReceivedByMemberId);

                if (!memberExists)
                    throw new ArgumentException("Người nhận bàn giao không tồn tại");

                // Load Borrowing + EquipmentBorrowings
                var borrowing = await UnitOfWork.DbContext.Borrowings
                    .Include(x => x.EquipmentBorrowings)
                        .ThenInclude(x => x.Equipment)
                    .FirstOrDefaultAsync(x => x.BorrowingId == borrowingId);

                if (borrowing == null)
                    throw new ArgumentException("Phiếu mượn không tồn tại");

                if (borrowing.Status == BorrowingStatus.RETURNED.ToString())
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
                    if (entity.Status != EquipmentBorrowingStatus.BORROWED.ToString())
                        throw new ArgumentException(
                            $"Thiết bị {entity.Equipment.EquipmentCode} đã được xử lý trước đó");

                    // Validate enum
                    if (!Enum.TryParse<EquipmentBorrowingStatus>(
                        item.Status,
                        true,
                        out var newStatus))
                        throw new ArgumentException("Trạng thái không hợp lệ");

                    // Không cho set lại BORROWED
                    if (newStatus == EquipmentBorrowingStatus.BORROWED)
                        throw new ArgumentException("Không thể cập nhật trạng thái về BORROWED");

                    entity.Status = newStatus.ToString();
                    entity.CheckoutAt = now;
                    entity.ReceivedByMemberId = request.ReceivedByMemberId;

                    // Validate Equipment đang BORROWED
                    if (entity.Equipment.Status != EquipmentStatus.BORROWED.ToString())
                        throw new ArgumentException(
                            $"Trạng thái thiết bị {entity.EquipmentId} không hợp lệ");

                    // Cập nhật Equipment tương ứng
                    switch (newStatus)
                    {
                        case EquipmentBorrowingStatus.RETURNED:
                            entity.Equipment.Status = EquipmentStatus.AVAILABLE.ToString();
                            break;

                        case EquipmentBorrowingStatus.DAMAGED:
                            entity.Equipment.Status = EquipmentStatus.DAMAGED.ToString();
                            break;

                        case EquipmentBorrowingStatus.LOST:
                            entity.Equipment.Status = EquipmentStatus.LOST.ToString();
                            break;
                    }
                    var futureReservations = await UnitOfWork.DbContext.EquipmentReservations
                                    .Include(er => er.Reservation)
                                    .Where(er =>
                                        er.EquipmentId == entity.EquipmentId &&
                                        er.Reservation.EndAt >= now)
                                    .ToListAsync();

                    if (entity.Equipment.Status == EquipmentStatus.DAMAGED.ToString() ||
                        entity.Equipment.Status == EquipmentStatus.LOST.ToString())
                    {
                        foreach (var er in futureReservations)
                        {
                            er.IsTemporarilyCancelled = true;
                        }
                    }
                    else if (entity.Equipment.Status == EquipmentStatus.AVAILABLE.ToString())
                    {
                        foreach (var er in futureReservations)
                        {
                            er.IsTemporarilyCancelled = false;
                        }
                    }
                }



                // Tính lại BorrowingStatus
                var borrowingStatuses = borrowing.EquipmentBorrowings
                 .Select(x => x.Status)
                 .ToList();

                var allProcessed = borrowingStatuses.All(x =>
                    x == EquipmentBorrowingStatus.RETURNED.ToString() ||
                    x == EquipmentBorrowingStatus.DAMAGED.ToString() ||
                    x == EquipmentBorrowingStatus.LOST.ToString());

                var anyBorrowed = borrowingStatuses.Any(x =>
                    x == EquipmentBorrowingStatus.BORROWED.ToString());

                if (anyBorrowed)
                {
                    borrowing.Status = BorrowingStatus.BORROWED.ToString();
                }
                else if (allProcessed)
                {
                    borrowing.Status = BorrowingStatus.RETURNED.ToString();
                }
                else
                {
                    borrowing.Status = BorrowingStatus.PARTIAL_RETURNED.ToString();
                }

                await UnitOfWork.DbContext.SaveChangesAsync();
                await transaction.CommitAsync();

                return _mapper.Map<BorrowingBM>(borrowing);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }
    }
}
