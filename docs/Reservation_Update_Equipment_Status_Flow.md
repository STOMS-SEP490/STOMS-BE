# RESERVATION UPDATE EQUIPMENT STATUS - LUỒNG XỬ LÝ

## Endpoint: PUT /api/reservations/{reservationId}/equipments/status

---

## MỤC ĐÍCH

API này dùng để **Equipment Supervisor xác nhận khả năng đáp ứng thiết bị** cho reservation.

**2 actions:**
1. **Cancel** (IsConfirmed = false): Không đáp ứng được thiết bị
2. **Uncancel** (IsConfirmed = true): Xác nhận đáp ứng được thiết bị

**Use case:**
- Equipment Supervisor nhận notification về reservation mới
- Kiểm tra thiết bị
- Xác nhận hoặc từ chối từng thiết bị

---

## VALIDATION & LỖI

### Controller
- Token không hợp lệ → 401 Unauthorized
- Role ≠ Equipment Supervisor → 403 Forbidden (Authorize Roles = "6")
- EquipmentId null hoặc rỗng → 400 Bad Request "Phải có ít nhất một thiết bị"

### Service (CancelEquipmentReservationsAsync)
- EquipmentId null hoặc rỗng → ArgumentException "Phải có ít nhất một thiết bị"
- EquipmentId trùng → ArgumentException "Danh sách thiết bị chứa mã trùng lặp"
- Reservation không tồn tại → ArgumentException "Đơn yêu cầu thiết bị không tồn tại"
- Reservation đã kết thúc → ArgumentException "Đơn yêu cầu thiết bị đã kết thúc. Không thể hủy cấp thiết bị"
- Equipment không thuộc reservation → ArgumentException "Thiết bị không thuộc đơn yêu cầu thiết bị"
- Equipment không tồn tại → ArgumentException "Thiết bị không tồn tại trong hệ thống"

### Service (UncancelEquipmentReservationsAsync)
- Tất cả validations giống Cancel
- Thêm: Borrowing conflicts → ArgumentException "Thiết bị đang được mượn"
- Thêm: Reservation conflicts → ArgumentException "Thiết bị đã có đơn khác trùng thời gian"

---

## LUỒNG XỬ LÝ

### CANCEL (IsConfirmed = false)

```
Client → PUT /api/reservations/456/equipments/status
Body: {
  "equipmentId": [1, 2],
  "isConfirmed": false
}
         ↓
Controller:
  - Kiểm tra role = Equipment Supervisor
  - Kiểm tra EquipmentId không rỗng
         ↓
Service: CancelEquipmentReservationsAsync(reservationId, equipmentIds)
         ↓
1. Validate:
   - EquipmentIds không null/rỗng
   - Không có equipmentId trùng
         ↓
2. Check Reservation tồn tại
         ↓
3. Check Reservation chưa kết thúc:
   - EndAt > now
         ↓
4. Check Equipments thuộc Reservation:
   - Tất cả equipmentIds phải trong reservation.EquipmentReservations
         ↓
5. Check Equipments tồn tại trong hệ thống
         ↓
6. Update IsTemporarilyCancelled = true:
   - Với mỗi equipment trong danh sách
         ↓
7. SaveChangesAsync()
         ↓
8. Gửi Notification:
   - Gửi cho người tạo reservation (CreatedByMemberId)
   - Title: "Đơn yêu cầu thiết bị cần xử lý lại"
   - Message: "Đơn yêu cầu thiết bị (Yêu cầu {requestCode} - {sessions}) có {count} thiết bị không đáp ứng được yêu cầu"
         ↓
9. Lấy lại reservation với details
         ↓
Response: 200 OK với reservation đã update
```

### UNCANCEL (IsConfirmed = true)

```
Client → PUT /api/reservations/456/equipments/status
Body: {
  "equipmentId": [1, 2],
  "isConfirmed": true
}
         ↓
Controller:
  - Kiểm tra role = Equipment Supervisor
  - Kiểm tra EquipmentId không rỗng
         ↓
Service: UncancelEquipmentReservationsAsync(reservationId, equipmentIds)
         ↓
1. Validate:
   - EquipmentIds không null/rỗng
   - Không có equipmentId trùng
         ↓
2. Check Reservation tồn tại
         ↓
3. Check Reservation chưa kết thúc:
   - EndAt > now
         ↓
4. Check Equipments thuộc Reservation:
   - Tất cả equipmentIds phải trong reservation.EquipmentReservations
         ↓
5. Check Equipments tồn tại trong hệ thống
         ↓
6. Check Borrowing Conflicts:
   - Equipments không được mượn trong khoảng thời gian
         ↓
7. Check Reservation Conflicts:
   - Equipments không có đơn khác trong khoảng thời gian
         ↓
8. Update IsTemporarilyCancelled = false:
   - Với mỗi equipment trong danh sách
         ↓
9. SaveChangesAsync()
         ↓
10. Lấy lại reservation với details
         ↓
Response: 200 OK với reservation đã update
```

