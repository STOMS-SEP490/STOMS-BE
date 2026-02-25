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
    public class EquipmentService : CrudService<Equipment, EquipmentBM>, IEquipmentService
    {
        private readonly IMapper _mapper;

        public EquipmentService(IUnitOfWork unitOfWork, IMapper mapper)
            : base(unitOfWork, mapper)
        {
            _mapper = mapper;
        }

        protected override IEntityRepository<Equipment> GetRepository()
            => UnitOfWork.EquipmentRepository;

        public override async Task<EquipmentBM> CreateAsync(EquipmentBM model)
        {
            // Validate Required + Trim 

            if (model.CategoryId <= 0)
                throw new ArgumentException("CategoryId là bắt buộc");

            if (string.IsNullOrWhiteSpace(model.EquipmentName))
                throw new ArgumentException("EquipmentName là bắt buộc");

            if (string.IsNullOrWhiteSpace(model.EquipmentCode))
                throw new ArgumentException("EquipmentCode là bắt buộc");

            if (string.IsNullOrWhiteSpace(model.SponsoredBy))
                throw new ArgumentException("SponsoredBy là bắt buộc");

            model.EquipmentName = model.EquipmentName.Trim();
            model.EquipmentCode = model.EquipmentCode.Trim();
            model.SponsoredBy = model.SponsoredBy?.Trim();
            model.Description = model.Description?.Trim();

            // Validate Length ≤ 255

            if (model.EquipmentName.Length > 255)
                throw new ArgumentException("EquipmentName tối đa 255 ký tự");

            if (model.EquipmentCode.Length > 255)
                throw new ArgumentException("EquipmentCode tối đa 255 ký tự");

            if (model.SponsoredBy.Length > 255)
                throw new ArgumentException("SponsoredBy tối đa 255 ký tự");


            // Validate Duplicate EquipmentCode

            var codeExists = await UnitOfWork.DbContext.Equipment
                .AnyAsync(x => x.EquipmentCode == model.EquipmentCode);

            if (codeExists)
                throw new ArgumentException("EquipmentCode đã tồn tại");

            // Validate FK Category tồn tại

            var categoryExists = await UnitOfWork.DbContext.Categories
                .AnyAsync(x => x.CategoryId == model.CategoryId);

            if (!categoryExists)
                throw new ArgumentException("CategoryId không tồn tại");

            // Default value

            model.CreatedAt = VietnamTimeHelper.Now();
            model.Status = EquipmentStatus.Available;
           
            // Transaction

            await using var transaction =
                await UnitOfWork.DbContext.Database.BeginTransactionAsync();

            try
            {
                var created = await base.CreateAsync(model);

                if (created == null)
                    return null;

                await UnitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();

                return await GetByIdAsync(created.EquipmentId);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public override async Task<EquipmentBM> UpdateAsync(long id, EquipmentBM model)
        {
            // Lấy equipment hiện tại
            var existing = await UnitOfWork.DbContext.Equipment
                .FirstOrDefaultAsync(x => x.EquipmentId == id);

            if (existing == null)
                throw new ArgumentException("Equipment không tồn tại");

            // Validate Required + Trim 

            if (model.CategoryId <= 0)
                throw new ArgumentException("CategoryId là bắt buộc");

            if (string.IsNullOrWhiteSpace(model.EquipmentName))
                throw new ArgumentException("EquipmentName là bắt buộc");

            if (string.IsNullOrWhiteSpace(model.EquipmentCode))
                throw new ArgumentException("EquipmentCode là bắt buộc");

            if (string.IsNullOrWhiteSpace(model.SponsoredBy))
                throw new ArgumentException("SponsoredBy là bắt buộc");

            model.EquipmentName = model.EquipmentName.Trim();
            model.EquipmentCode = model.EquipmentCode.Trim();
            model.SponsoredBy = model.SponsoredBy.Trim();
            model.HandoverMinute = model.HandoverMinute?.Trim();
            model.Description = model.Description?.Trim();

            // Validate Length

            if (model.EquipmentName.Length > 255)
                throw new ArgumentException("EquipmentName tối đa 255 ký tự");

            if (model.EquipmentCode.Length > 255)
                throw new ArgumentException("EquipmentCode tối đa 255 ký tự");

            if (model.SponsoredBy.Length > 255)
                throw new ArgumentException("SponsoredBy tối đa 255 ký tự");

            // Validate Duplicate EquipmentCode (trừ chính nó)

            var duplicate = await UnitOfWork.DbContext.Equipment
                .AnyAsync(x =>
                    x.EquipmentId != id &&
                    x.EquipmentCode == model.EquipmentCode);

            if (duplicate)
                throw new ArgumentException("EquipmentCode đã tồn tại");

            // Validate FK Category tồn tại

            var categoryExists = await UnitOfWork.DbContext.Categories
                .AnyAsync(x => x.CategoryId == model.CategoryId);

            if (!categoryExists)
                throw new ArgumentException("CategoryId không tồn tại");

            // Transaction

            await using var transaction =
                await UnitOfWork.DbContext.Database.BeginTransactionAsync();

            try
            {
                // Map dữ liệu update
                existing.CategoryId = model.CategoryId;
                existing.EquipmentName = model.EquipmentName;
                existing.EquipmentCode = model.EquipmentCode;
                existing.SponsoredBy = model.SponsoredBy;
                existing.HandoverMinute = model.HandoverMinute;
                existing.Description = model.Description;
                existing.ImgLink = model.ImgLink;

                UnitOfWork.EquipmentRepository.Update(existing);

                await UnitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();

                return await GetByIdAsync(existing.EquipmentId);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<EquipmentBM> UpdateStatusAsync(long id, string status)
        {
            // Lấy equipment hiện tại
            var existing = await UnitOfWork.DbContext.Equipment
                .FirstOrDefaultAsync(x => x.EquipmentId == id);

            if (existing == null)
                throw new ArgumentException("Equipment không tồn tại");

            // ===== KHÔNG cho update nếu đang BORROWED =====
            if (existing.Status == (short)EquipmentStatus.Borrowed)
                throw new InvalidOperationException(
                    "Thiết bị đang được mượn. Vui lòng cập nhật thông qua Equipment Borrowing.");

            // Validate Required + Trim

            if (string.IsNullOrWhiteSpace(status))
                throw new ArgumentException("Status là bắt buộc");

            status = status.Trim();

            // Cho phép FE gửi số hoặc tên enum (Available, Damaged, Lost, Unavailable)
            EquipmentStatus newStatus;
            if (short.TryParse(status, out var code))
            {
                if (!Enum.IsDefined(typeof(EquipmentStatus), (short)code))
                    throw new ArgumentException("Trạng thái không hợp lệ");
                newStatus = (EquipmentStatus)code;
            }
            else if (!Enum.TryParse<EquipmentStatus>(status, true, out newStatus))
            {
                throw new ArgumentException("Trạng thái không hợp lệ");
            }
            // chỉ cho phép 1,3,4,5
            var allowedStatuses = new[]
            {
                EquipmentStatus.Available,
                EquipmentStatus.Damaged,
                EquipmentStatus.Lost,
                EquipmentStatus.Unavailable
            };

            if (!allowedStatuses.Contains(newStatus))
            {
                throw new ArgumentException("Không được phép chuyển sang trạng thái này");
            }

            var now = VietnamTimeHelper.Now();

            var futureReservations = await UnitOfWork.DbContext.EquipmentReservations
                .Include(er => er.Reservation)
                .Where(er =>
                    er.EquipmentId == id &&
                    er.Reservation.EndAt >= now)
                .ToListAsync();

            if (newStatus is EquipmentStatus.Damaged or EquipmentStatus.Lost or EquipmentStatus.Unavailable)
            {
                foreach (var item in futureReservations)
                {
                    item.IsTemporarilyCancelled = true;
                }
            }
           

            // Transaction  

            await using var transaction =
                await UnitOfWork.DbContext.Database.BeginTransactionAsync();

            try
            {
                existing.Status = (short)newStatus;

                UnitOfWork.EquipmentRepository.Update(existing);

                await UnitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();

                return await GetByIdAsync(existing.EquipmentId);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }
    }
}
