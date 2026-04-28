using AutoMapper;
using DocumentFormat.OpenXml.Vml.Office;
using Microsoft.EntityFrameworkCore;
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
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Implementations
{
    public class EquipmentService : CrudService<Equipment, EquipmentBM>, IEquipmentService
    {
        private readonly IMapper _mapper;
        private readonly INotificationService _notificationService;
        private readonly IImageStorageService _imageStorageService;

        public EquipmentService(
            IUnitOfWork unitOfWork,
            IMapper mapper,
            INotificationService notificationService,
            IImageStorageService imageStorageService)
            : base(unitOfWork, mapper)
        {
            _mapper = mapper;
            _notificationService = notificationService;
            _imageStorageService = imageStorageService;
        }

        protected override IEntityRepository<Equipment> GetRepository()
            => UnitOfWork.EquipmentRepository;

        public async Task<EquipmentBM> CreateAsync(
            EquipmentBM model,
            long userId,
            Stream? imgStream,
            string? imgFileName,
            string? imgContentType,
            long? imgContentLength,
            Stream? handoverMinuteStream,
            string? handoverMinuteFileName,
            string? handoverMinuteContentType,
            long? handoverMinuteContentLength)
        {
            // Validate Required + Trim 

            if (model.CategoryId <= 0)
                throw new ArgumentException("Mã danh mục là bắt buộc");

            if (string.IsNullOrWhiteSpace(model.EquipmentName))
                throw new ArgumentException("Tên thiết bị là bắt buộc");

            if (string.IsNullOrWhiteSpace(model.EquipmentCode))
                throw new ArgumentException("Mã thiết bị là bắt buộc");

            if (string.IsNullOrWhiteSpace(model.SponsoredBy))
                throw new ArgumentException("Người tài trợ là bắt buộc");

            if (handoverMinuteStream == null ||
                !handoverMinuteContentLength.HasValue ||
                handoverMinuteContentLength.Value <= 0)
            {
                throw new ArgumentException("Hình ảnh biên bản bàn giao thiết bị là bắt buộc");
            }

            model.EquipmentName = model.EquipmentName.Trim();
            model.EquipmentCode = model.EquipmentCode.Trim();
            model.SponsoredBy = model.SponsoredBy?.Trim();
            model.Description = model.Description?.Trim();

            // Validate Length ≤ 255

            if (model.EquipmentName.Length > 255)
                throw new ArgumentException("Tên thiết bị tối đa 255 ký tự");

            if (model.EquipmentCode.Length > 255)
                throw new ArgumentException("Mã thiết bị tối đa 255 ký tự");

            if (model.SponsoredBy.Length > 255)
                throw new ArgumentException("Người tài trợ tối đa 255 ký tự");

            if (!string.IsNullOrEmpty(model.Description) && model.Description.Length > 1000)
                throw new ArgumentException("Mô tả tối đa 1000 ký tự.");

            // Validate Duplicate EquipmentCode

            var codeExists = await UnitOfWork.EquipmentRepository.ExistsByCodeAsync(model.EquipmentCode);

            if (codeExists)
                throw new ArgumentException("Mã thiết bị đã tồn tại");

            // Validate FK Category tồn tại

            var categoryExists = await UnitOfWork.CategoryRepository.ExistsAsync(model.CategoryId);

            if (!categoryExists)
                throw new ArgumentException("Mã danh mục không tồn tại");

            // Default value

            model.CreatedAt = VietnamTimeHelper.Now();
            model.Status = EquipmentStatus.Available;

            // Transaction

            await using var transaction =
                await UnitOfWork.BeginTransactionAsync();

            try
            {
                // DB column handover_minute is NOT NULL, so upload and set URL before insert.
                model.HandoverMinute = await _imageStorageService.UploadEquipmentHandoverMinuteAsync(
                    0,
                    handoverMinuteStream,
                    handoverMinuteFileName ?? string.Empty,
                    handoverMinuteContentType ?? string.Empty,
                    handoverMinuteContentLength.Value);

                if (imgStream != null && imgContentLength.HasValue && imgContentLength.Value > 0)
                {
                    model.ImgLink = await _imageStorageService.UploadEquipmentImageAsync(
                        0,
                        imgStream,
                        imgFileName ?? string.Empty,
                        imgContentType ?? string.Empty,
                        imgContentLength.Value);
                }

                var created = await base.CreateAsync(model);

                if (created == null)
                    return null;

                // Actor
                var member = await UnitOfWork.MemberRepository.GetByUserIdAsync(userId);
                var actorName = member?.FullName ?? "Unknown";

                // Audit
                await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                    userId,
                    (short)AuditEntityType.Equipment,
                    "CREATE_EQUIPMENT",
                    $"{actorName} đã tạo thiết bị \"{created.EquipmentName}\" " +
                    $"(Code: {created.EquipmentCode}, ID: {created.EquipmentId}, " +
                    $"CategoryId: {created.CategoryId}).",
                    created.EquipmentId
                );

                await UnitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();

                return await GetByIdAsync(created.EquipmentId);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<EquipmentBM> UpdateAsync(
            long id,
            EquipmentBM model,
            long userId,
            Stream? imgStream,
            string? imgFileName,
            string? imgContentType,
            long? imgContentLength,
            Stream? handoverMinuteStream,
            string? handoverMinuteFileName,
            string? handoverMinuteContentType,
            long? handoverMinuteContentLength)
        {
            if (id < 0)
                throw new ArgumentException("Mã thiết bị không hợp lệ (phải >= 0).");

            // Lấy equipment hiện tại
            var existing = await UnitOfWork.EquipmentRepository.GetByIdAsync(id);

            if (existing == null)
                throw new ArgumentException("Thiết bị không tồn tại");

            // Validate Required + Trim 

            if (model.CategoryId <= 0)
                throw new ArgumentException("Mã danh mục là bắt buộc");

            if (string.IsNullOrWhiteSpace(model.EquipmentName))
                throw new ArgumentException("Tên thiết bị là bắt buộc");

            if (string.IsNullOrWhiteSpace(model.EquipmentCode))
                throw new ArgumentException("Mã thiết bị là bắt buộc");

            if (string.IsNullOrWhiteSpace(model.SponsoredBy))
                throw new ArgumentException("Người tài trợ là bắt buộc");

            model.EquipmentName = model.EquipmentName.Trim();
            model.EquipmentCode = model.EquipmentCode.Trim();
            model.SponsoredBy = model.SponsoredBy.Trim();
            model.Description = model.Description?.Trim();

            // Validate Length

            if (model.EquipmentName.Length > 255)
                throw new ArgumentException("Tên thiết bị tối đa 255 ký tự");

            if (model.EquipmentCode.Length > 255)
                throw new ArgumentException("Mã thiết bị tối đa 255 ký tự");

            if (model.SponsoredBy.Length > 255)
                throw new ArgumentException("Người tài trợ tối đa 255 ký tự");

            if (!string.IsNullOrEmpty(model.Description) && model.Description.Length > 1000)
                throw new ArgumentException("Mô tả tối đa 1000 ký tự.");

            // Validate Duplicate EquipmentCode (trừ chính nó)

            var duplicate = await UnitOfWork.EquipmentRepository.IsCodeDuplicateAsync(id, model.EquipmentCode);

            if (duplicate)
                throw new ArgumentException("Mã thiết bị đã tồn tại");

            // Validate FK Category tồn tại

            var categoryExists = await UnitOfWork.CategoryRepository.ExistsAsync(model.CategoryId);

            if (!categoryExists)
                throw new ArgumentException("Mã danh mục không tồn tại");

            var changes = new List<string>();

            if (existing.CategoryId != model.CategoryId)
                changes.Add($"Mã danh mục: {existing.CategoryId} thành {model.CategoryId}");

            if (existing.EquipmentName != model.EquipmentName)
                changes.Add($"Tên sản phẩm: \"{existing.EquipmentName}\" thành \"{model.EquipmentName}\"");

            if (existing.EquipmentCode != model.EquipmentCode)
                changes.Add($"Code: \"{existing.EquipmentCode}\" thành \"{model.EquipmentCode}\"");

            if (existing.SponsoredBy != model.SponsoredBy)
                changes.Add($"Người tài trợ: \"{existing.SponsoredBy}\" thành \"{model.SponsoredBy}\"");

            var uploadedHandoverMinuteUrl = existing.HandoverMinute;
            if (handoverMinuteStream != null &&
                handoverMinuteContentLength.HasValue &&
                handoverMinuteContentLength.Value > 0)
            {
                uploadedHandoverMinuteUrl = await _imageStorageService.UploadEquipmentHandoverMinuteAsync(
                    existing.EquipmentId,
                    handoverMinuteStream,
                    handoverMinuteFileName ?? string.Empty,
                    handoverMinuteContentType ?? string.Empty,
                    handoverMinuteContentLength.Value);
            }

            if (existing.HandoverMinute != uploadedHandoverMinuteUrl)
                changes.Add("Đã thay đổi hình ảnh biên bản bàn giao");

            if (existing.Description != model.Description)
                changes.Add($"Mô tả: \"{existing.Description}\" thành \"{model.Description}\"");

            var uploadedImgUrl = model.ImgLink;
            if (imgStream != null && imgContentLength.HasValue && imgContentLength.Value > 0)
            {
                uploadedImgUrl = await _imageStorageService.UploadEquipmentImageAsync(
                    existing.EquipmentId,
                    imgStream,
                    imgFileName ?? string.Empty,
                    imgContentType ?? string.Empty,
                    imgContentLength.Value);
            }

            if (existing.ImgLink != uploadedImgUrl)
                changes.Add("Đã thay đổi hình ảnh sản phẩm");

            var changeText = changes.Any()
                ? string.Join("; ", changes)
                : "Không có thay đổi";

            // Transaction
            await using var transaction =
                await UnitOfWork.BeginTransactionAsync();



            if (!changes.Any())
                return await GetByIdAsync(existing.EquipmentId);
            try
            {
                // Map dữ liệu update
                existing.CategoryId = model.CategoryId;
                existing.EquipmentName = model.EquipmentName;
                existing.EquipmentCode = model.EquipmentCode;
                existing.SponsoredBy = model.SponsoredBy;
                existing.HandoverMinute = uploadedHandoverMinuteUrl;
                existing.Description = model.Description;
                existing.ImgLink = uploadedImgUrl;

                UnitOfWork.EquipmentRepository.Update(existing);

                var member = await UnitOfWork.MemberRepository.GetByUserIdAsync(userId);
                var actorName = member?.FullName ?? "Unknown";

                await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                    userId,
                    (short)AuditEntityType.Equipment,
                    "UPDATE_EQUIPMENT",
                    $"{actorName} đã cập nhật thông tin thiết bị \"{existing.EquipmentName}\" " +
                    $"(ID: {existing.EquipmentId}). Thay đổi: {changeText}.",
                    existing.EquipmentId
                );

                await UnitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();

                return await GetByIdAsync(existing.EquipmentId);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<EquipmentBM> UpdateStatusAsync(long id, string status, long userId)
        {
            // Lấy equipment hiện tại
            var existing = await UnitOfWork.EquipmentRepository.GetByIdAsync(id);

            if (existing == null)
                throw new ArgumentException("Thiết bị không tồn tại");

            // ===== KHÔNG cho update nếu đang BORROWED =====
            if (existing.Status == (short)EquipmentStatus.Borrowed)
                throw new ArgumentException(
                    "Thiết bị đang được mượn. Vui lòng cập nhật thông qua phiếu mượn.");

            var member = await UnitOfWork.MemberRepository.GetByUserIdAsync(userId);
            if (member == null)
                throw new ArgumentException("Người cập nhật thiết bị không tồn tại.");
            var actorName = member?.FullName ?? "Unknown";

            // Validate Required + Trim

            if (string.IsNullOrWhiteSpace(status))
                throw new ArgumentException("Trạng thái là bắt buộc");

            status = status.Trim();

            // Cho phép FE gửi số hoặc tên enum (Available, Damaged, Lost, Unavailable)
            EquipmentStatus newStatus;
            if (short.TryParse(status, out var code))
            {
                if (!Enum.IsDefined(typeof(EquipmentStatus), (short)code))
                    throw new ArgumentException("Trạng thái không hợp lệ");
                newStatus = (EquipmentStatus)code;
            }
            else if (!Enum.TryParse<EquipmentStatus>(status, true, out newStatus))
            {
                throw new ArgumentException("Trạng thái không hợp lệ");
            }
            // chỉ cho phép 1,3,4,5
            var allowedStatuses = new[]
            {
                EquipmentStatus.Available,
                EquipmentStatus.Damaged,
                EquipmentStatus.Lost,
                EquipmentStatus.Unavailable
            };

            if (!allowedStatuses.Contains(newStatus))
            {
                throw new ArgumentException("Không được phép chuyển sang trạng thái này");
            }
            var oldStatus = (EquipmentStatus)existing.Status;

            if (oldStatus == newStatus)
                return await GetByIdAsync(existing.EquipmentId);
            var now = VietnamTimeHelper.Now();
            var cancelledCount = 0;

            // Transaction  

            await using var transaction =
                await UnitOfWork.BeginTransactionAsync();


            try
            {
                var futureReservations = await UnitOfWork.EquipmentReservationRepository.GetFutureReservationsAsync(id, now);
                // Lấy Equipment Supervisor 1 lần cho thiết bị này
                var equipmentSupervisors = await UnitOfWork.MemberRepository
                    .GetMembersByRoleAsync((short)StaffRole.EquipmentSupervisor);
                var equipmentSupervisorIds = equipmentSupervisors
                    .Select(m => m.MemberId)
                    .Distinct()
                    .ToList();
                if (newStatus is EquipmentStatus.Damaged or EquipmentStatus.Lost or EquipmentStatus.Unavailable)
                {
                    var reasonText = newStatus switch
                    {
                        EquipmentStatus.Damaged => "thiết bị bị hư hỏng",
                        EquipmentStatus.Lost => "thiết bị bị mất",
                        EquipmentStatus.Unavailable => "thiết bị tạm thời không khả dụng",
                        _ => "không xác định"
                    };

                    foreach (var er in futureReservations)
                    {
                        if (er.IsTemporarilyCancelled != false)
                            continue;

                        er.IsTemporarilyCancelled = null;
                        cancelledCount++;
    
                        // ===== AUDIT LOG =====
                        await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                            userId,
                            (short)AuditEntityType.Reservation,
                            "CANCEL_RESERVATION",
                            $"{actorName} đã chuyển sang trạng thái chờ xác nhận tự động đơn yêu cầu thiết bị (Equipment Code: {existing.EquipmentCode}) do {reasonText}",
                            er.ReservationId
                        );

                       

                        // ===== NOTIFICATION =====
                        try
                        {
                            //var managerId = er.Reservation?.CreatedByMemberId;

                            var sessions = er.Reservation?.Sessions?.ToList() ?? new List<Session>();

                            var sessionInfo = sessions.Any()
                                ? string.Join("; ",
                                    sessions.Select(s =>
                                        $"Buổi {s.SessionNo} ({s.Request?.RequestCode ?? "N/A"})"))
                                : "không có buổi cụ thể";

                            //if (managerId.HasValue)
                            //{
                            //    await _notificationService.SendPushToMembersAsync(
                            //        memberIds: new List<long> { managerId.Value },
                            //        type: "RESERVATION",
                            //        title: "Đơn yêu cầu thiết bị đã bị huỷ",
                            //        message:
                            //            $"Đơn yêu cầu thiết bị ({sessionInfo}) đã bị huỷ do {reasonText}. " +
                            //            $"Thiết bị: {existing.EquipmentCode}. Vui lòng kiểm tra và yêu cầu lại nếu cần."
                            //    );
                            //}

                            // Notify Equipment Supervisor để xác nhận lại
                            if (equipmentSupervisorIds.Any())
                            {
                                await _notificationService.SendPushToMembersAsync(
                                    memberIds: equipmentSupervisorIds,
                                    type: "RESERVATION",
                                    title: "Đơn yêu cầu thiết bị cần xác nhận lại",
                                    message: $"Đơn yêu cầu thiết bị ({sessionInfo}) đang chờ xác nhận lại do {reasonText}. " +
                                             $"Thiết bị: {existing.EquipmentCode}. " +
                                             $"Vui lòng kiểm tra và xác nhận lại tình trạng đơn."
                                );
                            }
                        }
                        catch (Exception ex)
                        {
                            // nên log nếu có logger
                        }
                    }
                }



                existing.Status = (short)newStatus;

                UnitOfWork.EquipmentRepository.Update(existing);


                var description =
                $"{actorName} đã cập nhật trạng thái thiết bị \"{existing.EquipmentName}\" " +
                $"(ID: {existing.EquipmentId}) từ \"{oldStatus}\" thành \"{newStatus}\".";

                // Nếu có auto cancel reservation thì log thêm
                if (newStatus is EquipmentStatus.Damaged or EquipmentStatus.Lost or EquipmentStatus.Unavailable)
                {
                    if (cancelledCount > 0)
                    {
                        description += $" Hệ thống đã tạm huỷ {cancelledCount} đơn yêu cầu thiết bị trong tương lai.";
                    }
                }
                await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                    userId,
                    (short)AuditEntityType.Equipment,
                    "UPDATE_EQUIPMENT_STATUS",
                    description,
                    existing.EquipmentId
                );

                await UnitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();

                return await GetByIdAsync(existing.EquipmentId);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }
    }
}