---

## CHI TIẾT XỬ LÝ

### 1. Validate EquipmentIds

**Logic:**
```csharp
if (equipmentIds == null || !equipmentIds.Any())
    throw new ArgumentException("Phải có ít nhất một thiết bị");

var duplicateIds = equipmentIds.GroupBy(x => x).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
if (duplicateIds.Any())
    throw new ArgumentException($"Danh sách thiết bị chứa mã trùng lặp: {string.Join(", ", duplicateIds)}");
```

**Ý nghĩa:**
- Phải có ít nhất 1 thiết bị
- Không được trùng equipmentId trong danh sách

### 2. Check Reservation Chưa Kết Thúc

**Logic:**
```csharp
if (reservation.EndAt <= now)
    throw new ArgumentException($"Đơn yêu cầu thiết bị đã kết thúc lúc {reservation.EndAt:dd/MM/yyyy HH:mm}...");
```

**Ý nghĩa:**
- Không thể update status cho reservation đã kết thúc
- Chỉ có thể update khi EndAt > now

### 3. Check Equipments Thuộc Reservation

**Logic:**
```csharp
var reservationEquipmentIds = reservation.EquipmentReservations.Select(er => er.EquipmentId).ToList();
var notInReservation = equipmentIds.Except(reservationEquipmentIds).ToList();
if (notInReservation.Any())
    throw new ArgumentException($"Thiết bị mã {string.Join(", ", notInReservation)} không thuộc đơn yêu cầu thiết bị...");
```

**Ý nghĩa:**
- Tất cả equipmentIds phải thuộc reservation
- Không thể update status cho equipment không thuộc reservation

### 4. Cancel Logic

**Logic:**
```csharp
var toCancel = reservation.EquipmentReservations
    .Where(er => equipmentIds.Contains(er.EquipmentId))
    .ToList();

foreach (var er in toCancel)
{
    er.IsTemporarilyCancelled = true;
}

await UnitOfWork.SaveChangesAsync();
```

**Ý nghĩa:**
- Set IsTemporarilyCancelled = true
- Equipment Supervisor xác nhận KHÔNG đáp ứng được
- Người tạo reservation cần tìm thiết bị khác

**Notification:**
```csharp
await _notificationService.SendPushToMembersAsync(
    memberIds: new List<long> { reservation.CreatedByMemberId.Value },
    type: "RESERVATION",
    title: "Đơn yêu cầu thiết bị cần xử lý lại",
    message: $"Đơn yêu cầu thiết bị (Yêu cầu {requestCode} - {sessions}) có {toCancel.Count} thiết bị không đáp ứng được yêu cầu."
);
```

**Lý do notify:**
- Người tạo cần biết thiết bị nào không đáp ứng
- Cần tìm thiết bị thay thế hoặc update reservation

### 5. Uncancel Logic

**Logic:**
```csharp
// Check conflicts trước
var borrowingConflicts = await UnitOfWork.EquipmentBorrowingRepository.GetBorrowingConflictsAsync(...);
if (borrowingConflicts.Any())
    throw new ArgumentException("Thiết bị đang được mượn...");

var reservationConflicts = await UnitOfWork.EquipmentReservationRepository.GetReservationConflictsAsync(...);
if (reservationConflicts.Any())
    throw new ArgumentException("Thiết bị đã có đơn khác trùng thời gian...");

// Update status
var toUncancel = reservation.EquipmentReservations
    .Where(er => equipmentIds.Contains(er.EquipmentId))
    .ToList();

foreach (var er in toUncancel)
{
    er.IsTemporarilyCancelled = false;
}

await UnitOfWork.SaveChangesAsync();
```

**Ý nghĩa:**
- Phải check conflicts trước khi uncancel
- Đảm bảo equipment thực sự available
- Set IsTemporarilyCancelled = false
- Equipment Supervisor xác nhận ĐÁP ỨNG được

