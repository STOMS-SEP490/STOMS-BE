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
    public class CategoryService : CrudService<Category, CategoryBM>, ICategoryService
    {
        private readonly IMapper _mapper;

        public CategoryService(IUnitOfWork unitOfWork, IMapper mapper)
            : base(unitOfWork, mapper)
        {
            _mapper = mapper;
        }

        protected override IEntityRepository<Category> GetRepository()
            => UnitOfWork.CategoryRepository;

        public async Task<CategoryBM> CreateAsync(CategoryBM model,long userId)
        {
            // 1. Validate Required + Trim
            if (string.IsNullOrWhiteSpace(model.CategoryName))
                throw new ArgumentException("CategoryName là bắt buộc");

            if (string.IsNullOrWhiteSpace(model.Description))
                throw new ArgumentException("Description là bắt buộc");

            model.CategoryName = model.CategoryName.Trim();
            model.Description = model.Description.Trim();

            // 2. Validate Length ≤ 255 
            if (model.CategoryName.Length > 255)
                throw new ArgumentException("CategoryName tối đa 255 ký tự");

            if (model.Description.Length > 255)
                throw new ArgumentException("Description tối đa 255 ký tự");

            // Validate Duplicate (ignore case + trim)
            var exists = await UnitOfWork.CategoryRepository.IsCategoryNameExistsAsync(model.CategoryName);

            if (exists)
                throw new ArgumentException("CategoryName đã tồn tại");

            // Transaction
            await using var transaction =
                await UnitOfWork.BeginTransactionAsync();

            try
            {
                var created = await base.CreateAsync(model);

                if (created == null)
                    return null;

                await UnitOfWork.SaveChangesAsync();
                

                var member = await UnitOfWork.MemberRepository.GetByUserIdAsync(userId);
                var actorName = member?.FullName ?? "Unknown";

                await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                    userId,
                    (short)AuditEntityType.Category,
                    "CREATE_CATEGORY",
                    $"{actorName} đã tạo category \"{created.CategoryName}\" " +
                    $"(ID: {created.CategoryId})",
                    created.CategoryId
                );
                await UnitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();
                return await GetByIdAsync(created.CategoryId);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<CategoryBM> UpdateAsync(long id, CategoryBM model,long userId)
        {
            var existing = await UnitOfWork.CategoryRepository.GetByIdAsync(id);

            if (existing == null)
                return default;

            if (string.IsNullOrWhiteSpace(model.CategoryName))
                throw new ArgumentException("CategoryName là bắt buộc");

            if (string.IsNullOrWhiteSpace(model.Description))
                throw new ArgumentException("Description là bắt buộc");

            model.CategoryName = model.CategoryName.Trim();
            model.Description = model.Description.Trim();

            if (model.CategoryName.Length > 255)
                throw new ArgumentException("CategoryName tối đa 255 ký tự");

            if (model.Description.Length > 255)
                throw new ArgumentException("Description tối đa 255 ký tự");

            var duplicate = await UnitOfWork.CategoryRepository
                .IsCategoryNameDuplicateAsync(id, model.CategoryName);

            if (duplicate)
                throw new ArgumentException("CategoryName đã tồn tại");

            // Check no-change trước transaction
            if (existing.CategoryName == model.CategoryName &&
                existing.Description == model.Description)
            {
                throw new ArgumentException("Không có thay đổi nào để cập nhật");
            }
            await using var transaction = await UnitOfWork.BeginTransactionAsync();

            try
            {
                //  Lưu giá trị cũ
                var oldName = existing.CategoryName;
                var oldDescription = existing.Description;

                // Update
                existing.CategoryName = model.CategoryName;
                existing.Description = model.Description;

                UnitOfWork.CategoryRepository.Update(existing);
                await UnitOfWork.SaveChangesAsync();

                //  So sánh thay đổi
                var changes = new List<string>();

                if (oldName != model.CategoryName)
                    changes.Add($"CategoryName: \"{oldName}\" thành \"{model.CategoryName}\"");

                if (oldDescription != model.Description)
                    changes.Add($"Description: \"{oldDescription}\" thành \"{model.Description}\"");

                var member = await UnitOfWork.MemberRepository.GetByUserIdAsync(userId);
                var actorName = member?.FullName ?? "Unknown";

                var changeText = changes.Any()
                    ? string.Join("; ", changes)
                    : "Không có thay đổi";

                await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                    userId,
                    (short)AuditEntityType.Category,
                    "UPDATE_CATEGORY",
                    $"{actorName} đã cập nhật category \"{existing.CategoryName}\" " +
                    $"(ID: {existing.CategoryId}). Thay đổi: {changeText}.",
                    existing.CategoryId
                );
                await UnitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();

                return await GetByIdAsync(id);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }
        public async Task<bool> DeleteAsync(long id, long userId)
        {
            // Check tồn tại
            var existing = await UnitOfWork.CategoryRepository.GetByIdAsync(id);
            if (existing == null)
                throw new ArgumentException("Category không tồn tại");

            // Check có thiết bị đang dùng category không
            var isUsed = await UnitOfWork.EquipmentRepository
                .IsCategoryInUseAsync(id);

            if (isUsed)
                throw new ArgumentException("Không thể xóa category vì đang có thiết bị sử dụng");

            await using var transaction = await UnitOfWork.BeginTransactionAsync();

            try
            {
                // Lưu info để log trước khi xóa
                var categoryName = existing.CategoryName;

                // Delete
                UnitOfWork.CategoryRepository.Delete(existing);
                await UnitOfWork.SaveChangesAsync();

                // Lấy người thực hiện
                var member = await UnitOfWork.MemberRepository.GetByUserIdAsync(userId);
                var actorName = member?.FullName ?? "Unknown";

                // Audit log
                await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                    userId,
                    (short)AuditEntityType.Category,
                    "DELETE_CATEGORY",
                    $"{actorName} đã xóa category \"{categoryName}\" " +
                    $"(ID: {id})",
                    id
                );
                await UnitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();
                return true;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

    }
}
