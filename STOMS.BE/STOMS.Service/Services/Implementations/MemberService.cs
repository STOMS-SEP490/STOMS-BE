using AutoMapper;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;
using STOMS.Repository.UnitOfWork;
using STOMS.Service.BussinessModel;
using STOMS.Service.Common;
using STOMS.Service.Services.Common;
using STOMS.Service.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.IO;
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
            existing.UpdatedAt = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified);
            GetRepository().Update(existing);
            await UnitOfWork.SaveChangesAsync();
            return await GetByIdAsync(memberId, includeDetails: true);
        }
    

    public async Task<PagedResult<MemberTeachingScheduleBMResponse>> GetMemberTeachingScheduleAsync(long memberId, MemberTeachingScheduleBM request)
        {

            var member = await UnitOfWork.MemberRepository.GetByIdAsync(memberId);

            if (member == null)
                throw new ArgumentException("MemberId không tồn tại");

            var (sessions, totalItems) = await UnitOfWork.MemberRepository
            .GetMemberTeachingScheduleAsync(
                memberId,
                request.FromDate,
                request.ToDate,
                request.Keyword,
                request.Status.HasValue ? (short)request.Status.Value : (short?)null,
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
    }
}