**Không có notification:**
- Không notify người tạo khi uncancel
- Người tạo có thể tự check status

### 6. Conflict Checks (Chỉ Uncancel)

**Borrowing Conflicts:**
```csharp
var borrowingConflicts = await UnitOfWork.EquipmentBorrowingRepository.GetBorrowingConflictsAsync(
    equipmentIds, reservation.StartAt.Value, reservation.EndAt.Value);
```

**Ý nghĩa:**
- Equipment đang được mượn trong khoảng thời gian
- Không thể uncancel nếu có conflict

**Reservation Conflicts:**
```csharp
var reservationConflicts = await UnitOfWork.EquipmentReservationRepository.GetReservationConflictsAsync(
    equipmentIds, reservationId, reservation.StartAt.Value, reservation.EndAt.Value);
```

**Ý nghĩa:**
- Equipment đã có đơn khác trong khoảng thời gian
- Không thể uncancel nếu có conflict
- Exclude chính reservation này (reservationId)

---

## VẤN ĐỀ CẦN LƯU Ý

### 1. Không Có Audit Log

**Hiện tại:**
- Không ghi audit log khi cancel/uncancel
- Không biết ai đã cancel/uncancel, khi nào

**Khuyến nghị:**
```csharp
await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
    userId,
    (short)AuditEntityType.EquipmentReservation,
    "CANCEL_EQUIPMENT",
    $"Equipment Supervisor đã cancel thiết bị {string.Join(", ", equipmentIds)} cho reservation {reservationId}",
    reservationId
);
```

### 2. Không Check Ownership (Cancel)

**Hiện tại:**
- Bất kỳ Equipment Supervisor nào cũng có thể cancel
- Không check ai đã uncancel trước đó

**Vấn đề:**
- Equipment Supervisor A uncancel
- Equipment Supervisor B cancel lại
- Không có tracking

**Khuyến nghị:**
- Thêm field: CancelledByMemberId, CancelledAt
- Hoặc ghi audit log

### 3. Không Notify Khi Uncancel

**Hiện tại:**
- Chỉ notify khi cancel
- Không notify khi uncancel

**Vấn đề:**
- Người tạo không biết equipment đã available
- Phải tự check

**Khuyến nghị:**
```csharp
// Notify khi uncancel
await _notificationService.SendPushToMembersAsync(
    memberIds: new List<long> { reservation.CreatedByMemberId.Value },
    type: "RESERVATION",
    title: "Đơn yêu cầu thiết bị đã được xác nhận",
    message: $"Đơn yêu cầu thiết bị (Yêu cầu {requestCode} - {sessions}) có {toUncancel.Count} thiết bị đã được xác nhận đáp ứng."
);
```

### 4. Không Validate Equipment Status

**Hiện tại:**
- Không check equipment status khi uncancel
- Có thể uncancel equipment Damaged, Lost, Unavailable

**Khuyến nghị:**
```csharp
var equipments = await UnitOfWork.EquipmentRepository.GetByIdsAsync(equipmentIds);
var invalidEquipments = equipments.Where(e => e.Status != (short)EquipmentStatus.Available).ToList();

if (invalidEquipments.Any())
{
    var message = string.Join(", ", invalidEquipments.Select(e => 
        $"{e.EquipmentCode} (Trạng thái: {GetEquipmentStatusVi(e.Status)})"));
    throw new ArgumentException($"Thiết bị không khả dụng: {message}");
}
```

### 5. Bulk Operation Không Có Transaction

**Hiện tại:**
- Update nhiều equipments nhưng không dùng transaction
- Nếu có lỗi ở giữa → một số equipments đã update, một số chưa

**Khuyến nghị:**
```csharp
await using var transaction = await UnitOfWork.BeginTransactionAsync();

try
{
    // Update equipments
    foreach (var er in toCancel)
    {
        er.IsTemporarilyCancelled = true;
    }
    
    await UnitOfWork.SaveChangesAsync();
    
    // Audit log
    await UnitOfWork.AuditLogRepository.AddAuditLogAsync(...);
    await UnitOfWork.SaveChangesAsync();
    
    await transaction.CommitAsync();
    
    // Notification (sau commit)
    try
    {
        await _notificationService.SendPushToMembersAsync(...);
    }
    catch (Exception ex)
    {
        // Log error
    }
}
catch
{
    await transaction.RollbackAsync();
    throw;
}
```

