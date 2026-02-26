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
    public class BorrowingService : CrudService<Borrowing, BorrowingBM>, IBorrowingService
    {
        private readonly IMapper _mapper;

        public BorrowingService(IUnitOfWork unitOfWork, IMapper mapper)
            : base(unitOfWork, mapper)
        {
            _mapper = mapper;
        }

        protected override IEntityRepository<Borrowing> GetRepository()
            => UnitOfWork.BorrowingRepository;

        public override async Task<BorrowingBM> CreateAsync(BorrowingBM model)
        {
            // 1. Validate Required + Trim

            if (model.BorrowedByMemberId <= 0)
                throw new ArgumentException("BorrowedByMemberId là bắt buộc");

            if (model.LentByMemberId <= 0)
                throw new ArgumentException("LentByMemberId là bắt buộc");

            if (model.ReturnedDueDate == null)
                throw new ArgumentException("ReturnedDueDate là bắt buộc");

            if (model.EquipmentBorrowings == null || !model.EquipmentBorrowings.Any())
                throw new ArgumentException("Phải có ít nhất 1 thiết bị mượn");

            model.Description = model.Description?.Trim();
            model.Note = model.Note?.Trim();

            if (model.ReturnedDueDate.Value <= VietnamTimeHelper.Now())
                throw new ArgumentException("ReturnedDueDate không hợp lệ");

            var equipmentIds = model.EquipmentBorrowings
                .Select(x => x.EquipmentId)
                .ToList();

            // Không được trùng thiết bị
            if (equipmentIds.Count != equipmentIds.Distinct().Count())
                throw new ArgumentException("Danh sách thiết bị bị trùng");

            // Check người mượn có tồn tại không 
            var borrowedMemberExists = await UnitOfWork.DbContext.Members
                 .AnyAsync(x => x.MemberId == model.BorrowedByMemberId);

            if (!borrowedMemberExists)
                throw new ArgumentException("BorrowedByMember không tồn tại");
            
            // Check người cho mượn có tồn tại không 
            var lentMemberExists = await UnitOfWork.DbContext.Members
            .AnyAsync(x => x.MemberId == model.LentByMemberId);

            if (!lentMemberExists)
                throw new ArgumentException("LentByMember không tồn tại");
            
            // Check thiết bị đó có tồn tại không?
            var existingEquipmentIds = await UnitOfWork.DbContext.Equipment
                                .Where(e => equipmentIds.Contains(e.EquipmentId))
                                .Select(e => e.EquipmentId)
                                .ToListAsync();

            var notFoundIds = equipmentIds.Except(existingEquipmentIds).ToList();

            if (notFoundIds.Any())
            {
                throw new ArgumentException(
                    $"Thiết bị không tồn tại: {string.Join(", ", notFoundIds)}");
            }

            // Check session nếu có truyền SessionId
            Session session = null;

            if (model.SessionId.HasValue)
            {
                session = await UnitOfWork.DbContext.Sessions
                    .FirstOrDefaultAsync(s => s.SessionId == model.SessionId.Value);

                if (session == null)
                    throw new ArgumentException("Session không tồn tại");

                if (session.BorrowingId != null)
                    throw new ArgumentException("Session này đã có đơn mượn");
            }

            // 2. Check đang được mượn

            var borrowedEquipments = await UnitOfWork.DbContext.EquipmentBorrowings
                                    .Where(x =>
                                        equipmentIds.Contains(x.EquipmentId) &&
                                        x.Status == (short)EquipmentBorrowingStatus.Borrowed)
                                    .Select(x => new
                                    {
                                        x.Equipment.EquipmentId,
                                        x.Equipment.EquipmentCode,
                                        x.Equipment.EquipmentName
                                    })
                                    .Distinct()
                                    .ToListAsync();

            if (borrowedEquipments.Any())
            {
                var message = string.Join(", ",
                    borrowedEquipments.Select(x => $"{x.EquipmentId} - {x.EquipmentCode} - {x.EquipmentName}"));

                throw new ArgumentException($"Thiết bị đang được mượn: {message}");
            }

            // 3. Check tình trạng thiết bị

            var invalidEquipments = await UnitOfWork.DbContext.Equipment
                                     .Where(e =>
                                         equipmentIds.Contains(e.EquipmentId) &&
                                         e.Status != (short)EquipmentStatus.Available)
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
                        $"{x.EquipmentId} - {x.EquipmentCode} - {x.EquipmentName} ({x.Status})"));

                throw new ArgumentException($"Thiết bị không khả dụng: {message}");
            }

            // 4. Check Reservation - Hybrid Smart Logic

            var borrowStart = VietnamTimeHelper.Now();
            var borrowEnd = model.ReturnedDueDate.Value;

            // Lấy tất cả reservation có overlap
            var overlappingReservations = await UnitOfWork.DbContext.EquipmentReservations
                            .Where(er =>
                                equipmentIds.Contains(er.EquipmentId) &&
                                er.IsTemporarilyCancelled != true &&
                                borrowEnd > er.Reservation.StartAt &&
                                borrowStart < er.Reservation.EndAt)
                            .Select(er => new
                            {
                                er.EquipmentId,
                                er.Equipment.EquipmentCode,
                                er.Equipment.EquipmentName,
                                er.Reservation.StartAt,
                                er.Reservation.EndAt
                            })
                             .ToListAsync();

            if (overlappingReservations.Any())
            {
                var conflictEquipments = overlappingReservations
                    .Where(r =>
                        !(borrowStart >= r.StartAt &&
                          borrowEnd <= r.EndAt))
                    .ToList();

                if (conflictEquipments.Any())
                {
                    var message = string.Join(", ",
                        conflictEquipments.Select(x =>
                            $"{x.EquipmentCode} ({x.StartAt:HH:mm}-{x.EndAt:HH:mm})"));

                    throw new ArgumentException(
                        $"Thiết bị đã có lịch đặt: {message}. " +
                        $"Bạn không thể mượn vượt quá khung giờ này.");
                }
            }
            // 5. Transaction

            await using var transaction =
                await UnitOfWork.DbContext.Database.BeginTransactionAsync();

            try
            {
                var entity = new Borrowing
                {
                    Status = (short)BorrowingStatus.Borrowed,
                    Description = model.Description,
                    Note = model.Note,
                    BorrowedByMemberId = model.BorrowedByMemberId,
                    LentByMemberId = model.LentByMemberId,
                    ReturnedDueDate = model.ReturnedDueDate,
                    CreatedAt = VietnamTimeHelper.Now()
                };

                foreach (var item in model.EquipmentBorrowings)
                {
                    entity.EquipmentBorrowings.Add(new EquipmentBorrowing
                    {
                        EquipmentId = item.EquipmentId,
                        Status = (short)EquipmentBorrowingStatus.Borrowed,
                        CheckinAt = VietnamTimeHelper.Now(),
                        CheckoutAt = null
                    });
                }

                UnitOfWork.DbContext.Borrowings.Add(entity);

                // Update Equipment.Status = BORROWED
                var equipmentsToUpdate = await UnitOfWork.DbContext.Equipment
                    .Where(e => equipmentIds.Contains(e.EquipmentId))
                    .ToListAsync();

                foreach (var equipment in equipmentsToUpdate)
                {
                    equipment.Status = (short)EquipmentStatus.Borrowed;
                }

                await UnitOfWork.SaveChangesAsync();
                // GÁN SESSION → BORROWING
                if (session != null)
                {
                    session.BorrowingId = entity.BorrowingId;
                    session.UpdatedAt = VietnamTimeHelper.Now();
                }

                await UnitOfWork.SaveChangesAsync();

                await transaction.CommitAsync();

                return await GetByIdAsync(entity.BorrowingId);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }


        public async Task<BorrowingBM> UpdateStatusAsync(long id, string status)
        {
            // Lấy borrowing hiện tại
            var existing = await UnitOfWork.DbContext.Borrowings
                .FirstOrDefaultAsync(x => x.BorrowingId == id);

            if (existing == null)
                throw new ArgumentException("Borrowing không tồn tại");

            // Validate Required + Trim

            if (string.IsNullOrWhiteSpace(status))
                throw new ArgumentException("Status là bắt buộc");

            status = status.Trim();

            // Cho phép gửi mã số (\"1\", \"2\", ...) hoặc tên enum (\"Borrowed\", \"Returned\", ...)
            short statusCode;
            if (short.TryParse(status, out var parsedCode))
            {
                statusCode = parsedCode;
            }
            else if (Enum.TryParse<BorrowingStatus>(status, true, out var statusEnum))
            {
                statusCode = (short)statusEnum;
            }
            else
            {
                throw new ArgumentException("Status không hợp lệ");
            }

            if (!Enum.IsDefined(typeof(BorrowingStatus), (BorrowingStatus)statusCode))
                throw new ArgumentException("Status không hợp lệ");

            // Transaction

            await using var transaction =
                await UnitOfWork.DbContext.Database.BeginTransactionAsync();

            try
            {
                existing.Status = statusCode;

                UnitOfWork.BorrowingRepository.Update(existing);

                await UnitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();

                return await GetByIdAsync(existing.BorrowingId);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public override async Task<BorrowingBM> UpdateAsync(long id, BorrowingBM model)
        {
            // 1. Lấy Borrowing hiện tại
            var existing = await UnitOfWork.DbContext.Borrowings
                .FirstOrDefaultAsync(x => x.BorrowingId == id);

            if (existing == null)
                throw new ArgumentException("Borrowing không tồn tại");

            // 2. Không cho chỉnh sửa nếu đã trả hết
            if (existing.Status == (short)BorrowingStatus.Returned)
                throw new ArgumentException("Phiếu mượn đã hoàn tất trả hết, không được chỉnh sửa");

            // 3. Trim dữ liệu
            model.Description = model.Description?.Trim();
            model.Note = model.Note?.Trim();

            // (Optional) Validate length nếu cần
            if (model.Description != null && model.Description.Length > 1000)
                throw new ArgumentException("Description tối đa 1000 ký tự");

            if (model.Note != null && model.Note.Length > 255)
                throw new ArgumentException("Note tối đa 255 ký tự");

            // 4. Transaction
            await using var transaction =
                await UnitOfWork.DbContext.Database.BeginTransactionAsync();

            try
            {
                existing.Description = model.Description;
                existing.Note = model.Note;

                UnitOfWork.BorrowingRepository.Update(existing);

                await UnitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();

                return await GetByIdAsync(existing.BorrowingId);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }
    }
}
