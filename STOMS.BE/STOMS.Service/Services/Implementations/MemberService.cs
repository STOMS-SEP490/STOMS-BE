using System.ComponentModel.DataAnnotations;
using AutoMapper;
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
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Implementations
{
    public class MemberService : CrudService<Member, MemberBM>, IMemberService
    {
        private static readonly EmailAddressAttribute EmailValidator = new EmailAddressAttribute();

        private readonly IMapper _mapper;
        private readonly IImageStorageService _imageStorageService;

        public MemberService(IUnitOfWork unitOfWork, IMapper mapper, IImageStorageService imageStorageService)
            : base(unitOfWork, mapper)
        {
            _mapper = mapper;
            _imageStorageService = imageStorageService;
        }

        protected override IEntityRepository<Member> GetRepository()
            => UnitOfWork.MemberRepository;

        public override async Task<MemberBM> GetByIdAsync(long id, bool includeDetails = true)
        {
            var entity = includeDetails
                ? await UnitOfWork.MemberRepository.GetByIdWithDetailsAsync(id)
                : await UnitOfWork.MemberRepository.GetByIdAsync(id);

            if (entity == null)
                return null;

            var bm = _mapper.Map<MemberBM>(entity);

            // Đảm bảo TotalMembers khớp DB (count theo team_id)
            if (bm.Team != null && bm.TeamId > 0)
            {
                bm.Team.TotalMembers = await UnitOfWork.MemberRepository.CountByTeamIdAsync(bm.TeamId);
            }

            return bm;
        }

        public override async Task<MemberBM> CreateAsync(MemberBM model)
        {
            if (model == null)
                throw new ArgumentException("Request không hợp lệ");

            model.Email = (model.Email ?? "").Trim();
            model.FullName = (model.FullName ?? "").Trim();

            if (string.IsNullOrWhiteSpace(model.Email))
                throw new ArgumentException("Email không được để trống");

            if (!EmailValidator.IsValid(model.Email))
                throw new ArgumentException("Email không đúng định dạng");

            if (string.IsNullOrWhiteSpace(model.FullName))
                throw new ArgumentException("Họ tên không được để trống");

            if (!model.RoleId.HasValue)
                throw new ArgumentException("RoleId không được để trống");

            var allowedRoleIds = new HashSet<long> { (long)StaffRole.Teacher, (long)StaffRole.Ta };
            if (!allowedRoleIds.Contains(model.RoleId.Value))
                throw new ArgumentException($"Vai trò chỉ được phép là Giảng viên hoặc Sinh viên.");

            // Email unique trong members
            var existing = await UnitOfWork.MemberRepository.GetByEmailAsync(model.Email);
            if (existing != null)
            {
                var fullName = string.IsNullOrWhiteSpace(existing.FullName) ? "Không xác định" : existing.FullName;
                throw new ConflictException($"Email đã tồn tại ở thành viên \"{fullName}\".");
            }

            var now = VietnamTimeHelper.Now();

            // Các field còn lại: nếu không truyền thì lưu rỗng (""), riêng TeamId/AvatarUrl có thể null
            var entity = new Member
            {
                UserId = null,
                Email = model.Email,
                FullName = model.FullName,
                RoleId = model.RoleId.Value,
                TeamId = null,
                AvatarUrl = null,
                Phone = (model.Phone ?? string.Empty).Trim(),
                Address = (model.Address ?? string.Empty).Trim(),
                Cin = (model.Cin ?? string.Empty).Trim(),
                BankCode = (model.BankCode ?? string.Empty).Trim(),
                BankName = (model.BankName ?? string.Empty).Trim(),
                TaxNumber = (model.TaxNumber ?? string.Empty).Trim(),
                CreatedAt = now,
                UpdatedAt = now
            };

            await UnitOfWork.MemberRepository.AddAsync(entity);
            await UnitOfWork.SaveChangesAsync();

            var created = await GetByIdAsync(entity.MemberId, includeDetails: true);
            return created ?? _mapper.Map<MemberBM>(entity);
        }

        public override async Task<PagedResult<MemberBM>> GetPagedFilteredAsync(MemberBM filter, int pageNumber, int pageSize)
        {
            var repo = UnitOfWork.MemberRepository;

            // Tự build filter entity để không bị ảnh hưởng mapping ignore MemberId/UserId
            var entityFilter = new Member
            {
                MemberId = filter.MemberId,
                UserId = filter.UserId,
                Email = filter.Email,
                TeamId = filter.TeamId,
                RoleId = filter.RoleId,
                FullName = filter.FullName,
                Phone = filter.Phone,
                Address = filter.Address,
                Cin = filter.Cin,
                BankCode = filter.BankCode,
                BankName = filter.BankName,
                TaxNumber = filter.TaxNumber,
                CreatedAt = filter.CreatedAt,
                UpdatedAt = filter.UpdatedAt
            };

            var (entities, total) = await repo.GetPagedWithDetailsAsync(
                entityFilter,
                pageNumber,
                pageSize);

            // Filter theo User.RoleId sau khi query (Member entity không có field này)
            IReadOnlyList<Member> filteredEntities = entities;
            int filteredTotal = total;
            if (filter.UserRoleId.HasValue && filter.UserRoleId.Value > 0)
            {
                filteredEntities = entities
                    .Where(m => m.User != null && m.User.RoleId == filter.UserRoleId.Value)
                    .ToList();
                filteredTotal = filteredEntities.Count;
            }

            var items = _mapper.Map<IReadOnlyList<MemberBM>>(filteredEntities);
            var totalPages = (int)Math.Ceiling((double)filteredTotal / pageSize);

            return new PagedResult<MemberBM>
            {
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalItems = filteredTotal,
                TotalPages = totalPages,
                Items = items
            };
        }

        public async Task<MemberBM> UploadAvatarAsync(long memberId, Stream fileStream, string fileName, string contentType, long contentLength)
        {
            var existing = await UnitOfWork.MemberRepository.GetByIdAsync(memberId);
            if (existing == null)
                throw new NotFoundException("Không tìm thấy thành viên.");

            var avatarUrl = await _imageStorageService.UploadAvatarAsync(
                memberId,
                fileStream,
                fileName,
                contentType,
                contentLength);

            existing.AvatarUrl = avatarUrl;
            existing.UpdatedAt = VietnamTimeHelper.Now();
            await UnitOfWork.SaveChangesAsync();

            var result = await GetByIdAsync(memberId, includeDetails: true);
            return result ?? throw new NotFoundException("Không tìm thấy thành viên.");
        }


        public async Task<PagedResult<MemberTeachingScheduleBMResponse>> GetMemberTeachingScheduleAsync(long memberId, MemberTeachingScheduleBM request)
        {
            var statusList = request.Status?
                 .Select(s =>
                 {
                     var value = s?.Trim();

                     if (Enum.TryParse<SessionStatus>(value, true, out var status))
                         return (short)status;

                     return (short?)null;
                 })
                 .Where(s => s.HasValue)
                 .Select(s => s!.Value)
                 .ToList();

            if (request.Status != null && request.Status.Any() && statusList != null && statusList.Count != request.Status.Count)
            {
                throw new ArgumentException("Có giá trị status không hợp lệ.");
            }
            var (sessions, totalItems) = await UnitOfWork.MemberRepository
            .GetMemberTeachingScheduleAsync(
                memberId,
                request.FromDate,
                request.ToDate,
                request.Keyword,
                statusList,
                request.PageNumber,
                request.PageSize);

            var items = sessions.Select(s => new MemberTeachingScheduleBMResponse
            {
                SessionId = s.SessionId,
                SessionNo = s.SessionNo,
                SessionTitle =
                 s.SubjectSession?.Title
                 ?? s.EventSession?.Title
                 ?? string.Empty,

                StartAt = s.StartAt,
                EndAt = s.EndAt,
                Location = s.Location,
                IsOnline = s.IsOnline,
                Notes = s.Notes,
                Status = (SessionStatus)s.Status,

                Request = s.Request == null ? null : new RequestScheduleBM
                {
                    RequestId = s.Request.RequestId,
                    RequestCode = s.Request.RequestCode,
                    RequestName = s.Request.RequestName,
                    StartDate = s.Request.StartDate,
                    Note = s.Request.Note,
                    Status = (RequestStatus)s.Request.Status
                },

                Members = s.Assignments?
                .Where(a => a.Status == (short)AssignmentStatus.Approved && a.StaffMember != null)
                .Select(a => new MemberScheduleBM
                {
                    MemberId = a.StaffMember.MemberId,
                    UserId = a.StaffMember.UserId,
                    Email = a.StaffMember.Email ?? a.StaffMember.User?.Email,
                    TeamId = a.StaffMember.TeamId,
                    AvatarUrl = a.StaffMember.AvatarUrl,
                    FullName = a.StaffMember.FullName,
                    Phone = a.StaffMember.Phone,
                    StaffRole = a.StaffRole,
                    TeamName = a.StaffMember.Team?.TeamName
                })
                .ToList() ?? new List<MemberScheduleBM>()
            }).ToList();

            return new PagedResult<MemberTeachingScheduleBMResponse>
            {
                Items = items,
                TotalItems = totalItems,
                PageNumber = request.PageNumber,
                PageSize = request.PageSize
            };
        }

        public Task<bool> IsPhoneDuplicateAsync(long memberId, string phone) =>
            UnitOfWork.MemberRepository.IsPhoneDuplicateAsync(memberId, phone);

        public Task<bool> IsCinDuplicateAsync(long memberId, string cin) =>
            UnitOfWork.MemberRepository.IsCinDuplicateAsync(memberId, cin);

        public async Task<MemberBM> UpdateByManagerAsync(long memberId, MemberBM model, long currentUserId)
        {
            if (memberId <= 0)
                throw new ArgumentException("Mã thành viên không hợp lệ");

            if (model == null)
                throw new ArgumentException("Request không hợp lệ");

            model.FullName = (model.FullName ?? "").Trim();
            model.Phone = (model.Phone ?? "").Trim();
            model.Address = model.Address?.Trim();
            model.Cin = (model.Cin ?? "").Trim();
            model.BankCode = model.BankCode?.Trim();
            model.BankName = model.BankName?.Trim();
            model.TaxNumber = model.TaxNumber?.Trim();

            // Validate bắt buộc + format/length
            if (string.IsNullOrWhiteSpace(model.FullName))
                throw new ArgumentException("Họ tên không được để trống");
            if (string.IsNullOrWhiteSpace(model.Phone))
                throw new ArgumentException("Số điện thoại không được để trống");
            if (string.IsNullOrWhiteSpace(model.Cin))
                throw new ArgumentException("CCCD không được để trống");

            if (model.FullName.Length > 120)
                throw new ArgumentException("Họ tên tối đa 120 ký tự");
            if (model.Phone.Length != 10 || !Regex.IsMatch(model.Phone, @"^\d{10}$"))
                throw new ArgumentException("Số điện thoại phải gồm đúng 10 chữ số");
            if (!string.IsNullOrEmpty(model.Address) && model.Address.Length > 255)
                throw new ArgumentException("Địa chỉ tối đa 255 ký tự");
            if (model.Cin.Length != 12 || !Regex.IsMatch(model.Cin, @"^\d{12}$"))
                throw new ArgumentException("CCCD phải gồm đúng 12 chữ số");
            if (!string.IsNullOrEmpty(model.BankCode) && model.BankCode.Length > 30)
                throw new ArgumentException("Mã ngân hàng tối đa 30 ký tự");
            if (!string.IsNullOrEmpty(model.BankName) && model.BankName.Length > 30)
                throw new ArgumentException("Tên ngân hàng tối đa 30 ký tự");
            if (!string.IsNullOrEmpty(model.TaxNumber) && model.TaxNumber.Length > 30)
                throw new ArgumentException("Mã số thuế tối đa 30 ký tự");

            var existing = await UnitOfWork.MemberRepository.GetByIdAsync(memberId, trackChanges: true);
            if (existing == null)
                throw new NotFoundException("Không tìm thấy thành viên");

            if (await UnitOfWork.MemberRepository.IsPhoneDuplicateAsync(memberId, model.Phone))
                throw new ConflictException("Số điện thoại đã tồn tại");

            if (await UnitOfWork.MemberRepository.IsCinDuplicateAsync(memberId, model.Cin))
                throw new ConflictException("CCCD đã tồn tại");

            var now = VietnamTimeHelper.Now();

            existing.FullName = model.FullName;
            existing.Phone = model.Phone;
            existing.Address = model.Address ?? string.Empty;
            existing.Cin = model.Cin;
            existing.BankCode = model.BankCode ?? string.Empty;
            existing.BankName = model.BankName ?? string.Empty;
            existing.TaxNumber = model.TaxNumber ?? string.Empty;
            existing.UpdatedAt = now;

            UnitOfWork.MemberRepository.Update(existing);

            // Audit log
            var actor = await UnitOfWork.UserRepository.GetByIdAsync(currentUserId);
            var actorEmail = actor?.Email ?? "Không xác định";
            await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                userId: currentUserId,
                entityType: (short)AuditEntityType.Member,
                action: "MANAGER_UPDATE_MEMBER",
                description: $"{actorEmail} đã cập nhật hồ sơ thành viên {existing.FullName} (MemberId: {existing.MemberId}).",
                entityId: existing.MemberId
            );

            await UnitOfWork.SaveChangesAsync();
            var updated = await GetByIdAsync(existing.MemberId, includeDetails: true);
            return updated ?? _mapper.Map<MemberBM>(existing);
        }

        public async Task<MemberBM> AssignMemberRoleAsync(long memberId, long roleId, long currentUserId)
        {
            if (memberId <= 0)
                throw new ArgumentException("Mã thành viên không hợp lệ.");

            var allowedRoleIds = new HashSet<long>
            {
                (long)StaffRole.Teacher,
                (long)StaffRole.Ta
            };

            if (!allowedRoleIds.Contains(roleId))
                throw new ArgumentException("Vai trò chỉ được phép là Giảng viên hoặc Sinh viên.");

            var existing = await UnitOfWork.MemberRepository.GetByIdAsync(memberId);
            if (existing == null)
                throw new NotFoundException("Không tìm thấy thành viên.");

            // kiểm tra User gắn với Member
            if (existing.UserId != null)
            {
                var user = await UnitOfWork.UserRepository.GetByIdAsync(existing.UserId.Value);

                if (user != null)
                {
                    // nếu User đang là Teacher hoặc TA
                    // mà gán Member role ngược lại thì báo lỗi
                    if (
                        (user.RoleId == (long)StaffRole.Teacher && roleId == (long)StaffRole.Ta) ||
                        (user.RoleId == (long)StaffRole.Ta && roleId == (long)StaffRole.Teacher)
                    )
                    {
                        throw new ConflictException(
                            "Không thể gán vai trò thành viên (Giảng viên/ Sinh viên) khác với vai trò hiện tại của người dùng."
                        );
                    }
                }
            }

            // No change
            if (existing.RoleId == roleId)
            {
                var unchanged = await GetByIdAsync(memberId, includeDetails: true);
                return unchanged ?? throw new NotFoundException("Không tìm thấy thành viên.");
            }

            existing.RoleId = roleId;
            existing.UpdatedAt = VietnamTimeHelper.Now();

            await UnitOfWork.SaveChangesAsync();

            var result = await GetByIdAsync(memberId, includeDetails: true);
            return result ?? throw new NotFoundException("Không tìm thấy thành viên.");
        }

        public override async Task<MemberBM> UpdateAsync(long id, MemberBM model)
        {
            // Dùng GetByIdAsync (tracked, Include User) — không dùng GetByIdWithDetailsAsync (AsNoTracking + graph lớn) khi Update.
            var existing = await UnitOfWork.MemberRepository.GetByIdAsync(id);

            if (existing == null)
                throw new NotFoundException("Không tìm thấy người dùng.");

            model.FullName = (model.FullName ?? "").Trim();
            model.Phone = (model.Phone ?? "").Trim();
            model.Address = model.Address?.Trim();
            model.Cin = (model.Cin ?? "").Trim();
            model.BankCode = model.BankCode?.Trim();
            model.BankName = model.BankName?.Trim();
            model.TaxNumber = model.TaxNumber?.Trim();

            ValidateMemberProfileForUpdateOrThrow(model);

            if (await UnitOfWork.MemberRepository.IsPhoneDuplicateAsync(id, model.Phone))
                throw new ConflictException("Số điện thoại đã tồn tại");

            if (await UnitOfWork.MemberRepository.IsCinDuplicateAsync(id, model.Cin))
                throw new ConflictException("CCCD đã tồn tại");

            // ===== NO CHANGE =====
            var hasProfileChanges =
                existing.FullName != model.FullName ||
                existing.Phone != model.Phone ||
                existing.Address != model.Address ||
                existing.Cin != model.Cin ||
                existing.BankCode != model.BankCode ||
                existing.BankName != model.BankName ||
                existing.TaxNumber != model.TaxNumber;

            if (!hasProfileChanges)
                return _mapper.Map<MemberBM>(existing);

            await using var transaction = await UnitOfWork.BeginTransactionAsync();

            try
            {
                // ===== OLD VALUES =====
                var changes = new List<string>();

                void TrackChange(string field, string oldVal, string newVal)
                {
                    if (oldVal != newVal)
                        changes.Add($"{field}: \"{oldVal}\" thành \"{newVal}\"");
                }

                TrackChange("FullName", existing.FullName, model.FullName);
                TrackChange("Phone", existing.Phone, model.Phone);
                TrackChange("Address", existing.Address, model.Address);
                TrackChange("Cin", existing.Cin, model.Cin);
                TrackChange("BankCode", existing.BankCode, model.BankCode);
                TrackChange("BankName", existing.BankName, model.BankName);
                TrackChange("TaxNumber", existing.TaxNumber, model.TaxNumber);

                // ===== UPDATE =====
                existing.FullName = model.FullName;
                existing.Phone = model.Phone;
                existing.Address = model.Address;
                existing.Cin = model.Cin;
                existing.BankCode = model.BankCode;
                existing.BankName = model.BankName;
                existing.TaxNumber = model.TaxNumber;
                existing.UpdatedAt = VietnamTimeHelper.Now();
                await UnitOfWork.SaveChangesAsync();

                // ===== AUDIT LOG =====

                var changeText = string.Join("; ", changes);
                var actorEmail = existing.User?.Email ?? "Không xác định";

                await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                    existing.UserId ?? throw new NotFoundException("UserId không tồn tại."),
                    (short)AuditEntityType.Member,
                    "UPDATE_MEMBER",
                    $"{actorEmail} đã cập nhật thông tin cá nhân. Thay đổi: {changeText}.",
                    existing.MemberId
                );

                await UnitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();

                return _mapper.Map<MemberBM>(existing);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        /// <summary>Quy tắc nghiệp vụ hồ sơ member (đồng bộ message với API cũ).</summary>
        private static void ValidateMemberProfileForUpdateOrThrow(MemberBM m)
        {
            if (string.IsNullOrWhiteSpace(m.FullName))
                throw new ArgumentException("Họ tên không được để trống");

            if (string.IsNullOrWhiteSpace(m.Phone))
                throw new ArgumentException("Số điện thoại không được để trống");

            if (string.IsNullOrWhiteSpace(m.Cin))
                throw new ArgumentException("CCCD không được để trống");

            if (m.FullName.Length > 120)
                throw new ArgumentException("Họ tên tối đa 120 ký tự");

            if (m.Phone.Length != 10)
                throw new ArgumentException("Số điện thoại phải gồm đúng 10 chữ số");

            if (!string.IsNullOrEmpty(m.Address) && m.Address.Length > 255)
                throw new ArgumentException("Địa chỉ tối đa 255 ký tự");

            if (m.Cin.Length != 12)
                throw new ArgumentException("CCCD phải gồm đúng 12 chữ số");

            if (!string.IsNullOrEmpty(m.BankCode) && m.BankCode.Length > 30)
                throw new ArgumentException("Mã ngân hàng tối đa 30 ký tự");

            if (!string.IsNullOrEmpty(m.BankName) && m.BankName.Length > 30)
                throw new ArgumentException("Tên ngân hàng tối đa 30 ký tự");

            if (!string.IsNullOrEmpty(m.TaxNumber) && m.TaxNumber.Length > 30)
                throw new ArgumentException("Mã số thuế tối đa 30 ký tự");

            if (!Regex.IsMatch(m.Phone, @"^\d{10}$"))
                throw new ArgumentException("Số điện thoại phải gồm đúng 10 chữ số");

            if (!Regex.IsMatch(m.Cin, @"^\d{12}$"))
                throw new ArgumentException("CCCD phải gồm đúng 12 chữ số");
        }
    }
}