### 6. Không Có Reason

**Hiện tại:**
- Không có lý do khi cancel
- Người tạo không biết tại sao không đáp ứng

**Khuyến nghị:**
```csharp
public class ReservationStatusRequest
{
    public List<long> EquipmentId { get; set; }
    public bool IsConfirmed { get; set; }
    public string? Reason { get; set; } // Thêm reason
}

// Lưu reason
er.CancelReason = request.Reason;
er.IsTemporarilyCancelled = true;
```

### 7. Không Có Partial Update

**Hiện tại:**
- Phải truyền tất cả equipmentIds muốn cancel/uncancel
- Không thể cancel/uncancel từng equipment riêng lẻ

**Lưu ý:**
- Đây không phải vấn đề, chỉ là design choice
- API hỗ trợ bulk operation

---

## SO SÁNH CANCEL VS UNCANCEL

| Tiêu chí | Cancel | Uncancel |
|----------|--------|----------|
| **Role** | Equipment Supervisor | Equipment Supervisor |
| **IsConfirmed** | false | true |
| **IsTemporarilyCancelled** | true | false |
| **Check conflicts** | Không | Có (Borrowing + Reservation) |
| **Notification** | Có (người tạo) | Không |
| **Audit log** | Không | Không |
| **Reason** | Không | Không |
| **Use case** | Không đáp ứng được | Xác nhận đáp ứng được |

---

## RESPONSE EXAMPLES

### Request - Cancel Equipment

```http
PUT /api/reservations/456/equipments/status
Authorization: Bearer {token}
Content-Type: application/json

{
  "equipmentId": [1, 2],
  "isConfirmed": false
}
```

### Request - Uncancel Equipment

```http
PUT /api/reservations/456/equipments/status
Authorization: Bearer {token}
Content-Type: application/json

{
  "equipmentId": [1, 2],
  "isConfirmed": true
}
```

### Response Success (200 OK)

```json
{
  "reservationId": 456,
  "createdByMemberId": 10,
  "startAt": "2026-05-10T08:00:00",
  "endAt": "2026-05-10T12:00:00",
  "createdAt": "2026-05-03T14:30:00",
  "isTemporarilyCancelled": true,
  "equipmentReservations": [
    {
      "equipmentReservationId": 789,
      "equipmentId": 1,
      "isTemporarilyCancelled": true
    },
    {
      "equipmentReservationId": 790,
      "equipmentId": 2,
      "isTemporarilyCancelled": true
    },
    {
      "equipmentReservationId": 791,
      "equipmentId": 3,
      "isTemporarilyCancelled": false
    }
  ]
}
```

### Response Error - Reservation Ended (400 Bad Request)

```json
{
  "message": "Đơn yêu cầu thiết bị mã 456 đã kết thúc lúc 10/05/2026 12:00. Không thể hủy cấp thiết bị của đơn đã kết thúc."
}
```

### Response Error - Equipment Not In Reservation (400 Bad Request)

```json
{
  "message": "Thiết bị mã 5, 6 không thuộc đơn yêu cầu thiết bị mã 456. Danh sách thiết bị thuộc đơn yêu cầu thiết bị: 1, 2, 3."
}
```

### Response Error - Borrowing Conflict (400 Bad Request)

```json
{
  "message": "Thiết bị đang được mượn trong khoảng thời gian 10/05/2026 08:00 - 10/05/2026 12:00: EQ001 - Máy chiếu Epson (Id: 1)"
}
```

---

## USE CASES

### Use Case 1: Equipment Supervisor Cancel Thiết Bị

**Tình huống:**
- Reservation mới được tạo
- Equipment Supervisor kiểm tra thiết bị
- Phát hiện thiết bị hỏng hoặc không có sẵn
- Cancel thiết bị

**Request:**
```
PUT /api/reservations/456/equipments/status
Body: { "equipmentId": [1], "isConfirmed": false }
```

**Kết quả:**
- Equipment 1: IsTemporarilyCancelled = true
- Người tạo nhận notification
- Cần tìm thiết bị thay thế

### Use Case 2: Equipment Supervisor Uncancel Thiết Bị

**Tình huống:**
- Equipment đã bị cancel trước đó
- Thiết bị đã được sửa hoặc có sẵn
- Equipment Supervisor uncancel

