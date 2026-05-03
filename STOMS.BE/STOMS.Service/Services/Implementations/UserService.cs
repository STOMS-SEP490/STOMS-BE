using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Implementations;
using STOMS.Repository.Repositories.Interfaces;
using STOMS.Repository.UnitOfWork;
using STOMS.Service.BussinessModel;
using STOMS.Service.Common;
using STOMS.Service.Services.Common;
using STOMS.Service.Services.Helpers;
using STOMS.Service.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Implementations
{
    public class UserService : CrudService<User, UserBM>, IUserService
    {
        /// <summary>Hash của mật khẩu mặc định "stoms123" (BCrypt).</summary>
        private static readonly string DefaultPasswordHash = BCrypt.Net.BCrypt.HashPassword("stoms123");

        private static readonly EmailAddressAttribute EmailValidator = new EmailAddressAttribute();

        private readonly IMapper _mapper;
        private readonly INotificationService _notificationService;


        public UserService(IUnitOfWork unitOfWork, IMapper mapper, INotificationService notificationService)
            : base(unitOfWork, mapper)
        {
            _mapper = mapper;
            _notificationService = notificationService;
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

            // Chuẩn hóa email để lưu + check trùng.
            model.Email = email;

            var exists = await UnitOfWork.UserRepository.IsEmailExistsAsync(email);
            if (exists)
                throw new ConflictException($"Email đã tồn tại: {email}.");

            await using var transaction = await UnitOfWork.BeginTransactionAsync();
            try
            {
                var entity = _mapper.Map<User>(model);
                entity.CreatedAt ??= VietnamTimeHelper.Now();

                await UnitOfWork.UserRepository.AddAsync(entity);
                await UnitOfWork.SaveChangesAsync();

                // Nếu email member đã tồn tại:
                // - member.UserId == null => gán UserId cho user vừa tạo
                // - member.UserId != null => báo lỗi kèm FullName
                var existingMember = await UnitOfWork.MemberRepository.GetByEmailAsync(email, trackChanges: true);
                if (existingMember != null)
                {
                    if (existingMember.UserId == null)
                    {
                        existingMember.UserId = entity.UserId;
                        existingMember.UpdatedAt = VietnamTimeHelper.Now();
                        UnitOfWork.MemberRepository.Update(existingMember);
                    }
                    else
                    {
                        var fullName = string.IsNullOrWhiteSpace(existingMember.FullName)
                            ? "Không xác định"
                            : existingMember.FullName;
                        throw new ConflictException($"Email đã tồn tại ở thành viên \"{fullName}\".");
                    }
                }

                await UnitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();

                return _mapper.Map<UserBM>(entity);
            }
            catch
            {
                try { await transaction.RollbackAsync(); } catch { /* bỏ qua */ }
                throw;
            }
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

        public async Task<IReadOnlyList<UserBM>> CreateBulkAsync(long roleId, IReadOnlyList<UserBulkItemBM> items, long userId)
        {
            if (items == null || items.Count == 0)
                throw new ArgumentException("Danh sách người dùng không được rỗng.");

            if (roleId <= 0)
                throw new ArgumentException("Vai trò không hợp lệ.");

            var roleEntity = await UnitOfWork.RoleRepository.GetByIdAsync(roleId);
            if (roleEntity == null)
                throw new NotFoundException("Không tìm thấy vai trò.");

            var actorUser = await UnitOfWork.UserRepository.GetByIdAsync(userId);
            if (actorUser == null)
                throw new NotFoundException("Người thực hiện không tồn tại.");

            await using var transaction = await UnitOfWork.BeginTransactionAsync();
            try
            {
                var userEntities = new List<(User user, UserBulkItemBM item)>();
                var emailsInBatch = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var phonesInBatch = new HashSet<string>(StringComparer.Ordinal);
                var cinsInBatch = new HashSet<string>(StringComparer.Ordinal);

                foreach (var item in items)
                {
                    var trimmed = item.Email?.Trim();
                    if (string.IsNullOrWhiteSpace(trimmed))
                        throw new ArgumentException("Email không được để trống.");
                    if (!EmailValidator.IsValid(trimmed))
                        throw new ArgumentException("Email không đúng định dạng.");

                    if (!emailsInBatch.Add(trimmed))
                        throw new ConflictException($"Email bị trùng trong danh sách: {trimmed}.");

                    var exists = await UnitOfWork.UserRepository.IsEmailExistsAsync(trimmed);
                    if (exists)
                        throw new ConflictException($"Email đã tồn tại: {trimmed}.");

                    var userEntity = new User
                    {
                        Email = trimmed,
                        PasswordHash = DefaultPasswordHash,
                        IsActive = true,
                        RoleId = roleId,
                        CreatedAt = VietnamTimeHelper.Now()
                    };
                    await UnitOfWork.UserRepository.AddAsync(userEntity);
                    userEntities.Add((userEntity, item));
                }

                await UnitOfWork.SaveChangesAsync();

                foreach (var (user, item) in userEntities)
                {
                    var description = $"{actorUser.Email} đã tạo user '{user.Email}' với vai trò (roleId {roleId}) và tạo member tương ứng.";

                    await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                        userId,
                        (short)AuditEntityType.User,
                        "CREATE_USER",
                        description,
                        user.UserId
                    );
                }
                // chỉ map Member.RoleId khi User role là Teacher (4) hoặc Teaching Assistant (5)
                long? mappedMemberRoleId =
                    (roleId == (short)StaffRole.Ta || roleId == (short)StaffRole.Teacher)
                        ? roleId
                        : null;

                foreach (var (user, item) in userEntities)
                {
                    // Nếu email member đã tồn tại:
                    // - member.UserId == null => gán UserId cho user vừa tạo
                    // - member.UserId != null => báo lỗi kèm FullName
                    var existingMember = await UnitOfWork.MemberRepository.GetByEmailAsync(user.Email, trackChanges: true);
                    if (existingMember != null)
                    {
                        if (existingMember.UserId == null)
                        {

                            existingMember.UserId = user.UserId;
                            existingMember.UpdatedAt = VietnamTimeHelper.Now();
                            // ưu tiên role từ User
                            // nếu tạo user là Teacher hoặc TA thì update Member.RoleId theo User
                            // role khác thì giữ nguyên Member.RoleId
                            if (roleId == (short)StaffRole.Ta || roleId == (short)StaffRole.Teacher)
                            {
                                existingMember.RoleId = roleId;
                            }
                            UnitOfWork.MemberRepository.Update(existingMember);
                            continue;
                        }

                        var fullName = string.IsNullOrWhiteSpace(existingMember.FullName)
                            ? "Không xác định"
                            : existingMember.FullName;
                        throw new ConflictException($"Email đã tồn tại ở thành viên \"{fullName}\".");
                    }

                    var member = new Member
                    {
                        UserId = user.UserId,
                        Email = user.Email,
                        TeamId = item.TeamId,
                        FullName = item.FullName ?? "",
                        Phone = item.Phone ?? "",
                        Address = item.Address ?? "",
                        AvatarUrl = null,
                        Cin = item.Cin ?? "",
                        BankCode = item.BankCode ?? "",
                        BankName = item.BankName ?? "",
                        TaxNumber = item.TaxNumber ?? "",
                        // chỉ set role cho Teacher / TA
                        // role khác => null
                        RoleId = mappedMemberRoleId,

                        CreatedAt = VietnamTimeHelper.Now()
                    };

                    // Cho phép rỗng (""); chỉ validate khi có nhập.
                    if (!string.IsNullOrWhiteSpace(member.FullName))
                    {
                        member.FullName = member.FullName.Trim();
                        if (member.FullName.Length > 120)
                            throw new ArgumentException("Họ tên tối đa 120 ký tự.");
                    }

                    if (!string.IsNullOrWhiteSpace(member.Phone))
                    {
                        member.Phone = member.Phone.Trim();
                        if (member.Phone.Length != 10 || !Regex.IsMatch(member.Phone, @"^\d{10}$"))
                            throw new ArgumentException("Số điện thoại phải gồm đúng 10 chữ số.");

                        if (!phonesInBatch.Add(member.Phone))
                            throw new ConflictException($"Số điện thoại bị trùng trong danh sách: {member.Phone}.");

                        var phoneExists = await UnitOfWork.MemberRepository.IsPhoneDuplicateAsync(0, member.Phone);
                        if (phoneExists)
                            throw new ConflictException($"Số điện thoại đã tồn tại: {member.Phone}.");
                    }

                    if (!string.IsNullOrWhiteSpace(member.Address))
                    {
                        member.Address = member.Address.Trim();
                        if (member.Address.Length > 255)
                            throw new ArgumentException("Địa chỉ tối đa 255 ký tự.");
                    }

                    if (!string.IsNullOrWhiteSpace(member.Cin))
                    {
                        member.Cin = member.Cin.Trim();
                        if (member.Cin.Length != 12 || !Regex.IsMatch(member.Cin, @"^\d{12}$"))
                            throw new ArgumentException("CCCD phải gồm đúng 12 chữ số.");

                        if (!cinsInBatch.Add(member.Cin))
                            throw new ConflictException($"CCCD bị trùng trong danh sách: {member.Cin}.");

                        var cinExists = await UnitOfWork.MemberRepository.IsCinDuplicateAsync(0, member.Cin);
                        if (cinExists)
                            throw new ConflictException($"CCCD đã tồn tại: {member.Cin}.");
                    }

                    if (!string.IsNullOrWhiteSpace(member.BankCode))
                    {
                        member.BankCode = member.BankCode.Trim();
                        if (member.BankCode.Length > 30)
                            throw new ArgumentException("Mã ngân hàng tối đa 30 ký tự.");
                    }

                    if (!string.IsNullOrWhiteSpace(member.BankName))
                    {
                        member.BankName = member.BankName.Trim();
                        if (member.BankName.Length > 30)
                            throw new ArgumentException("Tên ngân hàng tối đa 30 ký tự.");
                    }

                    if (!string.IsNullOrWhiteSpace(member.TaxNumber))
                    {
                        member.TaxNumber = member.TaxNumber.Trim();
                        if (member.TaxNumber.Length > 30)
                            throw new ArgumentException("Mã số thuế tối đa 30 ký tự.");
                    }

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

        public async Task<UserBM?> SetActiveAsync(long userId, bool isActive, long actorUserId)
        {
            // Không thể cập nhật chính mình
            if (userId == actorUserId)
                throw new ArgumentException("Bạn không thể thay đổi trạng thái của chính mình.");

            var entity = await UnitOfWork.UserRepository.GetByIdAsync(userId, trackChanges: true);
            if (entity == null)
                throw new NotFoundException("Userid không tồn tại");

            // Nếu deactivate → cập nhật thời gian khóa; nếu activate → reset thời gian khóa
            // (không early-return theo IsActive vì còn liên quan LockedAt)
            entity.IsActive = isActive;
            entity.LockedAt = isActive ? null : VietnamTimeHelper.Now();
            UnitOfWork.UserRepository.Update(entity);

            // ===== Audit log =====
            var actor = await UnitOfWork.UserRepository.GetByIdAsync(actorUserId);
            if (actor == null)
                throw new NotFoundException("Người dùng không tồn tại.");
            var action = isActive ? "ACTIVATE_USER" : "DEACTIVATE_USER";
            var statusText = isActive ? "kích hoạt" : "vô hiệu hóa";
            var description = $"{actor.Email} đã {statusText} tài khoản {entity.Email}.";

            await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                userId: actorUserId,
                entityType: (short)AuditEntityType.User,
                action: action,
                description: description,
                entityId: entity.UserId
            );

            await UnitOfWork.SaveChangesAsync();
            return _mapper.Map<UserBM>(entity);
        }

        public async Task<IReadOnlyList<UserBM>> AssignRoleAsync(long roleId, IReadOnlyList<long> userIds, long currentUserId)
        {
            if (userIds == null || userIds.Count == 0)
                return Array.Empty<UserBM>();

            var distinctUserIds = userIds.Distinct().ToList();

            if (roleId <= 0)
                throw new ArgumentException("Vai trò không hợp lệ.");

            var roleEntity = await UnitOfWork.RoleRepository.GetByIdAsync(roleId);
            if (roleEntity == null)
                throw new NotFoundException("Không tìm thấy vai trò.");

            var currentUser = await UnitOfWork.UserRepository.GetByIdAsync(currentUserId);
            if (currentUser == null)
                throw new NotFoundException("Người thực hiện không tồn tại.");
            var now = VietnamTimeHelper.Now();
            var memberIdsToNotify = new List<long>();
            // Lấy tên role từ enum StaffRole
            var newRoleName = Enum.GetName(typeof(StaffRole), roleId) ?? "Unknown";

            await using var transaction = await UnitOfWork.BeginTransactionAsync();
            var transactionCommitted = false;
            try
            {
                var updated = new List<UserBM>();
                foreach (var userId in distinctUserIds)
                {
                    // Không cho đổi role chính mình
                    if (userId == currentUserId)
                        throw new ArgumentException("Không thể thay đổi vai trò của chính mình");
                    var entity = await UnitOfWork.UserRepository.GetByIdAsync(userId, trackChanges: true);
                    if (entity == null)
                        throw new NotFoundException($"Người dùng không tồn tại: UserId = {userId}");

                    // Manager không được đổi role của Manager khác
                    if (entity.RoleId == (long)StaffRole.Manager)
                    {
                        throw new ArgumentException("Không thể thay đổi vai trò của Quản lý khác");
                    }
                    var oldRoleId = entity.RoleId;

                    var roleChanged = oldRoleId != roleId;
                    // Nếu role không thay đổi → bỏ qua
                    if (!roleChanged)
                        continue;
                    // ===== HANDLE TEAM LOGIC =====

                    var member = await UnitOfWork.MemberRepository
                        .GetByUserIdAsync(entity.UserId);

                    if (member != null )
                    {
                       
                        // chỉ xử lý team khi member đang có team
                        if (member.TeamId != null)
                        {
                            var team = await UnitOfWork.TeamRepository
                                .GetByIdAsync(member.TeamId.Value, trackChanges: true);

                            // Nếu là leader → clear leader
                            if (team != null && team.LeaderMemberId == member.MemberId)
                            {
                                //team.LeaderMemberId = null;
                                //team.UpdatedAt = now;
                                //UnitOfWork.TeamRepository.Update(team);
                                 throw new ConflictException(
                                   $"Người dùng này hiện đang là trưởng nhóm của nhóm '{team.TeamName}'. " +
                                   $"Vui lòng cập nhật trưởng nhóm mới trước khi thay đổi vai trò."
                               );   
                            }
                        }
                    
                        // chỉ khi gán role Teacher (4) hoặc TA (5)
                        // thì Member.RoleId mới update theo User.RoleId
                        // role khác thì giữ nguyên
                        if (roleId == (long)StaffRole.Teacher || roleId == (long)StaffRole.Ta)
                        {
                            member.RoleId = roleId;
                        }
                        // chỉ khi gán role Teacher thì mới đá khỏi team
                        if (roleId == (long)StaffRole.Teacher)
                        {
                            member.TeamId = null;
                        }
                        UnitOfWork.MemberRepository.Update(member);

                       
                    }
                    // Lưu MemberId để push notification
                    if (member != null)
                    {
                        memberIdsToNotify.Add(member.MemberId);
                    }

                    var oldRoleName = Enum.GetName(typeof(StaffRole), oldRoleId) ?? "Unknown";
                    entity.RoleId = roleId;
                    UnitOfWork.UserRepository.Update(entity);

                    // Audit log đẹp hơn
                    var description = $"Quản lý '{currentUser.Email}' đã gán vai trò cho User '{entity.Email}' từ '{oldRoleName}' thành '{newRoleName}'.";

                    await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                        userId: currentUserId,
                        entityType: (short)AuditEntityType.User,
                        action: "ASSIGN_ROLE",
                        description: description,
                        entityId: entity.UserId
                    );

                    updated.Add(_mapper.Map<UserBM>(entity));

                }


                await UnitOfWork.SaveChangesAsync();

                await transaction.CommitAsync();
                transactionCommitted = true;

                // Gửi push sau khi commit để tránh user nhận thông báo khi giao dịch DB bị rollback
                if (memberIdsToNotify.Count > 0)
                {
                    await _notificationService.SendPushToMembersAsync(
                        memberIds: memberIdsToNotify,
                        type: "USER",
                        title: "Cập nhật vai trò",
                        message: $"Vai trò của bạn đã được cập nhật thành '{newRoleName}' bởi Quản lý '{currentUser.Email}'. Bạn hãy vào xem lại thông tin nhé!"
                    );
                }

                return updated;
            }
            catch
            {
                if (!transactionCommitted)
                    try { await transaction.RollbackAsync(); } catch { /* bỏ qua */ }
                throw;
            }
        }

        public async Task<UserBM?> ChangePasswordAsync(string oldPassword, string newPassword, long userId)
        {
            if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 6)
                throw new ArgumentException("Mật khẩu mới tối thiểu 6 ký tự");

            var entity = await UnitOfWork.UserRepository.GetByIdAsync(userId, trackChanges: true);
            if (entity == null)
                throw new NotFoundException("không tìm thấy người dùng");

            if (!entity.IsActive)
                throw new ArgumentException("Tài khoản đã bị vô hiệu hóa, không thể đổi mật khẩu");

            // Check mật khẩu cũ
            if (!BCrypt.Net.BCrypt.Verify(oldPassword, entity.PasswordHash))
                throw new ArgumentException("Mật khẩu cũ không đúng");

            // Check mật khẩu mới không trùng mật khẩu cũ
            if (BCrypt.Net.BCrypt.Verify(newPassword, entity.PasswordHash))
                throw new ArgumentException("Mật khẩu mới không được trùng mật khẩu cũ");

            entity.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword);
            entity.UpdatedAt = VietnamTimeHelper.Now();
            UnitOfWork.UserRepository.Update(entity);



            // Audit log: user tự đổi mật khẩu
            var description = $"User '{entity.Email}' đã thay đổi mật khẩu tài khoản họ.";
            await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                userId: userId,
                entityType: (short)AuditEntityType.User,
                action: "CHANGE_PASSWORD",
                description: description,
                entityId: entity.UserId
            );

            await UnitOfWork.SaveChangesAsync();
            return _mapper.Map<UserBM>(entity);
        }
    }
}
