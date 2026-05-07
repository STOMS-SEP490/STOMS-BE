using AutoMapper;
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
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Implementations
{
    public class BorrowingService : CrudService<Borrowing, BorrowingBM>, IBorrowingService
    {
        private readonly IMapper _mapper;
        private readonly INotificationService _notificationService;


        public BorrowingService(IUnitOfWork unitOfWork, IMapper mapper, INotificationService notificationService)
            : base(unitOfWork, mapper)
        {
            _mapper = mapper;
            _notificationService = notificationService;
        }

        protected override IEntityRepository<Borrowing> GetRepository()
            => UnitOfWork.BorrowingRepository;

        public override async Task<PagedResult<BorrowingBM>> GetPagedFilteredAsync(BorrowingBM filter, int pageNumber, int pageSize)
        {
            // ===== Parse filter inputs (string -> typed) =====
            if (filter != null)
            {
                // Status
                if (!string.IsNullOrWhiteSpace(filter.StatusFilter))
                {
                    var raw = filter.StatusFilter.Trim();

                    if (!string.Equals(raw, "all", StringComparison.OrdinalIgnoreCase) && raw != "0")
                    {
                        if (short.TryParse(raw, out var code))
                        {
                            if (!Enum.IsDefined(typeof(BorrowingStatus), (BorrowingStatus)code))
                                throw new ArgumentException("Trạng thái không hợp lệ.");

                            filter.Status = (BorrowingStatus)code;
                        }
                        else if (Enum.TryParse<BorrowingStatus>(raw, true, out var parsed))
                        {
                            filter.Status = parsed;
                        }
                        else
                        {
                            throw new ArgumentException("Trạng thái không hợp lệ.");
                        }
                    }
                    else
                    {
                        // All statuses => no filter
                        filter.Status = default;
                    }
                }
                else
                {
                    filter.Status = default;
                }

                // ReturnedDueDate
                if (!string.IsNullOrWhiteSpace(filter.ReturnedDueDateFilter))
                {
                    var raw = filter.ReturnedDueDateFilter.Trim();
                    if (!DateTime.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt) &&
                        !DateTime.TryParse(raw, out dt))
                    {
                        throw new ArgumentException("Ngày trả không hợp lệ.");
                    }

                    filter.ReturnedDueDate = dt;
                }

                // CreatedAt
                if (!string.IsNullOrWhiteSpace(filter.CreatedAtFilter))
                {
                    var raw = filter.CreatedAtFilter.Trim();
                    if (!DateTime.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt) &&
                        !DateTime.TryParse(raw, out dt))
                    {
                        throw new ArgumentException("Ngày tạo không hợp lệ.");
                    }

                    filter.CreatedAt = dt;
                }
            }

            var repoFilter = _mapper.Map<Borrowing>(filter);
            var (entities, total) = await UnitOfWork.BorrowingRepository.GetPagedWithDetailsAsync(
                repoFilter,
                filter?.EquipmentIdFilter,
                pageNumber,
                pageSize);

            var items = _mapper.Map<IReadOnlyList<BorrowingBM>>(entities);
            return new PagedResult<BorrowingBM>
            {
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalItems = total,
                TotalPages = (int)Math.Ceiling((double)total / pageSize),
                Items = items
            };
        }

        public async Task<BorrowingBM> CreateAsync(BorrowingBM model, long userId)
        {
            var now = VietnamTimeHelper.Now();
            // 1. Validate Required + Trim

            if (model.BorrowedByMemberId <= 0)
                throw new ArgumentException("Người mượn là bắt buộc");

            //if (model.LentByMemberId <= 0)
            //    throw new ArgumentException("LentByMemberId là bắt buộc");

            if (model.ReturnedDueDate == null)
                throw new ArgumentException("Ngày trả là bắt buộc");

            if (model.EquipmentBorrowings == null || !model.EquipmentBorrowings.Any())
                throw new ArgumentException("Phải có ít nhất 1 thiết bị mượn");

            model.Description = model.Description?.Trim();
            model.Note = model.Note?.Trim();

            if (!string.IsNullOrEmpty(model.Description) && model.Description.Length > 1000)
                throw new ArgumentException("Mô tả tối đa 1000 ký tự.");

            if (!string.IsNullOrEmpty(model.Note) && model.Note.Length > 255)
                throw new ArgumentException("Ghi chú tối đa 255 ký tự.");

            if (model.ReturnedDueDate.Value <= now)
                throw new ArgumentException("Ngày trả không hợp lệ");

            var equipmentIds = model.EquipmentBorrowings
                .Select(x => x.EquipmentId)
                .ToList();

            // Không được trùng thiết bị
            if (equipmentIds.Count != equipmentIds.Distinct().Count())
                throw new ArgumentException("Danh sách thiết bị bị trùng");

            // Check người mượn có tồn tại không 
            var borrowedMemberExists = await UnitOfWork.MemberRepository.ExistsByIdAsync(model.BorrowedByMemberId);

            if (!borrowedMemberExists)
                throw new ArgumentException("Người mượn không tồn tại");

            // Check người cho mượn có tồn tại không 
            var lentMemberExists = await UnitOfWork.MemberRepository.GetByUserIdAsync(userId);

            if (lentMemberExists == null)
                throw new ArgumentException("Người cho mượn không tồn tại");

            // Check thiết bị đó có tồn tại không?
            var existingEquipmentIds = await UnitOfWork.EquipmentRepository.GetExistingEquipmentIdsAsync(equipmentIds);

            var notFoundIds = equipmentIds.Except(existingEquipmentIds).ToList();

            if (notFoundIds.Any())
            {
                throw new ArgumentException(
                    $"Có thiết bị không tồn tại trong đơn mượn ");
            }

            // Check session nếu có truyền SessionId
            List<Session> sessions = new();

            if (model.SessionIds != null && model.SessionIds.Any())
            {
                sessions = await UnitOfWork.SessionRepository.GetByIdsAsync(model.SessionIds);

                if (sessions.Count != model.SessionIds.Count)
                    throw new ArgumentException("Có buổi không tồn tại");

                // Chỉ cho phép session ở trạng thái Assigned
                var invalidSessions = sessions
                    .Where(s => s.Status != (short)SessionStatus.Assigned)
                    .ToList();

                if (invalidSessions.Any())
                    throw new ArgumentException("Chỉ được thao tác với buổi đang ở trạng thái Duyệt phân công");

            }

            // 2. Check đang được mượn

            var borrowedEquipments = await UnitOfWork.EquipmentRepository.GetBorrowedEquipmentsAsync(equipmentIds);

            if (borrowedEquipments.Any())
            {
                var message = string.Join(", ",
                    borrowedEquipments.Select(x => $"{x.EquipmentCode}"));

                throw new ArgumentException($"Thiết bị có mã {message} đang được mượn");
            }

            // 3. Check tình trạng thiết bị

            var invalidEquipments = await UnitOfWork.EquipmentRepository.GetInvalidEquipmentAsync(equipmentIds);

            if (invalidEquipments.Any())
            {
                var message = string.Join(", ",
                    invalidEquipments.Select(x =>
                        $"{x.EquipmentCode}"));

                throw new ArgumentException($"Thiết bị có mã {message} không khả dụng ");
            }



            // 4. Check Reservation - Hybrid Smart Logic

            var borrowStart = now;
            var borrowEnd = model.ReturnedDueDate.Value;

            // Lấy tất cả reservation overlap trước
            var overlappingReservations =
                await UnitOfWork.EquipmentReservationRepository
                .GetOverlappingReservationsAsync(equipmentIds, borrowStart, borrowEnd);

            var sessionIds = sessions.Select(x => x.SessionId).ToList();


                
            // CASE 1: Borrow có Session
            if (sessions.Any())
            {
                // Rule: reservation có session → chỉ session đó được borrow
                var wrongSessionReservations = overlappingReservations
                    .Where(r =>
                        r.Reservation.Sessions.Any() && // Reservation có session
                        !r.Reservation.Sessions.Any(s => sessionIds.Contains(s.SessionId))) // Không phải session của mình
                    .ToList();

                if (wrongSessionReservations.Any())
                {
                    var message = string.Join("\n",
                        wrongSessionReservations.Select(x =>
                            $"Thiết bị: {x.Equipment.EquipmentCode} | " +
                            $"Mã yêu cầu thiết bị : {x.ReservationId} | " +
                            $"Cho các buổi: {string.Join(",", x.Reservation.Sessions.Select(s => s.SessionId))} | " +
                            $"Khoảng thời gian: {x.Reservation.StartAt:yyyy-MM-dd HH:mm} - {x.Reservation.EndAt:yyyy-MM-dd HH:mm}"
                        ));

                    throw new ArgumentException(
                        $"Thiết bị đã được đặt cho buổi khác:\n{message}");
                }

                foreach (var session in sessions)
                {
                    // SESSION CÓ RESERVATION
                    if (session.ReservationId != null)
                    {
                        var reservation =
                            await UnitOfWork.ReservationRepository
                            .GetReservationWithEquipmentsAsync(session.ReservationId.Value);

                        // ===== CHECK BORROW TIME PHẢI NẰM TRONG RESERVATION TIME =====
                        if (borrowStart < reservation.StartAt || borrowEnd > reservation.EndAt)
                        {
                            throw new ArgumentException(
                                $"Thời gian mượn " +
                                $"phải nằm trong thời gian ({reservation.StartAt:dd/MM/yyyy HH:mm} - {reservation.EndAt:dd/MM/yyyy HH:mm}) " +
                                $"của đơn yêu cầu thiết bị có mã {reservation.ReservationId}.");
                        }

                        var reservedEquipmentIds = reservation.EquipmentReservations
                            .Where(x => x.IsTemporarilyCancelled != true)
                            .Select(x => x.EquipmentId)
                            .ToList();

                        foreach (var equipmentId in equipmentIds)
                        {
                            // equipment ∈ reservation
                            if (reservedEquipmentIds.Contains(equipmentId))
                                continue;

                            // equipment ∉ reservation → check overlap
                            var conflict = overlappingReservations
                                .FirstOrDefault(x =>
                                    x.EquipmentId == equipmentId &&
                                    x.ReservationId != reservation.ReservationId);

                            if (conflict != null)
                            {
                                throw new ArgumentException(
                                    $"Thiết bị {conflict.Equipment.EquipmentCode} đã được yêu cầu thiết bị ở đơn đặt có mã {conflict.ReservationId} " +
                                    $"từ {conflict.Reservation.StartAt:yyyy-MM-dd HH:mm} " +
                                    $"đến {conflict.Reservation.EndAt:yyyy-MM-dd HH:mm}");
                            }
                        }
                    }

                    // SESSION KHÔNG RESERVATION
                    else
                    {
                        foreach (var equipmentId in equipmentIds)
                        {
                            var conflict = overlappingReservations
                                .FirstOrDefault(x => x.EquipmentId == equipmentId);

                            if (conflict != null)
                                throw new ArgumentException(
                                            $"Thiết bị {conflict.Equipment.EquipmentCode} đã có đơn yêu cầu thiết bị {conflict.ReservationId} " +
                                            $"từ {conflict.Reservation.StartAt:yyyy-MM-dd HH:mm} " +
                                            $"đến {conflict.Reservation.EndAt:yyyy-MM-dd HH:mm}");
                        }
                    }
                }

               
            }


            // CASE 2: Borrow KHÔNG session
            else
            {
                foreach (var equipmentId in equipmentIds)
                {
                    // CHỈ LẤY equipment CHƯA BỊ CANCEL
                    var conflicts = overlappingReservations
                        .Where(x =>
                            x.EquipmentId == equipmentId &&
                            x.IsTemporarilyCancelled != true)  
                        .ToList();

                    // NẾU CÓ BẤT KỲ CONFLICT NÀO → REJECT
                    if (conflicts.Any())
                    {
                        var conflict = conflicts.First();

                        var sessionInfo = conflict.Reservation.Sessions.Any()
                            ? $"cho các buổi có mã: {string.Join(", ", conflict.Reservation.Sessions.Select(s => s.SessionId))}"
                            : "không có buổi";

                        throw new ArgumentException(
                            $"Thiết bị {conflict.Equipment.EquipmentCode} đã được đặt trong đơn yêu cầu thiết bị có mã {conflict.ReservationId} " +
                            $"({sessionInfo}) " +
                            $"từ {conflict.Reservation.StartAt:dd/MM/yyyy HH:mm} " +
                            $"đến {conflict.Reservation.EndAt:dd/MM/yyyy HH:mm}");
                    }
                }
            }

            // 5. Transaction

            await using var transaction = await UnitOfWork.BeginTransactionAsync();

            try
            {
                var entity = new Borrowing
                {
                    Status = (short)BorrowingStatus.Borrowed,
                    Description = model.Description,
                    Note = model.Note,
                    BorrowedByMemberId = model.BorrowedByMemberId,
                    LentByMemberId = lentMemberExists.MemberId,
                    ReturnedDueDate = model.ReturnedDueDate,
                    CreatedAt = now
                };

                foreach (var item in model.EquipmentBorrowings)
                {
                    entity.EquipmentBorrowings.Add(new EquipmentBorrowing
                    {
                        EquipmentId = item.EquipmentId,
                        Status = (short)EquipmentBorrowingStatus.Borrowed,
                        CheckinAt = null,
                        CheckoutAt = now
                    });
                }
                await UnitOfWork.BorrowingRepository.AddAsync(entity);
                await UnitOfWork.SaveChangesAsync();

                // Update Equipment.Status = BORROWED
                var equipmentsToUpdate = await UnitOfWork.EquipmentRepository.GetByIdsAsync(equipmentIds);

                foreach (var equipment in equipmentsToUpdate)
                {
                    equipment.Status = (short)EquipmentStatus.Borrowed;
                }

                // GÁN SESSION → BORROWING
                foreach (var session in sessions)
                {
                    session.BorrowingId = entity.BorrowingId;
                    session.UpdatedAt = now;
                }

                await UnitOfWork.SaveChangesAsync();


                // ===== AUDIT LOG =====
                var borrowedMember = await UnitOfWork.MemberRepository.GetByIdAsync(model.BorrowedByMemberId);

                var equipmentCodes = string.Join(", ",
                    equipmentsToUpdate.Select(x => x.EquipmentCode));

                var sessionInfo = sessions.Any()
                    ? string.Join(", ",
                        sessions.Select(s =>
                        {
                            string requestCode = s.Request?.RequestCode ?? "N/A";

                            string sessionType = s.SubjectSessionId.HasValue
                                ? "buổi học"
                                : s.EventSessionId.HasValue
                                    ? "buổi sự kiện"
                                    : "buổi";

                            return $"{sessionType} thứ {s.SessionNo} (yêu cầu {requestCode})";
                        }))
                    : "không có buổi";

                await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                    lentMemberExists.UserId ?? throw new NotFoundException("UserId không tồn tại."),
                    (short)AuditEntityType.Borrowing,
                    "CREATE_BORROWING",
                    $"{lentMemberExists.FullName} đã tạo đơn mượn cho {borrowedMember.FullName}" +
                    $"(MemberId: {model.BorrowedByMemberId}) với {equipmentIds.Count} thiết bị. " +
                    $"Thiết bị: {equipmentCodes}. Session: {sessionInfo}.",
                    entity.BorrowingId
                );

                await UnitOfWork.SaveChangesAsync(); // nhớ save log

                await transaction.CommitAsync();

                // ===== NOTIFICATION (GỬI SAU KHI COMMIT) =====
                try
                {
                    await _notificationService.SendPushToMembersAsync(
                        memberIds: new List<long> { model.BorrowedByMemberId },
                        type: "BORROWING",
                        title: "Có đơn mượn thiết bị",
                        message: $"Bạn được phân mượn {equipmentIds.Count} thiết bị ({sessionInfo}). Vui lòng kiểm tra và trả trước: {model.ReturnedDueDate:dd/MM/yyyy HH:mm}."
                    );
                }
                catch (Exception)
                {
                    // Log lỗi nhưng không throw để không ảnh hưởng việc tạo borrowing
                    // Borrowing đã được tạo thành công
                }

                return await GetByIdAsync(entity.BorrowingId);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }


        public async Task<BorrowingBM> UpdateStatusAsync(long id, string status)
        {
            // Lấy borrowing hiện tại
            var existing = await UnitOfWork.BorrowingRepository.GetByIdAsync(id);

            if (existing == null)
                throw new ArgumentException("Borrowing không tồn tại");

            // Validate Required + Trim

            if (string.IsNullOrWhiteSpace(status))
                throw new ArgumentException("Status là bắt buộc");

            status = status.Trim();

            // Cho phép gửi mã số (\"1\", \"2\", ...) hoặc tên enum (\"Borrowed\", \"Returned\", ...)
            short statusCode;
            if (short.TryParse(status, out var parsedCode))
            {
                statusCode = parsedCode;
            }
            else if (Enum.TryParse<BorrowingStatus>(status, true, out var statusEnum))
            {
                statusCode = (short)statusEnum;
            }
            else
            {
                throw new ArgumentException("Status không hợp lệ");
            }

            if (!Enum.IsDefined(typeof(BorrowingStatus), (BorrowingStatus)statusCode))
                throw new ArgumentException("Status không hợp lệ");

            // Transaction

            await using var transaction = await UnitOfWork.BeginTransactionAsync();

            try
            {
                existing.Status = statusCode;

                UnitOfWork.BorrowingRepository.Update(existing);

                await UnitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();

                return await GetByIdAsync(existing.BorrowingId);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public override async Task<BorrowingBM> UpdateAsync(long id, BorrowingBM model)
        {
            // 1. Lấy Borrowing hiện tại
            var existing = await UnitOfWork.BorrowingRepository.GetByIdAsync(id);

            if (existing == null)
                throw new ArgumentException("Borrowing không tồn tại");

            // 2. Không cho chỉnh sửa nếu đã trả hết
            if (existing.Status == (short)BorrowingStatus.Returned)
                throw new ArgumentException("Phiếu mượn đã hoàn tất trả hết, không được chỉnh sửa");

            // 3. Trim dữ liệu
            model.Description = model.Description?.Trim();
            model.Note = model.Note?.Trim();

            // (Optional) Validate length nếu cần
            if (model.Description != null && model.Description.Length > 1000)
                throw new ArgumentException("Description tối đa 1000 ký tự");

            if (model.Note != null && model.Note.Length > 255)
                throw new ArgumentException("Note tối đa 255 ký tự");

            // 4. Transaction
            await using var transaction = await UnitOfWork.BeginTransactionAsync();

            try
            {
                existing.Description = model.Description;
                existing.Note = model.Note;

                UnitOfWork.BorrowingRepository.Update(existing);

                await UnitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();

                return await GetByIdAsync(existing.BorrowingId);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }
    }
}