**Request:**
```
PUT /api/reservations/456/equipments/status
Body: { "equipmentId": [1], "isConfirmed": true }
```

**Kết quả:**
- Equipment 1: IsTemporarilyCancelled = false
- Reservation có thể sử dụng thiết bị

### Use Case 3: Cancel Nhiều Thiết Bị Cùng Lúc

**Tình huống:**
- Reservation có 5 thiết bị
- Equipment Supervisor kiểm tra
- 2 thiết bị không đáp ứng
- Cancel cả 2 cùng lúc

**Request:**
```
PUT /api/reservations/456/equipments/status
Body: { "equipmentId": [1, 2], "isConfirmed": false }
```

**Kết quả:**
- Equipment 1, 2: IsTemporarilyCancelled = true
- Người tạo nhận notification: "có 2 thiết bị không đáp ứng"

### Use Case 4: Uncancel Fail Do Conflict

**Tình huống:**
- Equipment đã bị cancel
- Trong lúc đó, có reservation khác đặt equipment
- Equipment Supervisor cố uncancel
- Fail do conflict

**Request:**
```
PUT /api/reservations/456/equipments/status
Body: { "equipmentId": [1], "isConfirmed": true }
```

**Kết quả:**
- Error: "Thiết bị đã có đơn khác trùng thời gian"
- Không thể uncancel

---

## KHUYẾN NGHỊ CẢI THIỆN

### 1. Thêm Audit Log

```csharp
await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
    userId,
    (short)AuditEntityType.EquipmentReservation,
    isConfirmed ? "UNCANCEL_EQUIPMENT" : "CANCEL_EQUIPMENT",
    $"Equipment Supervisor {actorName} đã {(isConfirmed ? "xác nhận" : "hủy")} thiết bị {string.Join(", ", equipmentIds)} cho reservation {reservationId}",
    reservationId
);
```

### 2. Thêm Notification Khi Uncancel

```csharp
if (isConfirmed && managerIds != null)
{
    await _notificationService.SendPushToMembersAsync(
        memberIds: new List<long> { managerIds.Value },
        type: "RESERVATION",
        title: "Đơn yêu cầu thiết bị đã được xác nhận",
        message: $"Đơn yêu cầu thiết bị (Yêu cầu {requestCode} - {sessions}) có {toUncancel.Count} thiết bị đã được xác nhận đáp ứng."
    );
}
```

### 3. Thêm Reason

```csharp
public class ReservationStatusRequest
{
    public List<long> EquipmentId { get; set; }
    public bool IsConfirmed { get; set; }
    public string? Reason { get; set; }
}

// Lưu reason
foreach (var er in toCancel)
{
    er.IsTemporarilyCancelled = true;
    er.CancelReason = request.Reason;
    er.CancelledAt = now;
    er.CancelledByMemberId = memberId;
}
```

### 4. Validate Equipment Status

```csharp
if (isConfirmed)
{
    var equipments = await UnitOfWork.EquipmentRepository.GetByIdsAsync(equipmentIds);
    var invalidEquipments = equipments.Where(e => e.Status != (short)EquipmentStatus.Available).ToList();

    if (invalidEquipments.Any())
    {
        var message = string.Join(", ", invalidEquipments.Select(e => 
            $"{e.EquipmentCode} (Trạng thái: {GetEquipmentStatusVi(e.Status)})"));
        throw new ArgumentException($"Thiết bị không khả dụng: {message}");
    }
}
```

### 5. Thêm Transaction

```csharp
await using var transaction = await UnitOfWork.BeginTransactionAsync();

try
{
    // Update equipments
    // Audit log
    await UnitOfWork.SaveChangesAsync();
    
    await transaction.CommitAsync();
    
    // Notification (sau commit)
    try
    {
        await _notificationService.SendPushToMembersAsync(...);
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "Failed to send notification");
    }
}
catch
{
    await transaction.RollbackAsync();
    throw;
}
```

### 6. Thêm Tracking Fields

```csharp
public class EquipmentReservation
{
    public bool? IsTemporarilyCancelled { get; set; }
    public string? CancelReason { get; set; }
    public DateTime? CancelledAt { get; set; }
    public long? CancelledByMemberId { get; set; }
    public DateTime? ConfirmedAt { get; set; }
    public long? ConfirmedByMemberId { get; set; }
}
```

---

**Tài liệu được tạo bởi Kiro AI**
**Ngày:** 2026-05-03
