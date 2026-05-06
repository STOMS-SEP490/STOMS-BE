using AutoMapper;
using Microsoft.EntityFrameworkCore;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;
using STOMS.Repository.UnitOfWork;
using STOMS.Service.BussinessModel;
using STOMS.Service.Common;
using STOMS.Service.Services.Helpers;
using STOMS.Service.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Implementations
{
    public class EquipmentBorrowingService : CrudService<EquipmentBorrowing, EquipmentBorrowingBM>, IEquipmentBorrowingService
    {
        private readonly IMapper _mapper;
        private readonly INotificationService _notificationService;

        public EquipmentBorrowingService(IUnitOfWork unitOfWork, IMapper mapper, INotificationService notificationService)
            : base(unitOfWork, mapper)
        {
            _mapper = mapper;
            _notificationService = notificationService;
        }

        protected override IEntityRepository<EquipmentBorrowing> GetRepository()
            => UnitOfWork.EquipmentBorrowingRepository;


        public async Task<IReadOnlyList<EquipmentBorrowingBM>> CreateAsync(
            long borrowingId,
            IReadOnlyList<long> equipmentIds,
            long userId)
        {
            var now = VietnamTimeHelper.Now();
            if (borrowingId <= 0)
                throw new ArgumentException("Mã phiếu mượn không hợp lệ");
            if (equipmentIds == null || equipmentIds.Count == 0)
                throw new ArgumentException("Danh sách thiết bị không được rỗng");

            var duplicateEquipIds = equipmentIds
                .GroupBy(x => x)
                .Where(g => g.Count() > 1)
                .Select(g => g.Key)
                .ToList();
            if (duplicateEquipIds.Any())
                throw new ArgumentException($"Danh sách thiết bị bị trùng: {string.Join(", ", duplicateEquipIds)}");

            // 1. Kiểm tra Borrowing tồn tại
            var borrowing = await UnitOfWork.BorrowingRepository
                .GetBorrowingWithEquipmentsAsync(borrowingId);

            if (borrowing == null)
                throw new ArgumentException("Phiếu mượn không tồn tại");

            if (borrowing.Status != (short)BorrowingStatus.Borrowed)
                throw new ArgumentException("Phiếu mượn không còn hiệu lực");

            if (borrowing.ReturnedDueDate <= now)
                throw new ArgumentException("Phiếu mượn đã hết hạn");

            // Check đúng owner mới được thêm thiết bị vào phiếu mượn 
            var member = await UnitOfWork.MemberRepository.GetByUserIdAsync(userId);

            if (member == null)
                throw new ArgumentException("Không xác định được người dùng");

            if (borrowing.LentByMemberId != member.MemberId)
            {
                throw new ArgumentException("Bạn không phải người cho mượn của phiếu mượn này");
            }

            // 2. Không được thêm trùng thiết bị
            var existingEquipmentIdsInBorrowing = borrowing.EquipmentBorrowings
                .Select(x => x.EquipmentId)
                .ToHashSet();
            var alreadyInBorrowing = equipmentIds.Where(id => existingEquipmentIdsInBorrowing.Contains(id)).ToList();
            if (alreadyInBorrowing.Any())
                throw new ArgumentException($"Thiết bị đã tồn tại trong phiếu mượn: {string.Join(", ", alreadyInBorrowing)}");

            // 6. Check Reservation - giống CreateBorrowing

            var borrowStart = now;
            var borrowEnd = borrowing.ReturnedDueDate.Value;

            var sessions = borrowing.Sessions.ToList();

            // Lấy overlapping reservations
            var overlappingReservations =
                await UnitOfWork.EquipmentReservationRepository
                    .GetOverlappingReservationsAsync(equipmentIds.ToList(), borrowStart, borrowEnd);

            var sessionIds = sessions.Select(x => x.SessionId).ToList();


            // CASE 1: Borrow có Session
            if (sessions.Any())
            {
                // Rule: reservation có session → chỉ session đó được borrow
                var wrongSessionReservations = overlappingReservations
                    .Where(r =>
                        r.Reservation.Sessions.Any() &&
                        !r.Reservation.Sessions.Any(s => sessionIds.Contains(s.SessionId)))
                    .ToList();

                if (wrongSessionReservations.Any())
                {
                    var message = string.Join("\n",
                        wrongSessionReservations.Select(x =>
                            $"Thiết bị: {x.Equipment.EquipmentCode} | " +
                            $"Mã yêu cầu thiết bị: {x.ReservationId} | " +
                            $"Cho các phiên: {string.Join(",", x.Reservation.Sessions.Select(s => s.SessionId))} | " +
                            $"Khoảng thời gian: {x.Reservation.StartAt:yyyy-MM-dd HH:mm} - {x.Reservation.EndAt:yyyy-MM-dd HH:mm}"
                        ));

                    throw new ArgumentException(
                        $"Thiết bị đã được đặt cho phiên khác:\n{message}");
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
                                $"Thời gian mượn ({borrowStart:dd/MM/yyyy HH:mm} - {borrowEnd:dd/MM/yyyy HH:mm}) " +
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
                            {
                                throw new ArgumentException(
                                    $"Thiết bị {conflict.Equipment.EquipmentCode} đã có đơn yêu cầu thiết bị {conflict.ReservationId} " +
                                    $"từ {conflict.Reservation.StartAt:yyyy-MM-dd HH:mm} " +
                                    $"đến {conflict.Reservation.EndAt:yyyy-MM-dd HH:mm}");
                            }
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
                            ? $"cho các phiên có mã: {string.Join(", ", conflict.Reservation.Sessions.Select(s => s.SessionId))}"
                            : "không có phiên";

                        throw new ArgumentException(
                            $"Thiết bị {conflict.Equipment.EquipmentCode} đã được đặt trong đơn yêu cầu thiết bị có mã {conflict.ReservationId} " +
                            $"({sessionInfo}) " +
                            $"từ {conflict.Reservation.StartAt:dd/MM/yyyy HH:mm} " +
                            $"đến {conflict.Reservation.EndAt:dd/MM/yyyy HH:mm}");
                    }
                }
            }

            // 7. Transaction thêm thiết bị

            await using var transaction =
                    await UnitOfWork.BeginTransactionAsync();

            try
            {
                var createdEntities = new List<EquipmentBorrowing>();
                var createdEquipmentCodes = new List<string>();

                foreach (var equipmentId in equipmentIds)
                {
                    // 3. Check thiết bị tồn tại (TRACKING để update status)
                    var equipment = await UnitOfWork.EquipmentRepository
                        .GetByIdAsync(equipmentId, trackChanges: true);

                    if (equipment == null)
                        throw new ArgumentException($"Thiết bị không tồn tại: {equipmentId}");

                    // 4. Check đang được mượn
                    var isBorrowed = await UnitOfWork.EquipmentBorrowingRepository
                        .IsEquipmentBorrowedAsync(equipmentId);

                    if (isBorrowed)
                        throw new ArgumentException($"Thiết bị đang được mượn: {equipment.EquipmentCode}");

                    // 5. Check trạng thái thiết bị
                    if (equipment.Status != (short)EquipmentStatus.Available)
                        throw new ArgumentException($"Thiết bị không khả dụng: {equipment.EquipmentCode}");

                    var newEquipmentBorrowing = new EquipmentBorrowing
                    {
                        BorrowingId = borrowing.BorrowingId,
                        EquipmentId = equipmentId,
                        Status = (short)EquipmentBorrowingStatus.Borrowed,
                        CheckinAt = null,
                        CheckoutAt = now
                    };

                    await UnitOfWork.EquipmentBorrowingRepository.AddAsync(newEquipmentBorrowing);
                    createdEntities.Add(newEquipmentBorrowing);
                    if (!string.IsNullOrWhiteSpace(equipment.EquipmentCode))
                        createdEquipmentCodes.Add(equipment.EquipmentCode);

                    // IMPORTANT: equipment phải được tracked hoặc gọi Update, nếu không status sẽ không persist
                    equipment.Status = (short)EquipmentStatus.Borrowed;
                    UnitOfWork.EquipmentRepository.Update(equipment);
                }


                //  Audit log
                var actorName = member?.FullName ?? "Unknown";

                var description =
                    $"{actorName} đã thêm {createdEntities.Count} thiết bị vào phiếu mượn (BorrowingId: {borrowing.BorrowingId}). " +
                    $"Thiết bị: {string.Join(", ", createdEquipmentCodes.Distinct())}.";

                await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                    userId,
                    (short)AuditEntityType.Borrowing,
                    "ADD_EQUIPMENT_TO_BORROWING",
                    description,
                    borrowing.BorrowingId
                );
                await UnitOfWork.SaveChangesAsync();



                // ===== NOTIFICATION =====
                try
                {

                    var sessionInfo = sessions.Any()
                         ? string.Join("; ",
                             sessions
                                 .GroupBy(s => s.Request?.RequestCode ?? "N/A")
                                 .Select(g =>
                                 {
                                     var sessionNos = g.Select(s => s.SessionNo).ToList();
                                     var preview = sessionNos.Take(2);

                                     var sessionText = string.Join(", ", preview)
                                         + (sessionNos.Count > 2 ? ", ..." : "");

                                     // Lấy type dựa trên phần tử đầu tiên trong group
                                     var first = g.First();

                                     string sessionType = first.SubjectSessionId.HasValue
                                         ? "buổi học"
                                         : first.EventSessionId.HasValue
                                             ? "buổi sự kiện"
                                             : "buổi";

                                     return $"{sessionType} {sessionText} của yêu cầu {g.Key}";
                                 })
                         )
                         : "không có buổi cụ thể";

                    await _notificationService.SendPushToMembersAsync(
                        memberIds: new List<long> { borrowing.BorrowedByMemberId },
                        type: "BORROWING",
                        title: "Thêm thiết bị vào đơn mượn",
                        message: $"Đơn mượn đã được thêm thiết bị {string.Join(", ", createdEquipmentCodes.Distinct())} ({sessionInfo}). Vui lòng kiểm tra và trả trước: {borrowing.ReturnedDueDate:dd/MM/yyyy HH:mm}."
                    );
                }
                catch
                {
                    // Không ảnh hưởng flow chính
                }

                await transaction.CommitAsync();

                var createdBms = new List<EquipmentBorrowingBM>();
                foreach (var eb in createdEntities)
                {
                    createdBms.Add(await GetByIdAsync(eb.EquipmentBorrowingId));
                }
                return createdBms;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<BorrowingBM>  UpdateEquipmentBorrowingsAsync(long borrowingId, EquipmentBorrowingUpdateBM request, long userId)
        {
            var now = VietnamTimeHelper.Now();

            await using var transaction =
                await UnitOfWork.BeginTransactionAsync();

            try
            {
                if (request?.Items == null || !request.Items.Any())
                    throw new ArgumentException("Danh sách cập nhật không hợp lệ");
                // Actor
                var member = await UnitOfWork.MemberRepository.GetByUserIdAsync(userId);

                if (member == null)
                    throw new ArgumentException("Không xác định được người thực hiện");
                var actorName = member?.FullName ?? "Unknown";

                // Load Borrowing + EquipmentBorrowings
                var borrowing = await UnitOfWork.BorrowingRepository.GetDetailAsync(borrowingId);

                if (borrowing == null)
                    throw new ArgumentException("Phiếu mượn không tồn tại");

                // Không cho update nếu đã hoàn tất (PartialReturned, Returned)
                var isCompletedStatuses = new List<short>
                {
                    (short)BorrowingStatus.PartialReturned,
                    (short)BorrowingStatus.Returned,
                };

                if (isCompletedStatuses.Contains(borrowing.Status))
                    throw new ArgumentException("Phiếu mượn đã hoàn tất, không thể cập nhật");

                if (!borrowing.EquipmentBorrowings.Any())
                    throw new ArgumentException("Phiếu mượn không có thiết bị nào");
                var oldStatus = borrowing.Status;
                //  Check duplicate
                var duplicateIds = request.Items
                    .GroupBy(x => x.EquipmentBorrowingId)
                    .Where(g => g.Count() > 1)
                    .Select(g => g.Key)
                    .ToList();

                if (duplicateIds.Any())
                    throw new ArgumentException(
                        $"Danh sách bị trùng mã mượn thiết bị : {string.Join(", ", duplicateIds)}");

                // Validate EquipmentBorrowings thuộc Borrowing
                var requestIds = request.Items
                    .Select(x => x.EquipmentBorrowingId)
                    .ToHashSet();

                var borrowingIds = borrowing.EquipmentBorrowings
                    .Select(x => x.EquipmentBorrowingId)
                    .ToHashSet();

                var invalidIds = requestIds.Except(borrowingIds).ToList();

                if (invalidIds.Any())
                    throw new ArgumentException(
                        $"Thiết bị không thuộc phiếu mượn: {string.Join(", ", invalidIds)}");

                var equipmentBorrowings = borrowing.EquipmentBorrowings
                    .Where(x => requestIds.Contains(x.EquipmentBorrowingId))
                    .ToList();

                //  Update từng thiết bị
                foreach (var item in request.Items)
                {
                    var entity = equipmentBorrowings
                        .First(x => x.EquipmentBorrowingId == item.EquipmentBorrowingId);

                    // Không cho update nếu đã xử lý
                    if (entity.Status != (short)EquipmentBorrowingStatus.Borrowed)
                        throw new ArgumentException(
                            $"Thiết bị {entity.Equipment.EquipmentCode} đã được xử lý trước đó");

                    var newStatus = item.Status;
                    if (!Enum.IsDefined(typeof(EquipmentBorrowingStatus), newStatus))
                        throw new ArgumentException("Trạng thái không hợp lệ");

                    // Không cho set lại BORROWED
                    if (newStatus == EquipmentBorrowingStatus.Borrowed)
                        throw new ArgumentException("Không thể cập nhật trạng thái về đã mượn");

                    entity.Status = (short)newStatus;
                    entity.CheckinAt = now;
                    entity.ReceivedByMemberId = member.MemberId;

                    // Validate Equipment đang BORROWED
                    if (entity.Equipment.Status != (short)EquipmentStatus.Borrowed)
                        throw new ArgumentException(
                            $"Trạng thái thiết bị có mã {entity.Equipment.EquipmentCode} không hợp lệ");

                    // Cập nhật Equipment tương ứng
                    switch (newStatus)
                    {
                        case EquipmentBorrowingStatus.Returned:
                            entity.Equipment.Status = (short)EquipmentStatus.Available;
                            break;

                        case EquipmentBorrowingStatus.Damaged:
                            entity.Equipment.Status = (short)EquipmentStatus.Damaged;
                            break;

                        case EquipmentBorrowingStatus.Lost:
                            entity.Equipment.Status = (short)EquipmentStatus.Lost;
                            break;
                    }
                    var futureReservations = await UnitOfWork.EquipmentReservationRepository.GetFutureReservationsAsync(entity.EquipmentId, now);

                    if (entity.Equipment.Status == (short)EquipmentStatus.Damaged ||
                        entity.Equipment.Status == (short)EquipmentStatus.Lost)
                    {
                        var reasonText = entity.Equipment.Status == (short)EquipmentStatus.Damaged
                            ? "thiết bị bị hư hỏng"
                            : "thiết bị bị mất";

                        // Lấy Equipment Supervisor 1 lần cho thiết bị này
                        var equipmentSupervisors = await UnitOfWork.MemberRepository
                            .GetMembersByRoleAsync((short)StaffRole.EquipmentSupervisor);
                        var equipmentSupervisorIds = equipmentSupervisors
                            .Select(m => m.MemberId)
                            .Distinct()
                            .ToList();

                        foreach (var er in futureReservations)
                        {
                            if (er.IsTemporarilyCancelled != false)
                                continue;

                            er.IsTemporarilyCancelled = null;

                            await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                                userId,
                                (short)AuditEntityType.Reservation,
                                "CANCEL_RESERVATION",
                                $"{actorName} đã chuyển sang trạng thái chờ xác nhận tự động đơn yêu cầu thiết bị (Equipment Code: {entity.Equipment.EquipmentCode}) do {reasonText} trong phiếu mượn (Id: {borrowing.BorrowingId})",
                                er.ReservationId
                            );

                            try
                            {
                                var sessions = er.Reservation?.Sessions?.ToList() ?? new List<Session>();
                                var sessionInfo = sessions.Any()
                                    ? string.Join("; ", sessions.Select(s =>
                                        $"Buổi {s.SessionNo} ({s.Request?.RequestCode ?? "N/A"})"))
                                    : "không có buổi cụ thể";

                                // Notify người tạo reservation
                                //if (er.Reservation?.CreatedByMemberId.HasValue == true)
                                //{
                                //    await _notificationService.SendPushToMembersAsync(
                                //        memberIds: new List<long> { er.Reservation.CreatedByMemberId.Value },
                                //        type: "RESERVATION",
                                //        title: "Đơn yêu cầu thiết bị đã bị huỷ",
                                //        message: $"Đơn yêu cầu thiết bị ({sessionInfo}) đã bị huỷ do {reasonText}. " +
                                //                 $"Thiết bị: {entity.Equipment.EquipmentCode}. Vui lòng kiểm tra và yêu cầu lại nếu cần."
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
                                                 $"Thiết bị: {entity.Equipment.EquipmentCode}. " +
                                                 $"Vui lòng kiểm tra và xác nhận lại tình trạng đơn."
                                    );
                                }
                            }
                            catch { }
                        }
                    }

                }



                // Tính lại BorrowingStatus
                var borrowingStatuses = borrowing.EquipmentBorrowings
                .Select(x => (EquipmentBorrowingStatus)x.Status)
                .ToList();

                var anyBorrowed = borrowingStatuses.Any(x =>
                    x == EquipmentBorrowingStatus.Borrowed);

                var anyLost = borrowingStatuses.Any(x =>
                    x == EquipmentBorrowingStatus.Lost);

                var allReturnedOrDamaged = borrowingStatuses.All(x =>
                    x == EquipmentBorrowingStatus.Returned ||
                    x == EquipmentBorrowingStatus.Damaged);

                if (anyBorrowed)
                {
                    // Nếu oldStatus = Overdue → giữ Overdue
                    borrowing.Status = oldStatus == (short)BorrowingStatus.Overdue
                        ? (short)BorrowingStatus.Overdue
                        : (short)BorrowingStatus.Borrowed;
                }
                else if (anyLost)
                {
                    borrowing.Status = (short)BorrowingStatus.PartialReturned;
                }
                else if (allReturnedOrDamaged)
                {
                    borrowing.Status = (short)BorrowingStatus.Returned;
                }




                var changeLogs = request.Items
                    .Select(x => $"EB(Id: {x.EquipmentBorrowingId}) thành {((EquipmentBorrowingStatus)x.Status)}")
                    .ToList();

                var description =
                    $"{actorName} đã cập nhật trạng thái thiết bị trong phiếu mượn (BorrowingId: {borrowing.BorrowingId}). " +
                    $"Chi tiết: {string.Join("; ", changeLogs)}.";

                await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                    userId,
                    (short)AuditEntityType.Borrowing,
                    "UPDATE_EQUIPMENT_BORROWING",
                    description,
                    borrowing.BorrowingId
                );

                await UnitOfWork.SaveChangesAsync();


                // ===== NOTIFICATION: BORROWING COMPLETED =====
                try
                {
                    var notifyMemberIds = new HashSet<long>();

                    // Luôn notify người mượn
                    notifyMemberIds.Add(borrowing.BorrowedByMemberId);

                    // Chỉ notify người cho mượn nếu KHÔNG phải người đang thao tác
                    if (borrowing.LentByMemberId != member.MemberId)
                    {
                        notifyMemberIds.Add(borrowing.LentByMemberId);
                    }


                    var completedStatuses = new List<short>
                    {
                        (short)BorrowingStatus.PartialReturned,
                        (short)BorrowingStatus.Returned
                    };

                    var wasCompleted = completedStatuses.Contains(oldStatus);
                    var isCompletedNow = completedStatuses.Contains(borrowing.Status);

                    // Chỉ gửi khi chuyển từ chưa hoàn tất -> hoàn tất
                    if (!wasCompleted && isCompletedNow)
                    {
                        var sessions = borrowing.Sessions?.ToList() ?? new List<Session>();

                        var sessionInfo = sessions.Any()
                             ? string.Join("; ",
                                 sessions
                                     .GroupBy(s => s.Request?.RequestCode ?? "N/A")
                                     .Select(g =>
                                     {
                                         var sessionNos = g.Select(s => s.SessionNo).ToList();
                                         var preview = sessionNos.Take(2);

                                         var sessionText = string.Join(", ", preview)
                                             + (sessionNos.Count > 2 ? ", ..." : "");

                                         // Lấy type dựa trên phần tử đầu tiên trong group
                                         var first = g.First();

                                         string sessionType = first.SubjectSessionId.HasValue
                                             ? "buổi học"
                                             : first.EventSessionId.HasValue
                                                 ? "buổi sự kiện"
                                                 : "buổi";

                                         return $"{sessionType} {sessionText} của yêu cầu {g.Key}";
                                     })
                             )
                             : "không có buổi cụ thể";

                        var isPartial = borrowing.Status == (short)BorrowingStatus.PartialReturned;

                        var message = isPartial
                            ? $"Đơn mượn của bạn ({sessionInfo}) đã hoàn tất (có thiết bị bị mất/hư hỏng). Vui lòng hãy kiểm tra lại thông tin!"
                            : $"Đơn mượn của bạn ({sessionInfo}) đã hoàn tất. Vui lòng hãy kiểm tra lại thông tin!";

                        await _notificationService.SendPushToMembersAsync(
                        memberIds: notifyMemberIds.ToList(),
                        type: "BORROWING",
                        title: "Hoàn tất đơn mượn",
                        message: message
                        );
                    }
                }
                catch
                {
                }
                await transaction.CommitAsync();

                var result = await UnitOfWork.BorrowingRepository.GetFullDetailAsync(borrowing.BorrowingId);

                return _mapper.Map<BorrowingBM>(result);

            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }
    }
}
