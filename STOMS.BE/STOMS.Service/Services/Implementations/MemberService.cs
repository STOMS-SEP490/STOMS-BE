using AutoMapper;
using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;
using STOMS.Repository.UnitOfWork;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Implementations
{
    public class MemberService : CrudService<Member, MemberBM>, IMemberService
    {
        private readonly IMapper _mapper;
        private readonly Cloudinary _cloudinary;

        private static readonly string[] AllowedImageTypes = { "image/jpeg", "image/png", "image/gif", "image/webp" };
        private const long MaxAvatarSizeBytes = 5 * 1024 * 1024; // 5 MB

        public MemberService(IUnitOfWork unitOfWork, IMapper mapper, Cloudinary cloudinary)
            : base(unitOfWork, mapper)
        {
            _mapper = mapper;
            _cloudinary = cloudinary;
        }

        protected override IEntityRepository<Member> GetRepository()
            => UnitOfWork.MemberRepository;

        public async Task<MemberBM?> UploadAvatarAsync(long memberId, Stream fileStream, string fileName, string contentType, long contentLength)
        {
            if (fileStream == null || contentLength <= 0)
                throw new ArgumentException("Vui lòng chọn file ảnh.");
            if (contentLength > MaxAvatarSizeBytes)
                throw new ArgumentException("Kích thước file tối đa 5 MB.");
            if (string.IsNullOrEmpty(contentType) || !AllowedImageTypes.Contains(contentType))
                throw new ArgumentException("Chỉ chấp nhận ảnh: JPEG, PNG, GIF, WebP.");

            var existing = await GetRepository().GetByIdAsync(memberId, trackChanges: false);
            if (existing == null)
                return null;

            string avatarUrl;
            var uploadParams = new ImageUploadParams
            {
                File = new FileDescription(fileName, fileStream),
                Folder = "members/avatars",
                PublicId = $"member_{memberId}_{Guid.NewGuid():N}"
            };
            var uploadResult = await _cloudinary.UploadAsync(uploadParams);
            if (uploadResult.Error != null)
                throw new ArgumentException($"Upload thất bại: {uploadResult.Error.Message}");
            avatarUrl = uploadResult.SecureUrl.ToString();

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
