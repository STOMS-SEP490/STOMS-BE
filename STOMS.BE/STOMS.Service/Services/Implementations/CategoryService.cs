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

        public async Task<CategoryBM> CreateAsync(CategoryBM model, long userId)
        {
            if (model == null)
                throw new ArgumentException("Dữ liệu gửi lên không hợp lệ.");

            // Validate "business": trim + không cho phép toàn khoảng trắng.
            // (Các validate Required/MaxLength cơ bản đã nằm ở DTO - DataAnnotations)
            model.CategoryId = 0; // đảm bảo tạo mới luôn do DB tự sinh khóa chính
            model.CategoryName = (model.CategoryName ?? string.Empty).Trim();
            model.Description = (model.Description ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(model.CategoryName))
                throw new ArgumentException("Tên danh mục là bắt buộc.");

            if (string.IsNullOrWhiteSpace(model.Description))
                throw new ArgumentException("Mô tả là bắt buộc.");

            var exists = await UnitOfWork.CategoryRepository.IsCategoryNameExistsAsync(model.CategoryName);
            if (exists)
                throw new ConflictException("Tên danh mục đã tồn tại.");

            await using var transaction = await UnitOfWork.BeginTransactionAsync();

            try
            {
                var created = await base.CreateAsync(model);

                if (created == null)
                    return default!;

                await UnitOfWork.SaveChangesAsync();

                var member = await UnitOfWork.MemberRepository.GetByUserIdAsync(userId);
                var actorName = member?.FullName ?? "Unknown";

                await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                    userId,
                    (short)AuditEntityType.Category,
                    "CREATE_CATEGORY",
                    $"{actorName} đã tạo category \"{created.CategoryName}\" (ID: {created.CategoryId})",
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
                return default!;

            if (model == null)
                throw new ArgumentException("Dữ liệu gửi lên không hợp lệ.");

            // Validate "business": trim + không cho phép toàn khoảng trắng.
            // (Các validate Required/MaxLength cơ bản đã nằm ở DTO - DataAnnotations)
            model.CategoryName = (model.CategoryName ?? string.Empty).Trim();
            model.Description = (model.Description ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(model.CategoryName))
                throw new ArgumentException("Tên danh mục là bắt buộc.");

            if (string.IsNullOrWhiteSpace(model.Description))
                throw new ArgumentException("Mô tả là bắt buộc.");

            var duplicate = await UnitOfWork.CategoryRepository
                .IsCategoryNameDuplicateAsync(id, model.CategoryName);

            if (duplicate)
                throw new ConflictException("Tên danh mục đã tồn tại.");

            // Check no-change trước transaction
            if (existing.CategoryName == model.CategoryName &&
                existing.Description == model.Description)
            {
                return await GetByIdAsync(id); 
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
