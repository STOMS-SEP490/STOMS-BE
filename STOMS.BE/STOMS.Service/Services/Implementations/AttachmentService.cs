using AutoMapper;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;
using STOMS.Repository.UnitOfWork;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Common;
using STOMS.Service.Services.Helpers;
using STOMS.Service.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Implementations
{
    public class AttachmentService : CrudService<Attachment, AttachmentBM>, IAttachmentService
    {
        private readonly IMapper _mapper;
        private readonly IImageStorageService _imageStorageService;

        public AttachmentService(
            IUnitOfWork unitOfWork,
            IMapper mapper,
            IImageStorageService imageStorageService) : base(unitOfWork, mapper)
        {
            _mapper = mapper;
            _imageStorageService = imageStorageService;
        }

        protected override IEntityRepository<Attachment> GetRepository() => UnitOfWork.AttachmentRepository;

        public async Task<IReadOnlyList<AttachmentBM>> UploadForRequestAsync(
            long requestId,
            long uploadedByMemberId,
            IReadOnlyList<(Stream Stream, string FileName, string ContentType, long Length)> files)
        {
            if (requestId <= 0)
                throw new ArgumentException("RequestId không hợp lệ.");

            if (uploadedByMemberId <= 0)
                throw new ArgumentException("UploadedByMemberId không hợp lệ.");

            if (files == null || files.Count == 0)
                throw new ArgumentException("Danh sách file đính kèm không được để trống.");

            var request = await UnitOfWork.RequestRepository.GetByIdAsync(requestId);
            if (request == null)
                throw new ArgumentException($"Request với Id {requestId} không tồn tại.");

            var member = await UnitOfWork.MemberRepository.GetByIdAsync(uploadedByMemberId);
            if (member == null)
                throw new ArgumentException($"Member với Id {uploadedByMemberId} không tồn tại.");

            var createdEntities = new List<Attachment>();

            foreach (var f in files)
            {
                if (f.Stream == null || f.Length <= 0)
                    throw new ArgumentException("File đính kèm không hợp lệ.");

                var url = await _imageStorageService.UploadRequestAttachmentAsync(
                    requestId,
                    uploadedByMemberId,
                    f.Stream,
                    f.FileName,
                    f.ContentType ?? string.Empty,
                    f.Length);

                var entity = new Attachment
                {
                    RequestId = requestId,
                    UploadedByMemberId = uploadedByMemberId,
                    FileName = f.FileName,
                    FileUrl = url,
                    UploadedAt = VietnamTimeHelper.Now()
                };

                await UnitOfWork.AttachmentRepository.AddAsync(entity);
                createdEntities.Add(entity);
            }

            await UnitOfWork.SaveChangesAsync();
            return _mapper.Map<IReadOnlyList<AttachmentBM>>(createdEntities);
        }

    public async Task<IReadOnlyList<AttachmentBM>> ReplaceForRequestAsync(
        long requestId,
        long uploadedByMemberId,
        IReadOnlyList<(Stream Stream, string FileName, string ContentType, long Length)> files)
    {
        if (requestId <= 0)
            throw new ArgumentException("RequestId không hợp lệ.");

        if (uploadedByMemberId <= 0)
            throw new ArgumentException("UploadedByMemberId không hợp lệ.");

        if (files == null || files.Count == 0)
            throw new ArgumentException("Danh sách file đính kèm không được để trống.");

        var request = await UnitOfWork.RequestRepository.GetByIdAsync(requestId);
        if (request == null)
            throw new ArgumentException($"Request với Id {requestId} không tồn tại.");

        var member = await UnitOfWork.MemberRepository.GetByIdAsync(uploadedByMemberId);
        if (member == null)
            throw new ArgumentException($"Member với Id {uploadedByMemberId} không tồn tại.");

        var existing = await UnitOfWork.AttachmentRepository.GetAllAsync(x => x.RequestId == requestId);

        // Rule: nếu request đã có attachment thì member từ token phải trùng uploaded_by_member_id hiện có.
        if (existing.Any(x => x.UploadedByMemberId != uploadedByMemberId))
            throw new UnauthorizedAccessException("Bạn không có quyền cập nhật danh sách attachment của request này.");

        await using var tx = await UnitOfWork.BeginTransactionAsync();
        try
        {
            // Xóa toàn bộ attachment cũ của request trước khi thêm list mới.
            foreach (var oldItem in existing)
            {
                UnitOfWork.AttachmentRepository.Delete(oldItem);
            }

            var createdEntities = new List<Attachment>();
            foreach (var f in files)
            {
                if (f.Stream == null || f.Length <= 0)
                    throw new ArgumentException("File đính kèm không hợp lệ.");

                var url = await _imageStorageService.UploadRequestAttachmentAsync(
                    requestId,
                    uploadedByMemberId,
                    f.Stream,
                    f.FileName,
                    f.ContentType ?? string.Empty,
                    f.Length);

                var entity = new Attachment
                {
                    RequestId = requestId,
                    UploadedByMemberId = uploadedByMemberId,
                    FileName = f.FileName,
                    FileUrl = url,
                    UploadedAt = VietnamTimeHelper.Now()
                };

                await UnitOfWork.AttachmentRepository.AddAsync(entity);
                createdEntities.Add(entity);
            }

            await UnitOfWork.SaveChangesAsync();
            await tx.CommitAsync();
            return _mapper.Map<IReadOnlyList<AttachmentBM>>(createdEntities);
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }
    }
}
