using AutoMapper;
using Microsoft.EntityFrameworkCore;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;
using STOMS.Repository.UnitOfWork;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Common;
using STOMS.Service.Services.Helpers;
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

        /// <summary>
        /// Cập nhật user. Nếu đổi RoleId:
        /// - Nếu đổi từ Trưởng nhóm (2) sang role khác: gỡ LeaderMemberId của team hiện tại (về null).
        /// - Bất kỳ khi nào RoleId thay đổi: set Member.TeamId = null để gỡ member khỏi team hiện tại.
        /// </summary>
        public override async Task<UserBM> UpdateAsync(long id, UserBM model)
        {
            if (model == null)
                throw new ArgumentException("Dữ liệu user không hợp lệ");

            var repo = GetRepository();
            var existing = await repo.GetByIdAsync(id, trackChanges: true);
            if (existing == null)
            {
                return default;
            }

            var oldRoleId = existing.RoleId;
            var newRoleId = model.RoleId;

            // Lấy member + team hiện tại của user
            var member = await UnitOfWork.DbContext.Members
                .Include(m => m.Team)
                .FirstOrDefaultAsync(m => m.UserId == id);

            var roleChanged = oldRoleId != newRoleId;

            if (member != null && roleChanged)
            {
                // Nếu trước đó là Trưởng nhóm (2) mà đổi sang role khác
                if (oldRoleId == 2 && newRoleId != 2 && member.Team != null)
                {
                    if (member.Team.LeaderMemberId == member.MemberId)
                    {
                        member.Team.LeaderMemberId = null;
                        UnitOfWork.TeamRepository.Update(member.Team);
                    }
                }

                // Dù đổi sang role nào khác cũng gỡ member khỏi team hiện tại
                if (member.TeamId != null)
                {
                    member.TeamId = null;
                    UnitOfWork.MemberRepository.Update(member);
                }
            }

            _mapper.Map(model, existing);
            repo.Update(existing);

            await UnitOfWork.SaveChangesAsync();
            return _mapper.Map<UserBM>(existing);
        }

        public async Task<IReadOnlyList<UserBM>> CreateBulkAsync(long roleId, IReadOnlyList<UserBulkItemBM> items)
        {
            if (items == null || items.Count == 0)
                return Array.Empty<UserBM>();

            var roleExists = await UnitOfWork.RoleRepository.GetByIdAsync(roleId) != null;
            if (!roleExists)
                throw new ArgumentException("RoleId không tồn tại");

            await using var transaction = await UnitOfWork.DbContext.Database.BeginTransactionAsync();
            try
            {
                var userEntities = new List<(User user, UserBulkItemBM item)>();
                foreach (var item in items)
                {
                    var trimmed = item.Email?.Trim();
                    if (string.IsNullOrWhiteSpace(trimmed))
                        throw new ArgumentException("Email không được rỗng");
                    if (!EmailValidator.IsValid(trimmed))
                        throw new ArgumentException($"Email không đúng định dạng: {trimmed}");

                    var emailExists = await UnitOfWork.DbContext.Users.AnyAsync(u => u.Email.ToLower() == trimmed.ToLower());
                    if (emailExists)
                        throw new ArgumentException($"Email đã tồn tại: {trimmed}");

                    var userEntity = new User
                    {
                        Email = trimmed,
                        PasswordHash = DefaultPasswordHash,
                        IsActive = true,
                        RoleId = roleId,
                        CreatedAt = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified)
                    };
                    await UnitOfWork.UserRepository.AddAsync(userEntity);
                    userEntities.Add((userEntity, item));
                }

                await UnitOfWork.SaveChangesAsync();

                foreach (var (user, item) in userEntities)
                {
                    if (!HasMemberInfo(item))
                        continue;
                    var member = new Member
                    {
                        UserId = user.UserId,
                        TeamId = item.TeamId,
                        FullName = item.FullName ?? "",
                        Phone = item.Phone ?? "",
                        Address = item.Address ?? "",
                        AvatarUrl = item.AvatarUrl,
                        Cin = item.Cin ?? "",
                        BankCode = item.BankCode ?? "",
                        BankName = item.BankName ?? "",
                        TaxNumber = item.TaxNumber ?? "",
                        CreatedAt = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified)
                    };
                    await UnitOfWork.MemberRepository.AddAsync(member);
                }

                await UnitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();

                var result = new List<UserBM>();
                foreach (var (user, _) in userEntities)
                {
                    var withDetails = await GetByIdAsync(user.UserId, includeDetails: true);
                    if (withDetails != null)
                        result.Add(withDetails);
                }
                return result;
            }
            catch
            {
                try { await transaction.RollbackAsync(); } catch { /* bỏ qua */ }
                throw;
            }
        }

        private static bool HasMemberInfo(UserBulkItemBM item)
        {
            return !string.IsNullOrWhiteSpace(item.FullName)
                || !string.IsNullOrWhiteSpace(item.Phone)
                || !string.IsNullOrWhiteSpace(item.Address)
                || item.TeamId.HasValue
                || !string.IsNullOrWhiteSpace(item.AvatarUrl)
                || !string.IsNullOrWhiteSpace(item.Cin)
                || !string.IsNullOrWhiteSpace(item.BankCode)
                || !string.IsNullOrWhiteSpace(item.BankName)
                || !string.IsNullOrWhiteSpace(item.TaxNumber);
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

        public async Task<UserBM?> ChangePasswordAsync(long userId, string newPassword)
        {
            if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 6)
                throw new ArgumentException("Mật khẩu mới tối thiểu 6 ký tự");

            var entity = await UnitOfWork.UserRepository.GetByIdAsync(userId, trackChanges: true);
            if (entity == null)
                return null;

            if (!entity.IsActive)
                throw new ArgumentException("Tài khoản đã bị vô hiệu hóa, không thể đổi mật khẩu");

            entity.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword);
            entity.UpdatedAt = VietnamTimeHelper.Now();
            UnitOfWork.UserRepository.Update(entity);
            await UnitOfWork.SaveChangesAsync();
            return _mapper.Map<UserBM>(entity);
        }
    }
}
