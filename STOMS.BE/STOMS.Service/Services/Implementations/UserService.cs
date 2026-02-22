using AutoMapper;
using Microsoft.EntityFrameworkCore;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;
using STOMS.Repository.UnitOfWork;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Common;
using STOMS.Service.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Implementations
{
    public class UserService : CrudService<User, UserBM>, IUserService
    {
        /// <summary>Hash của mật khẩu mặc định "stoms123" (BCrypt).</summary>
        private static readonly string DefaultPasswordHash = BCrypt.Net.BCrypt.HashPassword("stoms123");

        private static readonly EmailAddressAttribute EmailValidator = new EmailAddressAttribute();

        private readonly IMapper _mapper;

        public UserService(IUnitOfWork unitOfWork, IMapper mapper)
            : base(unitOfWork, mapper)
        {
            _mapper = mapper;
        }

        protected override IEntityRepository<User> GetRepository()
            => UnitOfWork.UserRepository;

        public override async Task<UserBM> CreateAsync(UserBM model)
        {
            if (model == null)
                throw new ArgumentException("Dữ liệu user không hợp lệ");
            var email = model.Email?.Trim();
            if (string.IsNullOrWhiteSpace(email))
                throw new ArgumentException("Email không được rỗng");
            if (!EmailValidator.IsValid(email))
                throw new ArgumentException($"Email không đúng định dạng: {email}");
            return await base.CreateAsync(model);
        }

        public override async Task<PagedResult<UserBM>> GetPagedFilteredAsync(UserBM filter, int pageNumber, int pageSize)
        {
            var repositoryFilter = _mapper.Map<User>(filter);
            var (entities, total) = await UnitOfWork.UserRepository.GetPagedWithDetailsAsync(repositoryFilter, pageNumber, pageSize, filter.IsActive);
            var items = _mapper.Map<IReadOnlyList<UserBM>>(entities);
            var totalPages = (int)Math.Ceiling((double)total / pageSize);
            return new PagedResult<UserBM>
            {
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalItems = total,
                TotalPages = totalPages,
                Items = items
            };
        }

        public async Task<IReadOnlyList<UserBM>> CreateBulkAsync(long roleId, IReadOnlyList<string> emails)
        {
            if (emails == null || emails.Count == 0)
                return Array.Empty<UserBM>();

            var roleExists = await UnitOfWork.RoleRepository.GetByIdAsync(roleId) != null;
            if (!roleExists)
                throw new ArgumentException("RoleId không tồn tại");

            // Một user lỗi (email trùng, rỗng, hoặc lỗi DB) → rollback toàn bộ, không tạo user nào.
            await using var transaction = await UnitOfWork.DbContext.Database.BeginTransactionAsync();
            try
            {
                var entities = new List<User>();
                foreach (var email in emails)
                {
                    var trimmed = email?.Trim();
                    if (string.IsNullOrWhiteSpace(trimmed))
                        throw new ArgumentException("Email không được rỗng");
                    if (!EmailValidator.IsValid(trimmed))
                        throw new ArgumentException($"Email không đúng định dạng: {trimmed}");

                    var emailExists = await UnitOfWork.DbContext.Users.AnyAsync(u => u.Email.ToLower() == trimmed.ToLower());
                    if (emailExists)
                        throw new ArgumentException($"Email đã tồn tại: {trimmed}");

                    var entity = new User
                    {
                        Email = trimmed,
                        PasswordHash = DefaultPasswordHash,
                        IsActive = true,
                        RoleId = roleId,
                        CreatedAt = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified)
                    };
                    await UnitOfWork.UserRepository.AddAsync(entity);
                    entities.Add(entity);
                }

                await UnitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();
                return entities.Select(e => _mapper.Map<UserBM>(e)).ToList();
            }
            catch
            {
                try { await transaction.RollbackAsync(); } catch { /* bỏ qua lỗi khi rollback */ }
                throw;
            }
        }

        public async Task<UserBM?> SetActiveAsync(long userId, bool isActive)
        {
            var entity = await UnitOfWork.UserRepository.GetByIdAsync(userId, trackChanges: true);
            if (entity == null)
                return null;
            entity.IsActive = isActive;
            UnitOfWork.UserRepository.Update(entity);
            await UnitOfWork.SaveChangesAsync();
            return _mapper.Map<UserBM>(entity);
        }

        public async Task<IReadOnlyList<UserBM>> AssignRoleAsync(long roleId, IReadOnlyList<long> userIds)
        {
            if (userIds == null || userIds.Count == 0)
                return Array.Empty<UserBM>();

            var roleExists = await UnitOfWork.RoleRepository.GetByIdAsync(roleId) != null;
            if (!roleExists)
                throw new ArgumentException("RoleId không tồn tại");

            await using var transaction = await UnitOfWork.DbContext.Database.BeginTransactionAsync();
            try
            {
                var updated = new List<UserBM>();
                foreach (var userId in userIds)
                {
                    var entity = await UnitOfWork.UserRepository.GetByIdAsync(userId, trackChanges: true);
                    if (entity == null)
                        throw new ArgumentException($"User không tồn tại: UserId = {userId}");
                    entity.RoleId = roleId;
                    UnitOfWork.UserRepository.Update(entity);
                    updated.Add(_mapper.Map<UserBM>(entity));
                }
                await UnitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();
                return updated;
            }
            catch
            {
                try { await transaction.RollbackAsync(); } catch { }
                throw;
            }
        }
    }
}
