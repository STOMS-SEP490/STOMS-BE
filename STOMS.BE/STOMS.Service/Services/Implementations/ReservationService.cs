using AutoMapper;
using CloudinaryDotNet.Core;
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
    public class ReservationService : CrudService<Reservation, ReservationBM>, IReservationService
    {
        private readonly IMapper _mapper;
        private readonly INotificationService _notificationService;

        public ReservationService(IUnitOfWork unitOfWork, IMapper mapper, INotificationService notificationService)
            : base(unitOfWork, mapper)
        {
            _mapper = mapper;
            _notificationService = notificationService;
        }

        protected override IEntityRepository<Reservation> GetRepository()
            => UnitOfWork.ReservationRepository;

        public override async Task<ReservationBM> GetByIdAsync(long id, bool includeDetails = true)
        {
            var entity = includeDetails
                ? await UnitOfWork.ReservationRepository.GetByIdWithDetailsAsync(id)
                : await UnitOfWork.ReservationRepository.GetByIdAsync(id);

            if (entity == null)
                return null;

            var bm = _mapper.Map<ReservationBM>(entity);

            // Tính toán IsTemporarilyCancelled theo logic: null > true > false
            if (entity.EquipmentReservations != null && entity.EquipmentReservations.Any())
            {
                bm.IsTemporarilyCancelled = entity.EquipmentReservations.Any(er => er.IsTemporarilyCancelled == null)
                    ? (bool?)null
                    : entity.EquipmentReservations.Any(er => er.IsTemporarilyCancelled == true)
                        ? true
                        : false;
            }

            return bm;
        }

        public async Task<PagedResult<EquipmentBM>> GetPagedAvailabilityAsync(
    CheckAvailabilityBM filter,
    int pageNumber,
    int pageSize)
        {
            if (!filter.StartAt.HasValue)
                throw new ArgumentException("Giờ đặt không được để trống");

            if (!filter.EndAt.HasValue)
                throw new ArgumentException("Giờ trả không được để trống");

            if (filter.StartAt >= filter.EndAt)
                throw new ArgumentException("Giờ trả phải lớn hơn giờ đặt");

         

            var query = UnitOfWork.EquipmentRepository.GetQuery();

            //  STATUS FILTER
            if (filter.Statuses != null && filter.Statuses.Any())
            {
                var statusValues = new List<short>();

                foreach (var s in filter.Statuses)
                {
                    if (string.IsNullOrWhiteSpace(s))
                        continue;

                    if (short.TryParse(s, out var num))
                    {
                        statusValues.Add(num);
                        continue;
                    }

                    if (Enum.TryParse<EquipmentStatus>(s, true, out var enumVal))
                    {
                        statusValues.Add((short)enumVal);
                    }
                }

                if (statusValues.Any())
                {
                    query = query.Where(e => statusValues.Contains(e.Status));
                }
            }

            // CATEGORY LIST
            if (filter.CategoryIds != null && filter.CategoryIds.Any())
            {
                query = query.Where(e => filter.CategoryIds.Contains(e.CategoryId));
            }

            // NAME
            if (!string.IsNullOrWhiteSpace(filter.EquipmentName))
            {
                var name = filter.EquipmentName.Trim().ToLower();
                query = query.Where(e => e.EquipmentName.ToLower().Contains(name));
            }

            // CODE
            if (!string.IsNullOrWhiteSpace(filter.EquipmentCode))
            {
                var code = filter.EquipmentCode.Trim().ToLower();
                query = query.Where(e => e.EquipmentCode.ToLower().Contains(code));
            }

            // RESERVATION OVERLAP
            query = query.Where(e =>
                !e.EquipmentReservations.Any(er =>
                    er.IsTemporarilyCancelled != true &&
                    er.Reservation.StartAt < filter.EndAt &&
                    er.Reservation.EndAt > filter.StartAt));

            // BORROWING OVERLAP
            query = query.Where(e =>
                !e.EquipmentBorrowings.Any(b =>
                    b.Status == (short)EquipmentBorrowingStatus.Borrowed &&
                    b.CheckoutAt < filter.EndAt &&
                    b.Borrowing.ReturnedDueDate > filter.StartAt));

            var totalItems = await query.CountAsync();

            var items = await query
                .OrderBy(e => e.Status)
                .ThenBy(e => e.EquipmentName)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .Select(e => new EquipmentBM
                {
                    EquipmentId = e.EquipmentId,
                    CategoryId = e.CategoryId,
                    Category = e.Category == null ? null : new CategoryBM
                    {
                        CategoryId = e.Category.CategoryId,
                        CategoryName = e.Category.CategoryName
                    },
                    EquipmentName = e.EquipmentName,
                    EquipmentCode = e.EquipmentCode,
                    Status = (EquipmentStatus)e.Status,
                    ImgLink = e.ImgLink,
                    CreatedAt = e.CreatedAt,
                    SponsoredBy = e.SponsoredBy,
                    Description = e.Description,
                    HandoverMinute = e.HandoverMinute,
                })
                .ToListAsync();

            return new PagedResult<EquipmentBM>
            {
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalItems = totalItems,
                TotalPages = (int)Math.Ceiling(totalItems / (double)pageSize),
                Items = items
            };
        }

        public async Task<List<ReservationBM>> CreateAsync(List<ReservationBM>? model, long userId)
        {
            var now = VietnamTimeHelper.Now();

            if (model == null || !model.Any())
                throw new ArgumentException("Danh sách đơn yêu cầu thiết bị không hợp lệ.");

            // 1. Validate Required
            var errors = new List<string>();

            for (int i = 0; i < model.Count; i++)
            {
                var item = model[i];

                if (!string.IsNullOrWhiteSpace(item.StartAtInput))
                {
                    if (!TryParseReservationDateTime(item.StartAtInput.Trim(), out var startDt))
                        errors.Add($"Đơn yêu cầu thiết bị thứ {i + 1}: Giờ đặt sai định dạng.");
                    else
                        item.StartAt = startDt;
                }
                else if (!item.StartAt.HasValue)
                    errors.Add($"Đơn yêu cầu thiết bị thứ {i + 1}: Giờ đặt không được để trống");

                if (!string.IsNullOrWhiteSpace(item.EndAtInput))
                {
                    if (!TryParseReservationDateTime(item.EndAtInput.Trim(), out var endDt))
                        errors.Add($"Đơn yêu cầu thiết bị thứ {i + 1}: Giờ trả sai định dạng.");
                    else
                        item.EndAt = endDt;
                }
                else if (!item.EndAt.HasValue)
                    errors.Add($"Đơn yêu cầu thiết bị thứ {i + 1}: Giờ trả không được để trống");
                    
                if (item.StartAt.HasValue && item.StartAt.Value < now)
                    errors.Add($"Đơn yêu cầu thiết bị thứ {i + 1}: Giờ đặt phải >= hiện tại ({item.StartAt})");

                if (item.StartAt.HasValue && item.EndAt.HasValue && item.EndAt.Value <= item.StartAt.Value)
                    errors.Add($"Đơn yêu cầu thiết bị thứ {i + 1}: Giờ trả phải > giờ đặt ({item.StartAt} -> {item.EndAt})");

                if (item.EquipmentReservations == null || !item.EquipmentReservations.Any())
                    errors.Add($"Đơn yêu cầu thiết bị thứ {i + 1}: Phải có ít nhất 1 thiết bị");

                if (item.EquipmentReservations != null)
                {
                    var eqIds = item.EquipmentReservations.Select(x => x.EquipmentId).ToList();
                    var duplicateEqIds = eqIds.GroupBy(x => x).Where(g => g.Count() > 1).Select(g => g.Key).ToList();

                    if (duplicateEqIds.Any())
                        errors.Add($"Đơn yêu cầu thiết bị thứ {i + 1}: Thiết bị trùng trong đơn: {string.Join(", ", duplicateEqIds)}");
                }
            }

            if (errors.Any())
                throw new ArgumentException(string.Join("; ", errors));

            var allEquipmentIds = model
               .SelectMany(r => r.EquipmentReservations.Select(e => e.EquipmentId))
               .Distinct()
               .ToList();
            var allSessionIds = model
            .Where(r => r.SessionIds != null)
            .SelectMany(r => r.SessionIds)
            .Distinct()
            .ToList();

            // 2.1 Check session nếu có truyền SessionId

            var sessions = new List<Session>();

            if (allSessionIds.Any())
            {
                sessions = await UnitOfWork.SessionRepository.GetByIdsAsync(allSessionIds);

                // Session không tồn tại
                var foundIds = sessions.Select(s => s.SessionId).ToHashSet();
                var missingIds = allSessionIds.Except(foundIds).ToList();
                if (missingIds.Any())
                    throw new ArgumentException($"Các mã phiên sau không tồn tại: {string.Join(", ", missingIds)}");

                // Session đã có reservation
                var usedSessions = sessions.Where(s => s.ReservationId != null).ToList();
                if (usedSessions.Any())
                {
                    var messages = usedSessions
                        .Select(s => $"Mã phiên {s.SessionId} đã được gán cho đơn yêu cầu thiết bị có mã là {s.ReservationId}");
                    throw new ArgumentException($"Các phiên đã có đơn: {string.Join("; ", messages)}");
                }

                var allowedStatuses = new HashSet<short>
            {
                (short)SessionStatus.Approved,             // 2
                (short)SessionStatus.Assigning,            // 4
                (short)SessionStatus.AssignmentRejected,   // 5
                (short)SessionStatus.Assigned              // 6
            };

                var invalidSessions = sessions
                    .Where(s => !allowedStatuses.Contains(s.Status))
                    .ToList();

                if (invalidSessions.Any())
                {
                    var message = string.Join("; ",
                        invalidSessions.Select(s =>
                            $"Buổi {s.SessionNo} đang ở trạng thái {GetSessionStatusVi(s.Status)}"));

                    throw new ArgumentException(
                        $"Chỉ cho phép đặt thiết bị với các buổi ở trạng thái hợp lệ. Các buổi không hợp lệ: {message}");
                }
            }

            var duplicateSessionIds = model
            .Where(r => r.SessionIds != null)
            .SelectMany(r => r.SessionIds)
            .GroupBy(x => x)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key)
            .ToList();

            if (duplicateSessionIds.Any())
                throw new ArgumentException($"Mã phiên bị trùng giữa các đơn yêu cầu thiết bị: {string.Join(", ", duplicateSessionIds)}");

            // Không được trùng thiết bị
            var temp = new List<(int Index, long EquipmentId, DateTime Start, DateTime End)>();

            for (int i = 0; i < model.Count; i++)
            {
                var r = model[i];

                foreach (var eq in r.EquipmentReservations)
                {
                    temp.Add((i, eq.EquipmentId, r.StartAt.Value, r.EndAt.Value));
                }
            }

            var group = temp.GroupBy(x => x.EquipmentId);

            foreach (var g in group)
            {
                var sorted = g.OrderBy(x => x.Start).ToList();

                for (int i = 0; i < sorted.Count - 1; i++)
                {
                    if (sorted[i].End > sorted[i + 1].Start)
                    {
                        throw new ArgumentException(
                            $"Bất cập nội bộ giữa các đơn yêu cầu thiết bị thứ {sorted[i].Index} và {sorted[i + 1].Index} (Thiết bị {g.Key})");
                    }
                }
            }
            var equipmentIds = allEquipmentIds;
       // 2. Check member tồn tại

            var createdByMember = await UnitOfWork.MemberRepository.GetByUserIdAsync(userId);

            if (createdByMember == null)
                throw new ArgumentException("Người tạo đơn yêu cầu thiết bị không tồn tại.");


            // 3. Check thiết bị tồn tại

            var existingEquipmentIds = await UnitOfWork.EquipmentRepository.GetExistingEquipmentIdsAsync(equipmentIds);

            var notFoundIds = equipmentIds.Except(existingEquipmentIds).ToList();

            if (notFoundIds.Any())
                throw new ArgumentException($"Thiết bị không tồn tại: {string.Join(", ", notFoundIds)}");


            // 4. Check Equipment.Status = AVAILABLE || BORROWED

            //var invalidEquipments = await UnitOfWork.EquipmentRepository.GetInvalidEquipmentsAsync(equipmentIds);

            //if (invalidEquipments.Any())
            //{
            //    var message = string.Join(", ",
            //        invalidEquipments.Select(x =>
            //            $"Mã: {x.EquipmentCode} - Tên: {x.EquipmentName} - Trạng thái: {GetEquipmentStatusVi(x.Status)}"));

            //    throw new ArgumentException($"Thiết bị sau không khả dụng: {message}");
            //}


            // 5. Check Borrowing overlap

            foreach (var item in model)
            {
                var itemEquipmentIds = item.EquipmentReservations
                    .Select(e => e.EquipmentId)
                    .ToList();

                var borrowingConflicts = await UnitOfWork
                    .EquipmentBorrowingRepository
                    .GetBorrowingConflictsAsync(
                        itemEquipmentIds,
                        item.StartAt.Value,
                        item.EndAt.Value
                    );

                if (borrowingConflicts.Any())
                {
                    var message = string.Join(", ",
                        borrowingConflicts.Select(x =>
                            $"{x.Equipment.EquipmentCode}"));

                    throw new ArgumentException(
                        $"Đơn yêu cầu thiết bị ({item.StartAt:dd/MM/yyyy HH:mm} - {item.EndAt:dd/MM/yyyy HH:mm}) " +
                        $"bị trùng thiết bị đang mượn có mã là: {message}");
                }
            }


            // 6. Check Reservation overlap (active only)

            foreach (var item in model)
            {
                var itemEquipmentIds = item.EquipmentReservations
                    .Select(e => e.EquipmentId)
                    .ToList();

                var reservationConflicts = await UnitOfWork
                    .EquipmentReservationRepository
                    .GetReservationConflictsAsync(
                        itemEquipmentIds,
                        item.StartAt.Value,
                        item.EndAt.Value
                    );

                if (reservationConflicts.Any())
                {
                    var message = string.Join("; ",
                        reservationConflicts.Select(x =>
                            $"{x.Equipment.EquipmentCode} - {x.Equipment.EquipmentName}, " +
                            $"Mã đơn yêu cầu thiết bị {x.ReservationId} " +
                            $"({x.Reservation.StartAt:dd/MM/yyyy HH:mm}-{x.Reservation.EndAt:dd/MM/yyyy HH:mm})"));

                    throw new ArgumentException(
                        $"Đơn yêu cầu thiết bị ({item.StartAt:dd/MM/yyyy HH:mm} - {item.EndAt:dd/MM/yyyy HH:mm}) " +
                        $"bị trùng đơn yêu cầu: {message}");
                }
            }

            // 7. Transaction

            await using var transaction =
                await UnitOfWork.BeginTransactionAsync();

            try
            {
                var createdReservations = new List<Reservation>();

                foreach (var item in model)
                {
                    var entity = new Reservation
                    {
                        CreatedByMemberId = createdByMember.MemberId,
                        StartAt = item.StartAt,
                        EndAt = item.EndAt,
                        CreatedAt = now
                    };

                    foreach (var eq in item.EquipmentReservations)
                    {
                        entity.EquipmentReservations.Add(new EquipmentReservation
                        {
                            EquipmentId = eq.EquipmentId,
                            IsTemporarilyCancelled = null,
                            CreatedAt = now
                        });
                    }

                    await UnitOfWork.ReservationRepository.AddAsync(entity);

                    createdReservations.Add(entity);
                }

                await UnitOfWork.SaveChangesAsync();

                // SESSION gán RESERVATION
                var pairs = model.Zip(createdReservations, (m, r) => new { item = m, reservation = r });

                foreach (var pair in pairs)
                {
                    if (pair.item.SessionIds == null || !pair.item.SessionIds.Any())
                        continue;

                    var itemSessions = sessions
                        .Where(s => pair.item.SessionIds.Contains(s.SessionId))
                        .ToList();

                    foreach (var session in itemSessions)
                    {
                        session.ReservationId = pair.reservation.ReservationId;
                        session.UpdatedAt = now;
                    }
                }


                // Actor
                var actorName = createdByMember?.FullName ?? "Unknown";
                // Audit từng reservation
                var pairsReservation = model.Zip(createdReservations, (m, r) => new { item = m, reservation = r });

                foreach (var pair in pairsReservation)
                {
                    var equipmentInfos = pair.item.EquipmentReservations
                        .Select(x => $"EquipmentId: {x.EquipmentId}");

                    var sessionInfo = pair.item.SessionIds != null && pair.item.SessionIds.Any()
    ? string.Join(", ", pair.item.SessionIds)
    : "Không có session";

                    var description =
                        $"{actorName} đã tạo đơn yêu cầu thiết bị (ReservationId: {pair.reservation.ReservationId}) " +
                        $"từ {pair.reservation.StartAt:dd/MM/yyyy HH:mm} đến {pair.reservation.EndAt:dd/MM/yyyy HH:mm}. " +
                        $"Thiết bị: {string.Join(", ", equipmentInfos)}. " +
                        $"Session: {sessionInfo}.";

                    await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                        userId,
                        (short)AuditEntityType.Reservation,
                        "CREATE_RESERVATION",
                        description,
                        pair.reservation.ReservationId
                    );
                }

                await UnitOfWork.SaveChangesAsync();

                await transaction.CommitAsync();

                // ===== NOTIFICATION (GỬI SAU KHI COMMIT) =====
                try
                {
                    var pairsNotify = model.Zip(createdReservations, (m, r) => new { item = m, reservation = r });

                    var equipmentSupervisors = await UnitOfWork.MemberRepository.GetMembersByRoleAsync((short)StaffRole.EquipmentSupervisor);

                    var supervisorIds = equipmentSupervisors
                        .Select(m => m.MemberId)
                        .Distinct()
                        .ToList();

                    if (supervisorIds.Any())
                    {
                        foreach (var pair in pairsNotify)
                        {
                            var sessionList = sessions
                            .Where(s => pair.item.SessionIds != null && pair.item.SessionIds.Contains(s.SessionId))
                            .ToList();

                            string message;

                            if (sessionList.Any())
                            {
                                var sessionInfo = string.Join(", ", sessionList.Select(s => $"Buổi {s.SessionNo}"));
                                var requestCode = sessionList.FirstOrDefault()?.Request?.RequestCode;

                                message = !string.IsNullOrEmpty(requestCode)
                                    ? $"Đơn yêu cầu thiết bị (Yêu cầu :{requestCode} - { sessionInfo}) vừa được tạo. Vui lòng kiểm tra thiết bị và xác nhận khả năng đáp ứng."
                                    : $"Đơn {pair.reservation.ReservationId} ({sessionInfo}) vừa được tạo. Vui lòng kiểm tra thiết bị và xác nhận khả năng đáp ứng.";
                            }
                            else
                            {
                                message = $"Đơn {pair.reservation.ReservationId} ({pair.reservation.StartAt:dd/MM HH:mm}) vừa được tạo. Vui lòng kiểm tra thiết bị và xác nhận khả năng đáp ứng.";
                            }
                            await _notificationService.SendPushToMembersAsync(
                                memberIds: supervisorIds,
                                type: "RESERVATION",
                                title: "Có đơn yêu cầu thiết bị mới",
                                message: message
                            );
                        }
                    }
                }
                catch (Exception)
                {
                    // Log lỗi nhưng không throw để không ảnh hưởng việc tạo reservation
                    // Reservation đã được tạo thành công
                }

                var ids = createdReservations
                    .Select(x => x.ReservationId)
                    .ToList();

                var entities = await UnitOfWork.ReservationRepository.GetByIdsAsync(ids);

                return _mapper.Map<List<ReservationBM>>(entities);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<ReservationBM> UpdateAsync(long id, ReservationBM model, long userId)
        {
            var now = VietnamTimeHelper.Now();

            // 1. Validate Required

            if (!model.StartAt.HasValue)
                throw new ArgumentException("Thời gian bắt đầu không được để trống.");

            if (!model.EndAt.HasValue)
                throw new ArgumentException("Thời gian kết thúc không được để trống.");

            if (model.StartAt.Value < now)
                throw new ArgumentException(
                    $"Thời gian bắt đầu ({model.StartAt:dd/MM/yyyy HH:mm}) phải lớn hơn hoặc bằng thời điểm hiện tại ({now:dd/MM/yyyy HH:mm}).");

            if (model.EndAt.Value <= model.StartAt.Value)
                throw new ArgumentException(
                    $"Thời gian kết thúc ({model.EndAt:dd/MM/yyyy HH:mm}) phải lớn hơn thời gian bắt đầu ({model.StartAt:dd/MM/yyyy HH:mm}).");

            if (model.EquipmentReservations == null || !model.EquipmentReservations.Any())
                throw new ArgumentException("Danh sách thiết bị không được để trống.");

            var equipmentIds = model.EquipmentReservations
                .Select(x => x.EquipmentId)
                .ToList();

            // Không được trùng
            var duplicateEquipmentIds = equipmentIds.GroupBy(x => x).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
            if (duplicateEquipmentIds.Any())
                throw new ArgumentException(
                    $"Danh sách thiết bị bị trùng gồm các mã thiết bị: {string.Join(", ", duplicateEquipmentIds)}. Mỗi thiết bị chỉ được đặt 1 lần.");


            // 2. Check reservation tồn tại

            var reservation = await UnitOfWork.ReservationRepository.GetReservationWithEquipmentsAsync(id);

            if (reservation == null)
                throw new ArgumentException("Đơn yêu cầu thiết bị không tồn tại.");

            var createdByMember = await UnitOfWork.MemberRepository.GetByUserIdAsync(userId);

            if (createdByMember == null)
                throw new ArgumentException("Người tạo đơn yêu cầu thiết bị không tồn tại.");

            if (reservation.CreatedByMemberId != createdByMember.MemberId)
                throw new ArgumentException("Bạn không phải là người tạo đơn yêu cầu thiết bị trước này nên không thể cập nhật.");

            // Nếu reservation đã bắt đầu thành không cho chỉnh sửa thời gian
            if (reservation.StartAt <= now)
                throw new ArgumentException(
                    $"Đơn yêu cầu thiết bị đã bắt đầu lúc {reservation.StartAt:dd/MM/yyyy HH:mm}. Không thể chỉnh sửa đơn đã bắt đầu.");

          
            // Check session tồn tại
            var sessions = new List<Session>();

            if (model.SessionIds != null && model.SessionIds.Any())
            {
                sessions = await UnitOfWork.SessionRepository.GetByIdsAsync(model.SessionIds);

                var notFoundSessionIds = model.SessionIds.Except(sessions.Select(s => s.SessionId)).ToList();
                if (notFoundSessionIds.Any())               
                    throw new ArgumentException($"Các phiên không tồn tại có mã là: {string.Join(", ", notFoundSessionIds)}.");

                var allowedStatuses = new HashSet<short>
            {
                (short)SessionStatus.Approved,             // 2
                (short)SessionStatus.Assigning,            // 4
                (short)SessionStatus.AssignmentRejected,   // 5
                (short)SessionStatus.Assigned              // 6
            };

                var invalidSessions = sessions
                    .Where(s => !allowedStatuses.Contains(s.Status))
                    .ToList();

                if (invalidSessions.Any())
                {
                    var message = string.Join("; ",
                        invalidSessions.Select(s =>
                            $"Buổi {s.SessionNo} đang ở trạng thái {GetSessionStatusVi(s.Status)}"));

                    throw new ArgumentException(
                        $"Chỉ cho phép yêu cầu thiết bị với các buổi ở trạng thái hợp lệ. Các buổi không hợp lệ: {message}");
                }


            }

            // 3. Check equipment tồn tại

            var existingEquipmentIds = await UnitOfWork.EquipmentRepository.GetExistingEquipmentIdsAsync(equipmentIds);
            var notFound = equipmentIds.Except(existingEquipmentIds).ToList();

            if (notFound.Any())
                throw new ArgumentException($"Các thiết bị không tồn tại có mã là: {string.Join(", ", notFound)}.");

            // 4. Check Status

            //var invalidEquipments = await UnitOfWork.EquipmentRepository.GetInvalidEquipmentsAsync(equipmentIds);

            //if (invalidEquipments.Any())
            //{
            //    var message = string.Join("; ",
            //        invalidEquipments.Select(x =>
            //            $"{x.EquipmentCode} (Trạng thái: {GetEquipmentStatusVi(x.Status)})"));
            //    throw new ArgumentException(
            //        $"Thiết bị không khả dụng. Chỉ thiết bị \"Sẵn sàng\" hoặc \"Đang mượn\" mới được đặt. Các thiết bị không khả dụng có mã là: {message}");
            //}

            // 5. Borrowing overlap

            var borrowingConflicts = await UnitOfWork.EquipmentBorrowingRepository.GetBorrowingConflictsAsync(equipmentIds, model.StartAt.Value, model.EndAt.Value);

            if (borrowingConflicts.Any())
            {
                var message = string.Join("; ",
                    borrowingConflicts.Select(x =>
                        $"Mã thiết bị: {x.Equipment.EquipmentCode} - Tên thiết bị: {x.Equipment.EquipmentName}"));
                throw new ArgumentException(
                    $"Các thiết bị đang được mượn trong khoảng thời gian {model.StartAt:dd/MM/yyyy HH:mm} - {model.EndAt:dd/MM/yyyy HH:mm}: {message}");
            }

            // 6. Reservation overlap (exclude itself)

            var reservationConflicts = await UnitOfWork.EquipmentReservationRepository.GetReservationConflictsAsync(equipmentIds, id, model.StartAt.Value, model.EndAt.Value);

            if (reservationConflicts.Any())
            {
                var message = string.Join("; ",
                    reservationConflicts.Select(x =>
                        $"Mã thiết bị: {x.Equipment.EquipmentCode} - Mã đơn yêu cầu thiết bị trước: {x.ReservationId} ({x.Reservation.StartAt:dd/MM/yyyy HH:mm}-{x.Reservation.EndAt:dd/MM/yyyy HH:mm})"));
                throw new ArgumentException(
                    $"Thiết bị đã có đơn khác trùng thời gian {model.StartAt:dd/MM/yyyy HH:mm} - {model.EndAt:dd/MM/yyyy HH:mm}: {message}");
            }


            // 7. Transaction

            await using var transaction =
                await UnitOfWork.BeginTransactionAsync();

            try
            {
                // ===== OLD DATA (TRƯỚC UPDATE) =====
                var oldStart = reservation.StartAt;
                var oldEnd = reservation.EndAt;

                var oldEquipmentIds = reservation.EquipmentReservations
                    .Select(x => x.EquipmentId)
                    .ToList();

                var oldSessions = await UnitOfWork.SessionRepository
                    .GetByReservationIdAsync(reservation.ReservationId);

                var oldSessionIds = oldSessions
                    .Select(x => x.SessionId)
                    .ToList();

                // ===== NEW DATA =====
                var newEquipmentIds = equipmentIds;
                var newSessionIds = model.SessionIds ?? oldSessionIds;

                // ===== CHECK REAL CHANGES =====

                bool isTimeChanged =
                    (oldStart != model.StartAt || oldEnd != model.EndAt);

                bool isEquipmentChanged =
                    oldEquipmentIds.Count != newEquipmentIds.Count ||
                    oldEquipmentIds.Except(newEquipmentIds).Any() ||
                    newEquipmentIds.Except(oldEquipmentIds).Any();

                bool isSessionChanged =
                    oldSessionIds.Count != newSessionIds.Count ||
                    oldSessionIds.Except(newSessionIds).Any() ||
                    newSessionIds.Except(oldSessionIds).Any();

                if (!isTimeChanged &&
                    !isEquipmentChanged &&
                    !isSessionChanged)
                {
                    throw new ArgumentException(
                        "Không có thay đổi nào để cập nhật.");
                }
                // ===== TIME CHANGE =====
                string timeChange = "";

                if (oldStart != model.StartAt || oldEnd != model.EndAt)
                {
                    timeChange =
                        $"Thời gian: {oldStart:dd/MM/yyyy HH:mm} đến {oldEnd:dd/MM/yyyy HH:mm} thành " +
                        $"{model.StartAt:dd/MM/yyyy HH:mm} đến {model.EndAt:dd/MM/yyyy HH:mm}";
                }


                // ===== EQUIPMENT CHANGE =====
                var addedEquipments = newEquipmentIds.Except(oldEquipmentIds).ToList();
                var removedEquipments = oldEquipmentIds.Except(newEquipmentIds).ToList();

                var equipmentChanges = new List<string>();

                if (addedEquipments.Any())
                    equipmentChanges.Add($"Thêm: {string.Join(", ", addedEquipments)}");

                if (removedEquipments.Any())
                    equipmentChanges.Add($"Bỏ: {string.Join(", ", removedEquipments)}");

                var equipmentChange = equipmentChanges.Any()
                    ? string.Join("; ", equipmentChanges)
                    : "Không thay đổi";


                // ===== SESSION CHANGE =====
                var addedSessions = newSessionIds.Except(oldSessionIds).ToList();
                var removedSessions = oldSessionIds.Except(newSessionIds).ToList();

                var sessionChanges = new List<string>();

                if (addedSessions.Any())
                    sessionChanges.Add($"Thêm: {string.Join(", ", addedSessions)}");

                if (removedSessions.Any())
                    sessionChanges.Add($"Bỏ: {string.Join(", ", removedSessions)}");

                var sessionChange = sessionChanges.Any()
                    ? string.Join("; ", sessionChanges)
                    : "Không thay đổi";

                // ===== UPDATE DATA =====
                // chỉ update thời gian khi reservation chưa bắt đầu
                if (isTimeChanged)
                {
                    reservation.StartAt = model.StartAt;
                    reservation.EndAt = model.EndAt;
                }

                // lưu trạng thái cũ của equipment
                var oldStatusMap = reservation.EquipmentReservations
                    .ToDictionary(
                        er => er.EquipmentId,
                        er => er.IsTemporarilyCancelled
                    );

                // xóa equipment cũ
                UnitOfWork.EquipmentReservationRepository
                    .RemoveRange(reservation.EquipmentReservations);

                // add lại equipment mới
                foreach (var item in model.EquipmentReservations)
                {
                    bool? status = null;

                    // chỉ giữ trạng thái cũ khi KHÔNG đổi thời gian
                    if (!isTimeChanged &&
                        oldStatusMap.TryGetValue(item.EquipmentId, out var oldStatus))
                    {
                        status = oldStatus;
                    }

                    reservation.EquipmentReservations.Add(
                        new EquipmentReservation
                        {
                            EquipmentId = item.EquipmentId,
                            IsTemporarilyCancelled = status,
                            CreatedAt = now
                        });
                }

                // 3. Update sessions

                if (model.SessionIds != null)
                {           

                    // gỡ session cũ
                    foreach (var s in oldSessions)
                    {
                        s.ReservationId = null;
                    }

                    foreach (var s in sessions)
                    {
                        s.ReservationId = reservation.ReservationId;
                        s.UpdatedAt = now;
                    }
                }

                // ===== BUILD DESCRIPTION =====
                var actorName = createdByMember?.FullName ?? "Unknown";

                var changes = new List<string>();

                if (!string.IsNullOrEmpty(timeChange))
                    changes.Add(timeChange);

                changes.Add($"Thiết bị(Id): {equipmentChange}");
                changes.Add($"Session(Id): {sessionChange}");

                var description =
                    $"{actorName} đã cập nhật đơn yêu cầu thiết bị (ReservationId: {reservation.ReservationId}). " +
                    $"Thay đổi: {string.Join(". ", changes)}.";


                // ===== AUDIT =====
                await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                    userId,
                    (short)AuditEntityType.Reservation,
                    "UPDATE_RESERVATION",
                    description,
                    reservation.ReservationId
                );
                await UnitOfWork.SaveChangesAsync();

                await transaction.CommitAsync();

                // ===== NOTIFICATION (GỬI SAU KHI COMMIT) =====
                try
                {
                    var equipmentSupervisors = await UnitOfWork.MemberRepository
                        .GetMembersByRoleAsync((short)StaffRole.EquipmentSupervisor);

                    var supervisorIds = equipmentSupervisors
                        .Select(m => m.MemberId)
                        .Distinct()
                        .ToList();

                    if (supervisorIds.Any())
                    {
                        var sessionList = sessions
                            .Where(s => model.SessionIds?.Contains(s.SessionId) == true)
                            .ToList();

                        string message;

                        if (sessionList.Any())
                        {
                            var sessionInfo = string.Join(", ", sessionList.Select(s => $"Buổi {s.SessionNo}"));
                            var requestCode = sessionList.FirstOrDefault()?.Request?.RequestCode;

                            message = !string.IsNullOrEmpty(requestCode)
                                ? $"Đơn yêu cầu thiết bị (Yêu cầu :{requestCode} - {sessionInfo}) vừa được cập nhật lại. Vui lòng kiểm tra lại khả năng đáp ứng thiết bị."
                                : $"Đơn {reservation.ReservationId} ({sessionInfo}) vừa được cập nhật. Vui lòng kiểm tra lại khả năng đáp ứng thiết bị.";
                        }
                        else
                        {
                            message = $"Đơn {reservation.ReservationId} ({reservation.StartAt:dd/MM HH:mm}) vừa được cập nhật. Vui lòng kiểm tra lại khả năng đáp ứng thiết bị.";
                        }

                        await _notificationService.SendPushToMembersAsync(
                            memberIds: supervisorIds,
                            type: "RESERVATION",
                            title: "Đơn yêu cầu thiết bị đã được cập nhật",
                            message: message
                        );
                    }
                }
                catch (Exception)
                {
                    // Log lỗi nhưng không throw để không ảnh hưởng việc update reservation
                    // Reservation đã được update thành công
                }

                return await GetByIdAsync(id, true);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<PagedResult<ReservationBM>> GetPagedFilteredAsync(
                                ReservationBM filter,
                                int pageNumber,
                                int pageSize)
        {
            var query = UnitOfWork.ReservationRepository.GetReservationQuery();
            if (filter != null)
            {
                // ReservationId
                if (filter.ReservationId > 0)
                {
                    query = query.Where(x =>
                        x.ReservationId == filter.ReservationId);
                }

                // CreatedByMemberId
                if (filter.CreatedByMemberId.HasValue &&
                    filter.CreatedByMemberId > 0)
                {
                    query = query.Where(x =>
                        x.CreatedByMemberId == filter.CreatedByMemberId);
                }

                // StartAt
                if (filter.StartAt.HasValue)
                {
                    query = query.Where(x =>
                        x.StartAt >= filter.StartAt);
                }

                // EndAt
                if (filter.EndAt.HasValue)
                {
                    query = query.Where(x =>
                        x.EndAt <= filter.EndAt);
                }

                // CreatedAt
                if (filter.CreatedAt.HasValue)
                {
                    var date = filter.CreatedAt.Value.Date;

                    query = query.Where(x =>
                        x.CreatedAt.HasValue &&
                        x.CreatedAt.Value.Date == date);
                }

                // filter theo EquipmentReservation
                if (filter.IsTemporarilyCancelledStatuses != null && filter.IsTemporarilyCancelledStatuses.Any())
                {
                    var statuses = filter.IsTemporarilyCancelledStatuses
                        .Select(s => s?.Trim().ToLower())
                        .Where(s => !string.IsNullOrEmpty(s))
                        .Distinct()
                        .ToList();

                    if (statuses.Any())
                    {
                        var hasNull = statuses.Contains("null");
                        var hasTrue = statuses.Contains("true");
                        var hasFalse = statuses.Contains("false");

                        // Build query dựa trên các trạng thái được chọn
                        query = query.Where(x =>
                            (hasNull && x.EquipmentReservations.Any(er => er.IsTemporarilyCancelled == null)) ||
                            (hasTrue && x.EquipmentReservations.Any(er => er.IsTemporarilyCancelled == true)) ||
                            (hasFalse && x.EquipmentReservations.All(er => er.IsTemporarilyCancelled == false))
                        );
                    }
                }
            }

            var totalItems = await query.CountAsync();

            var items = await query
                .OrderByDescending(x => x.CreatedAt)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .Select(x => new ReservationBM
                {
                    ReservationId = x.ReservationId,
                    CreatedByMemberId = x.CreatedByMemberId,
                    StartAt = x.StartAt,
                    EndAt = x.EndAt,
                    CreatedAt = x.CreatedAt,
                    CreatedByMember = x.CreatedByMember == null ? null : new MemberBM
                    {
                        MemberId = x.CreatedByMember.MemberId,
                        FullName = x.CreatedByMember.FullName,
                        AvatarUrl = x.CreatedByMember.AvatarUrl,
                        Phone = x.CreatedByMember.Phone,
                        UserId = x.CreatedByMember.UserId,
                        User = x.CreatedByMember.User == null ? null : new UserBM
                        {
                            Email = x.CreatedByMember.User.Email,
                        }
                    },
                    IsTemporarilyCancelled = x.EquipmentReservations.Any(er => er.IsTemporarilyCancelled == null)
                        ? (bool?)null
                        : x.EquipmentReservations.Any(er => er.IsTemporarilyCancelled == true)
                            ? true
                            : false,
                    TotalEquipments = x.EquipmentReservations.Count(),
                })
                .ToListAsync();

            return new PagedResult<ReservationBM>
            {
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalItems = totalItems,
                TotalPages = (int)Math.Ceiling(totalItems / (double)pageSize),
                Items = items
            };
        }

        public async Task<ReservationBM> CancelEquipmentReservationsAsync(long reservationId, List<long> equipmentIds, long userId)
        {
            var now = VietnamTimeHelper.Now();

            // 1. Validate
            if (equipmentIds == null || !equipmentIds.Any())
                throw new ArgumentException("Phải có ít nhất một thiết bị");

            var duplicateIds = equipmentIds.GroupBy(x => x).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
            if (duplicateIds.Any())
                throw new ArgumentException($"Danh sách thiết bị chứa mã trùng lặp: {string.Join(", ", duplicateIds)}. Mỗi thiết bị chỉ được liệt kê 1 lần.");

            var reservation = await UnitOfWork.ReservationRepository.GetReservationWithEquipmentsAsync(reservationId);
            if (reservation == null)
                throw new ArgumentException($"Đơn yêu cầu thiết bị với mã {reservationId} không tồn tại trong hệ thống.");

            if (reservation.StartAt <= now)
                throw new ArgumentException($"Đơn yêu cầu thiết bị mã {reservationId} đã bắt đầu lúc {reservation.StartAt:dd/MM/yyyy HH:mm}. Không thể hủy cấp thiết bị của đơn đã bắt đầu.");

            var reservationEquipmentIds = reservation.EquipmentReservations.Select(er => er.EquipmentId).ToList();
            var notInReservation = equipmentIds.Except(reservationEquipmentIds).ToList();
            if (notInReservation.Any())
                throw new ArgumentException($"Thiết bị mã {string.Join(", ", notInReservation)} không thuộc đơn yêu cầu thiết bị mã {reservationId}. Danh sách thiết bị thuộc đơn yêu cầu thiết bị: {string.Join(", ", reservationEquipmentIds)}.");

            var existingEquipmentIds = await UnitOfWork.EquipmentRepository.GetExistingEquipmentIdsAsync(equipmentIds);
            var notFoundIds = equipmentIds.Except(existingEquipmentIds).ToList();
            if (notFoundIds.Any())
                throw new ArgumentException($"Thiết bị mã {string.Join(", ", notFoundIds)} không tồn tại trong hệ thống.");

            // Get member info for audit log
            var member = await UnitOfWork.MemberRepository.GetByUserIdAsync(userId);
            if (member == null)
                throw new ArgumentException("Người dùng không tồn tại.");

            var toCancel = reservation.EquipmentReservations
                .Where(er => equipmentIds.Contains(er.EquipmentId))
                .ToList();

            foreach (var er in toCancel)
            {
                er.IsTemporarilyCancelled = true;
            }

            await UnitOfWork.SaveChangesAsync();

            // ===== AUDIT LOG =====
            var actorName = member.FullName ?? "Unknown";
            var equipmentInfo = string.Join(", ", equipmentIds);
            
            await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                userId,
                (short)AuditEntityType.Reservation,
                "CANCEL_EQUIPMENT",
                $"Giám sát thiết bị {actorName} đã hủy cấp {toCancel.Count} thiết bị (EquipmentIds: {equipmentInfo}) cho đơn yêu cầu thiết bị (ReservationId: {reservationId}).",
                reservationId
            );

            await UnitOfWork.SaveChangesAsync();

            var sessionInfos = reservation.Sessions
             .Select(s => $"Buổi {s.SessionNo}")
             .ToList();

            var requestCode = reservation.Sessions
                .Select(s => s.Request?.RequestCode)
                .FirstOrDefault();

            // ===== NOTIFICATION =====

            var managerIds = reservation.CreatedByMemberId;

            if (managerIds != null)
            {
                await _notificationService.SendPushToMembersAsync(
                    memberIds: new List<long> { managerIds.Value },
                    type: "RESERVATION",
                    title: "Đơn yêu cầu thiết bị cần xử lý lại",
                message: $"Đơn yêu cầu thiết bị (Yêu cầu {requestCode} - {string.Join(", ", sessionInfos)}) có {toCancel.Count} thiết bị không đáp ứng được yêu cầu."
                );
            }


            return await GetByIdAsync(reservationId, true);
        }

        public async Task<ReservationBM> UncancelEquipmentReservationsAsync(long reservationId, List<long> equipmentIds, long userId)
        {
            var now = VietnamTimeHelper.Now();

            if (equipmentIds == null || !equipmentIds.Any())
                throw new ArgumentException("Phải có ít nhất một thiết bị");

            var duplicateIds = equipmentIds.GroupBy(x => x).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
            if (duplicateIds.Any())
                throw new ArgumentException($"Danh sách thiết bị chứa mã trùng lặp: {string.Join(", ", duplicateIds)}. Mỗi thiết bị chỉ được liệt kê 1 lần.");

            var reservation = await UnitOfWork.ReservationRepository.GetReservationWithEquipmentsAsync(reservationId);
            if (reservation == null)
                throw new ArgumentException($"Đơn yêu cầu thiết bị với mã {reservationId} không tồn tại trong hệ thống.");

            if (reservation.StartAt <= now)
                throw new ArgumentException($"Đơn yêu cầu thiết bị mã {reservationId} đã bắt đầu lúc {reservation.StartAt:dd/MM/yyyy HH:mm}. Không thể cấp thiết bị cho đơn đã bắt đầu.");

            var reservationEquipmentIds = reservation.EquipmentReservations.Select(er => er.EquipmentId).ToList();
            var notInReservation = equipmentIds.Except(reservationEquipmentIds).ToList();
            if (notInReservation.Any())
                throw new ArgumentException($"Thiết bị mã {string.Join(", ", notInReservation)} không thuộc đơn yêu cầu thiết bị mã {reservationId}. Danh sách thiết bị thuộc đơn yêu cầu thiết bị: {string.Join(", ", reservationEquipmentIds)}.");

            var existingEquipmentIds = await UnitOfWork.EquipmentRepository.GetExistingEquipmentIdsAsync(equipmentIds);
            var notFoundIds = equipmentIds.Except(existingEquipmentIds).ToList();
            if (notFoundIds.Any())
                throw new ArgumentException($"Thiết bị mã {string.Join(", ", notFoundIds)} không tồn tại trong hệ thống.");

            var borrowingConflicts = await UnitOfWork.EquipmentBorrowingRepository.GetBorrowingConflictsAsync(
                equipmentIds, reservation.StartAt!.Value, reservation.EndAt!.Value);
            if (borrowingConflicts.Any())
            {
                var message = string.Join("; ",
                    borrowingConflicts.Select(x =>
                        $"{x.Equipment.EquipmentCode} - {x.Equipment.EquipmentName} (Id: {x.EquipmentId})"));
                throw new ArgumentException($"Thiết bị đang được mượn trong khoảng thời gian {reservation.StartAt:dd/MM/yyyy HH:mm} - {reservation.EndAt:dd/MM/yyyy HH:mm}: {message}");
            }

            var reservationConflicts = await UnitOfWork.EquipmentReservationRepository.GetReservationConflictsAsync(
                equipmentIds, reservationId, reservation.StartAt!.Value, reservation.EndAt!.Value);
            if (reservationConflicts.Any())
            {
                var message = string.Join("; ",
                    reservationConflicts.Select(x =>
                        $"{x.Equipment.EquipmentCode} (Id: {x.EquipmentId}) - Đơn yêu cầu thiết bị:{x.ReservationId} ({x.Reservation.StartAt:dd/MM/yyyy HH:mm}-{x.Reservation.EndAt:dd/MM/yyyy HH:mm})"));
                throw new ArgumentException($"Thiết bị đã có đơn khác trùng thời gian {reservation.StartAt:dd/MM/yyyy HH:mm} - {reservation.EndAt:dd/MM/yyyy HH:mm}: {message}");
            }

            // Get member info for audit log
            var member = await UnitOfWork.MemberRepository.GetByUserIdAsync(userId);
            if (member == null)
                throw new ArgumentException("Người dùng không tồn tại.");

            var toUncancel = reservation.EquipmentReservations
                .Where(er => equipmentIds.Contains(er.EquipmentId))
                .ToList();

            foreach (var er in toUncancel)
            {
                er.IsTemporarilyCancelled = false;
            }

            await UnitOfWork.SaveChangesAsync();

            // ===== AUDIT LOG =====
            var actorName = member.FullName ?? "Unknown";
            var equipmentInfo = string.Join(", ", equipmentIds);
            
            await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                userId,
                (short)AuditEntityType.Reservation,
                "UNCANCEL_EQUIPMENT",
                $"Giám sát thiết bị {actorName} đã xác nhận đáp ứng {toUncancel.Count} thiết bị (EquipmentIds: {equipmentInfo}) cho đơn yêu cầu thiết bị (ReservationId: {reservationId}).",
                reservationId
            );

            await UnitOfWork.SaveChangesAsync();

            // ===== NOTIFICATION (CHỈ KHI TẤT CẢ THIẾT BỊ ĐÃ ĐƯỢC XÁC NHẬN) =====
            // Check xem tất cả thiết bị đã được confirm chưa
            var allEquipmentsConfirmed = reservation.EquipmentReservations.All(er => er.IsTemporarilyCancelled == false);

            if (allEquipmentsConfirmed && reservation.CreatedByMemberId.HasValue)
            {
                var sessionInfos = reservation.Sessions
                    .Select(s => $"Buổi {s.SessionNo}")
                    .ToList();

                var requestCode = reservation.Sessions
                    .Select(s => s.Request?.RequestCode)
                    .FirstOrDefault();

                await _notificationService.SendPushToMembersAsync(
                    memberIds: new List<long> { reservation.CreatedByMemberId.Value },
                    type: "RESERVATION",
                    title: "Đơn yêu cầu thiết bị đã được xác nhận đầy đủ",
                    message: $"Đơn yêu cầu thiết bị (Yêu cầu {requestCode} - {string.Join(", ", sessionInfos)}) đã được xác nhận đầy đủ. Tất cả {reservation.EquipmentReservations.Count} thiết bị đã sẵn sàng."
                );
            }

            return await GetByIdAsync(reservationId, true);
        }

        public async Task<bool> DeleteAsync(long reservationId, long userId)
        {
            var now = VietnamTimeHelper.Now();

            // ===== CHECK USER =====
            var member = await UnitOfWork.MemberRepository.GetByUserIdAsync(userId);
            if (member == null)
                throw new ArgumentException("Người dùng không tồn tại.");

            // ===== CHECK RESERVATION =====
            var reservation = await UnitOfWork.ReservationRepository.GetByIdWithDetailsAsync(reservationId);

            if (reservation == null)
                throw new ArgumentException("Đơn yêu cầu thiết bị không tồn tại.");

            // ===== BUSINESS RULE =====
            // Không cho xóa nếu reservation đã bắt đầu
            if (reservation.StartAt <= now)
                throw new ArgumentException("Reservation đã bắt đầu. Không thể xóa.");


            // Không cho xóa nếu người xóa không phải là người tạo
            if (reservation.CreatedByMemberId != member.MemberId)
                throw new ArgumentException("Bạn không phải là người tạo nên Không thể xóa.");

            // ===== TRANSACTION =====
            await using var transaction = await UnitOfWork.BeginTransactionAsync();

            try
            {
                var actorName = member.FullName ?? "Unknown";

                // Lưu info phục vụ audit
                var start = reservation.StartAt;
                var end = reservation.EndAt;
                var equipments = reservation.EquipmentReservations?
                .Select(x => x.Equipment)
                .Where(e => e != null)
                .Select(e => $"\"{e.EquipmentName}\" (Code: {e.EquipmentCode}, ID: {e.EquipmentId})")
                .ToList();
                var equipmentText = (equipments != null && equipments.Any())
                ? string.Join("; ", equipments)
                : "Không có";
                // ===== REMOVE RELATED =====
                // Xóa equipment reservations
                var equipmentReservations = await UnitOfWork.EquipmentReservationRepository.GetByReservationIdAsync(reservationId); // query sạch từ DB

                if (equipmentReservations.Any())
                {
                    UnitOfWork.EquipmentReservationRepository
                        .RemoveRange(equipmentReservations);
                }

                // Gỡ session khỏi reservation
                var sessions = await UnitOfWork.SessionRepository
                    .GetByReservationIdAsync(reservationId);

                foreach (var s in sessions)
                {
                    s.ReservationId = null;
                    s.UpdatedAt = now;
                }

                // ===== DELETE =====
                var reservationToDelete = await UnitOfWork.ReservationRepository
                    .GetByIdAsync(reservationId, trackChanges: true);
                UnitOfWork.ReservationRepository.Delete(reservationToDelete);
                // ===== AUDIT =====
                var description =
                $"{actorName} đã xóa đơn yêu cầu thiết bị thiết bị (ReservationId: {reservationId}). " +
                $"Thời gian: {start:dd/MM/yyyy HH:mm} - {end:dd/MM/yyyy HH:mm}. " +
                $"Thiết bị: {equipmentText}.";

                await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                    userId,
                    (short)AuditEntityType.Reservation,
                    "DELETE_RESERVATION",
                    description,
                    reservationId
                );

                await UnitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();

                return true;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        private static bool TryParseReservationDateTime(string s, out DateTime value) =>
            DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out value)
            || DateTime.TryParse(s, out value);

        private static string GetEquipmentStatusVi(short status) =>
            status switch
            {
                (short)EquipmentStatus.Available => "Sẵn sàng",
                (short)EquipmentStatus.Borrowed => "Đang mượn",
                (short)EquipmentStatus.Damaged => "Hỏng",
                (short)EquipmentStatus.Lost => "Mất",
                (short)EquipmentStatus.Unavailable => "Không khả dụng",
                _ => status.ToString()
            };

        private string GetSessionStatusVi(short status)
        {
            return status switch
            {
                1 => "Chờ duyệt",
                2 => "Đã duyệt",
                3 => "Từ chối",
                4 => "Đã phân công",
                5 => "Từ chối phân công",
                6 => "Duyệt phân công",
                7 => "Huỷ",
                8 => "Đang diễn ra",
                9 => "Hoàn thành",
                _ => "Không xác định"
            };
        }
    }
}
