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
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Implementations
{
    public class MemberService : CrudService<Member, MemberBM>, IMemberService
    {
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

        public override async Task<PagedResult<MemberBM>> GetPagedFilteredAsync(MemberBM filter, int pageNumber, int pageSize)
        {
            var repo = UnitOfWork.MemberRepository;

            // Tự build filter entity để không bị ảnh hưởng mapping ignore MemberId/UserId
            var entityFilter = new Member
            {
                MemberId = filter.MemberId,
                UserId = filter.UserId,
                TeamId = filter.TeamId,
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

            var items = _mapper.Map<IReadOnlyList<MemberBM>>(entities);
            var totalPages = (int)Math.Ceiling((double)total / pageSize);

            return new PagedResult<MemberBM>
            {
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalItems = total,
                TotalPages = totalPages,
                Items = items
            };
        }

        public async Task<MemberBM?> UploadAvatarAsync(long memberId, Stream fileStream, string fileName, string contentType, long contentLength)
        {
            var existing = await GetRepository().GetByIdAsync(memberId, trackChanges: false);
            if (existing == null)
                return null;

            var avatarUrl = await _imageStorageService.UploadAvatarAsync(
                memberId,
                fileStream,
                fileName,
                contentType,
                contentLength);

            existing = await GetRepository().GetByIdAsync(memberId, trackChanges: true);
            if (existing == null)
                return null;
            existing.AvatarUrl = avatarUrl;
            existing.UpdatedAt = VietnamTimeHelper.Now();
            GetRepository().Update(existing);
            await UnitOfWork.SaveChangesAsync();
            return await GetByIdAsync(memberId, includeDetails: true);
        }


        public async Task<PagedResult<MemberTeachingScheduleBMResponse>> GetMemberTeachingScheduleAsync(long memberId, MemberTeachingScheduleBM request)
        {

            var member = await UnitOfWork.MemberRepository.GetByIdAsync(memberId);

            if (member == null)
                throw new ArgumentException("MemberId không tồn tại");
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

            if (request.Status != null && request.Status.Any() && statusList.Count != request.Status.Count)
            {
                throw new ArgumentException("Có status không hợp lệ");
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
                    Email = a.StaffMember.User?.Email,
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

        public async Task<MemberBM> UpdateAsync(long memberId, MemberBM model, bool hasAvatarChanges = false)
        {
            var existing = await UnitOfWork.MemberRepository.GetByIdWithDetailsAsync(memberId);

            if (existing == null)
                throw new ArgumentException("Không tìm thấy người dùng");

            // ===== VALIDATE =====
            if (string.IsNullOrWhiteSpace(model.FullName))
                throw new ArgumentException("Họ tên không được để trống");

            if (string.IsNullOrWhiteSpace(model.Phone))
                throw new ArgumentException("Số điện thoại không được để trống");

            if (string.IsNullOrWhiteSpace(model.Address))
                throw new ArgumentException("Địa chỉ không được để trống");

            if (string.IsNullOrWhiteSpace(model.Cin))
                throw new ArgumentException("CCCD/CMND không được để trống");

            if (string.IsNullOrWhiteSpace(model.BankCode))
                throw new ArgumentException("Mã ngân hàng không được để trống");

            if (string.IsNullOrWhiteSpace(model.BankName))
                throw new ArgumentException("Tên ngân hàng không được để trống");

            // ===== TRIM =====
            model.FullName = model.FullName.Trim();
            model.Phone = model.Phone.Trim();
            model.Address = model.Address.Trim();
            model.Cin = model.Cin.Trim();
            model.BankCode = model.BankCode.Trim();
            model.BankName = model.BankName.Trim();
            model.TaxNumber = model.TaxNumber?.Trim();

            // ===== LENGTH =====
            if (model.FullName.Length > 120)
                throw new ArgumentException("Họ tên tối đa 120 ký tự");

            if (model.Phone.Length > 30)
                throw new ArgumentException("SĐT tối đa 30 ký tự");

            if (model.Address.Length > 255)
                throw new ArgumentException("Địa chỉ tối đa 255 ký tự");

            if (model.Cin.Length > 12)
                throw new ArgumentException("CCCD tối đa 12 ký tự");

            if (model.BankCode.Length > 30)
                throw new ArgumentException("Mã ngân hàng tối đa 30 ký tự");

            if (model.BankName.Length > 30)
                throw new ArgumentException("Tên ngân hàng tối đa 30 ký tự");

            if (!string.IsNullOrEmpty(model.TaxNumber) && model.TaxNumber.Length > 30)
                throw new ArgumentException("Mã số thuế tối đa 30 ký tự");

            // ===== REGEX =====
            if (!Regex.IsMatch(model.Phone, @"^0\d{9,10}$"))
                throw new ArgumentException("Số điện thoại không hợp lệ");

            if (!Regex.IsMatch(model.Cin, @"^\d{9,12}$"))
                throw new ArgumentException("CCCD/CMND không hợp lệ");

            // ===== DUPLICATE (nếu có rule) =====
            var isDuplicatePhone = await UnitOfWork.MemberRepository
                .IsPhoneDuplicateAsync(memberId, model.Phone);

            if (isDuplicatePhone)
                throw new ArgumentException("Số điện thoại đã tồn tại");

            var isDuplicateCin = await UnitOfWork.MemberRepository
                .IsCinDuplicateAsync(memberId, model.Cin);

            if (isDuplicateCin)
                throw new ArgumentException("CCCD/CMND đã tồn tại");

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
            {
                if (hasAvatarChanges)
                    return _mapper.Map<MemberBM>(existing);

                return _mapper.Map<MemberBM>(existing);
            }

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
                UnitOfWork.MemberRepository.Update(existing);
                await UnitOfWork.SaveChangesAsync();

                // ===== AUDIT LOG =====

                var changeText = string.Join("; ", changes);

                await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                    existing.UserId,
                    (short)AuditEntityType.Member,
                    "UPDATE_MEMBER",
                    $"{existing.User.Email} đã cập nhật thông tin cá nhân. Thay đổi: {changeText}.",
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
    }
}
