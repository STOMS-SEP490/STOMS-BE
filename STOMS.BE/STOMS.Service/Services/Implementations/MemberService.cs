using AutoMapper;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;
using STOMS.Repository.UnitOfWork;
using STOMS.Service.BussinessModel;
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
    }
}
