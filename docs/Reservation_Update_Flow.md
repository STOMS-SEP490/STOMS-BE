# RESERVATION UPDATE - LUỒNG XỬ LÝ

## Endpoint: PUT /api/reservations/{id}

---

## VALIDATION & LỖI

### Controller
- Token không hợp lệ (thiếu userId) → 401 Unauthorized
- Role ≠ Manager hoặc Equipment Supervisor → 403 Forbidden (Authorize Roles = "1,6")
- Reservation không tồn tại → 404 Not Found

### Service (UpdateAsync)
- StartAt null → ArgumentException "Thời gian bắt đầu không được để trống"
- EndAt null → ArgumentException "Thời gian kết thúc không được để trống"
- StartAt < now → ArgumentException "Thời gian bắt đầu phải >= hiện tại"
- EndAt <= StartAt → ArgumentException "Thời gian kết thúc phải > thời gian bắt đầu"
- Không có thiết bị → ArgumentException "Danh sách thiết bị không được để trống"
- Thiết bị trùng → ArgumentException "Danh sách thiết bị bị trùng"
- Reservation không tồn tại → ArgumentException "Đơn yêu cầu thiết bị không tồn tại"
- Member không tồn tại → ArgumentException "Người tạo đơn yêu cầu thiết bị không tồn tại"
- Không phải người tạo → ArgumentException "Bạn không phải là người tạo đơn yêu cầu thiết bị trước này nên không thể cập nhật"
- Đã kết thúc → ArgumentException "Đơn yêu cầu thiết bị đã kết thúc. Không thể chỉnh sửa đơn đã kết thúc"
- Đã bắt đầu + đổi thời gian → ArgumentException "Đơn yêu cầu thiết bị đã bắt đầu. Không thể thay đổi thời gian khi đơn đã bắt đầu"
- Session không tồn tại → ArgumentException "Các phiên không tồn tại"
- Session status không hợp lệ → ArgumentException "Chỉ cho phép yêu cầu thiết bị với các buổi ở trạng thái hợp lệ"
- Equipment không tồn tại → ArgumentException "Các thiết bị không tồn tại"
- Trùng với borrowing → ArgumentException "Các thiết bị đang được mượn"
- Trùng với reservation khác → ArgumentException "Thiết bị đã có đơn khác trùng thời gian"
- Không có thay đổi → ArgumentException "Không có thay đổi nào để cập nhật"

---

## LUỒNG XỬ LÝ

```
Client → PUT /api/reservations/{id}
Body: {
  "startAt": "2026-05-10T08:00:00",
  "endAt": "2026-05-10T12:00:00",
  "sessionIds": [123, 124],
  "equipmentReservations": [
    { "equipmentId": 1 },
    { "equipmentId": 3 }
  ]
}
         ↓
Controller:
  - Kiểm tra role = Manager hoặc Equipment Supervisor
  - Lấy userId từ token
         ↓
Service: UpdateAsync(id, model, userId)
         ↓
1. Validate Required:
   - StartAt/EndAt không null
   - StartAt >= now
   - EndAt > StartAt
   - Có ít nhất 1 thiết bị
   - Không có thiết bị trùng
         ↓
2. Check Reservation tồn tại
         ↓
3. Check Member tồn tại (userId)
         ↓
4. Check Ownership:
   - Chỉ người tạo mới được update
         ↓
5. Check Reservation đã kết thúc:
   - Nếu EndAt <= now → không cho update
         ↓
6. Check Reservation đã bắt đầu:
   - Nếu StartAt <= now → isStarted = true
   - Nếu isStarted + đổi thời gian → lỗi
         ↓
7. Validate Sessions (nếu có):
   - Sessions tồn tại
   - Sessions ở trạng thái hợp lệ (Approved/Assigning/AssignmentRejected/Assigned)
         ↓
8. Check Equipment tồn tại
         ↓
9. Check Borrowing Conflicts:
   - Thiết bị có đang được mượn không
   - Thời gian mượn có overlap không
         ↓
10. Check Reservation Conflicts:
    - Thiết bị có đơn khác không (exclude chính nó)
    - Thời gian đơn khác có overlap không
         ↓
11. Begin Transaction
         ↓
12. Lưu OLD DATA:
    - oldStart, oldEnd
    - oldEquipmentIds
    - oldSessionIds
         ↓
13. Xác định NEW DATA:
    - newEquipmentIds
    - newSessionIds (nếu không truyền → giữ nguyên)
         ↓
14. Check Real Changes:
    - isTimeChanged (chỉ khi chưa bắt đầu)
    - isEquipmentChanged
    - isSessionChanged
    - Nếu không có thay đổi → lỗi
         ↓
15. Build Change Description:
    - Time change: "Thời gian: ... thành ..."
    - Equipment change: "Thêm: ...; Bỏ: ..."
    - Session change: "Thêm: ...; Bỏ: ..."
         ↓
16. Update Reservation:
    - Update thời gian (nếu chưa bắt đầu)
    - Xóa tất cả EquipmentReservations cũ
    - Thêm EquipmentReservations mới
    - Giữ IsTemporarilyCancelled nếu không đổi thời gian
    - Reset IsTemporarilyCancelled = null nếu đổi thời gian
         ↓
17. Update Sessions:
    - Gỡ sessions cũ (ReservationId = null)
    - Gán sessions mới (ReservationId = reservation.ReservationId)
         ↓
18. Ghi AuditLog:
    - Action: "UPDATE_RESERVATION"
    - Description: Chi tiết thay đổi
         ↓
19. SaveChangesAsync()
         ↓
20. Commit Transaction
         ↓
21. Gửi Notification (SAU KHI commit):
    - Gửi cho tất cả Equipment Supervisors
    - Nếu có sessions: "Đơn yêu cầu thiết bị (Yêu cầu: {requestCode} - {sessionInfo}) vừa được cập nhật..."
    - Nếu không có sessions: "Đơn {reservationId} ({startAt}) vừa được cập nhật..."
    - Nếu notification fail → không rollback
         ↓
22. Lấy lại reservation với details
         ↓
Response: 200 OK với reservation đã update
```

---

## CHI TIẾT XỬ LÝ

### 1. Ownership Check

**Chỉ người tạo mới được update:**
```csharp
if (reservation.CreatedByMemberId != createdByMember.MemberId)
    throw new ArgumentException("Bạn không phải là người tạo...");
```

**Lý do:**
- Tránh Manager update đơn của người khác
- Đảm bảo trách nhiệm rõ ràng

**Ngoại lệ:**
- Equipment Supervisor có thể update status (cancel/uncancel equipment)
- Nhưng không thể update thông tin chính (thời gian, thiết bị, sessions)

### 2. Không Cho Update Khi Đã Kết Thúc

**Logic:**
```csharp
if (reservation.EndAt <= now)
    throw new ArgumentException("Đơn yêu cầu thiết bị đã kết thúc...");
```

**Lý do:**
- Đơn đã kết thúc → không còn ý nghĩa update
- Tránh thay đổi dữ liệu lịch sử

### 3. Không Cho Đổi Thời Gian Khi Đã Bắt Đầu

**Logic:**
```csharp
bool isStarted = reservation.StartAt <= now;

if (isStarted)
{
    if (model.StartAt != reservation.StartAt || model.EndAt != reservation.EndAt)
        throw new ArgumentException("Đơn yêu cầu thiết bị đã bắt đầu...");
}
```

**Lý do:**
- Đơn đã bắt đầu → thiết bị đang được sử dụng
- Không thể thay đổi thời gian khi đang sử dụng
- Có thể đổi thiết bị hoặc sessions nhưng không đổi thời gian

**Cho phép khi đã bắt đầu:**
- Thêm/bớt thiết bị
- Thêm/bớt sessions
- Không đổi thời gian

### 4. Check Real Changes

**Vấn đề:**
- Client có thể gửi request update nhưng không có thay đổi gì
- Tránh transaction không cần thiết

**Giải pháp:**
```csharp
bool isTimeChanged = !isStarted && (oldStart != model.StartAt || oldEnd != model.EndAt);
bool isEquipmentChanged = oldEquipmentIds.Count != newEquipmentIds.Count || ...;
bool isSessionChanged = oldSessionIds.Count != newSessionIds.Count || ...;

if (!isTimeChanged && !isEquipmentChanged && !isSessionChanged)
    throw new ArgumentException("Không có thay đổi nào để cập nhật.");
```

### 5. Build Change Description

**Mục đích:**
- Ghi rõ ràng những gì đã thay đổi
- Dễ dàng audit và tracking

**Logic:**
```csharp
// Time change
if (oldStart != model.StartAt || oldEnd != model.EndAt)
    timeChange = "Thời gian: ... thành ...";

// Equipment change
var addedEquipments = newEquipmentIds.Except(oldEquipmentIds);
var removedEquipments = oldEquipmentIds.Except(newEquipmentIds);
equipmentChange = "Thêm: ...; Bỏ: ...";

// Session change
var addedSessions = newSessionIds.Except(oldSessionIds);
var removedSessions = oldSessionIds.Except(newSessionIds);
sessionChange = "Thêm: ...; Bỏ: ...";
```

**Ví dụ:**
```
"Thời gian: 10/05/2026 08:00 đến 10/05/2026 12:00 thành 10/05/2026 09:00 đến 10/05/2026 13:00. 
Thiết bị(Id): Thêm: 3, 4; Bỏ: 1. 
Session(Id): Thêm: 125; Bỏ: 123."
```

### 6. IsTemporarilyCancelled Logic

**Khi đổi thời gian:**
- Reset tất cả IsTemporarilyCancelled = null
- Lý do: Thời gian mới → Equipment Supervisor cần xác nhận lại

**Khi KHÔNG đổi thời gian:**
- Giữ nguyên IsTemporarilyCancelled của thiết bị cũ
- Thiết bị mới: IsTemporarilyCancelled = null

**Code:**
```csharp
// Lưu trạng thái cũ
var oldStatusMap = reservation.EquipmentReservations
    .ToDictionary(er => er.EquipmentId, er => er.IsTemporarilyCancelled);

// Xóa tất cả equipment cũ
UnitOfWork.EquipmentReservationRepository.RemoveRange(reservation.EquipmentReservations);

// Thêm lại equipment mới
foreach (var item in model.EquipmentReservations)
{
    bool? status = null;
    
    // Chỉ giữ trạng thái cũ khi KHÔNG đổi thời gian
    if (!isTimeChanged && oldStatusMap.TryGetValue(item.EquipmentId, out var oldStatus))
    {
        status = oldStatus;
    }
    
    reservation.EquipmentReservations.Add(new EquipmentReservation
    {
        EquipmentId = item.EquipmentId,
        IsTemporarilyCancelled = status,
        CreatedAt = now
    });
}
```

**Ví dụ:**

**Scenario 1: Đổi thời gian**
```
Old: Equipment 1 (IsTemporarilyCancelled = false), Equipment 2 (null)
New: Equipment 1, Equipment 2
→ Equipment 1: null (reset)
→ Equipment 2: null (reset)
```

**Scenario 2: Không đổi thời gian, đổi thiết bị**
```
Old: Equipment 1 (IsTemporarilyCancelled = false), Equipment 2 (null)
New: Equipment 1, Equipment 3
→ Equipment 1: false (giữ nguyên)
→ Equipment 3: null (mới)
```

### 7. Session Linking

**Gỡ sessions cũ:**
```csharp
foreach (var s in oldSessions)
{
    s.ReservationId = null;
}
```

**Gán sessions mới:**
```csharp
foreach (var s in sessions)
{
    s.ReservationId = reservation.ReservationId;
    s.UpdatedAt = now;
}
```

**Lưu ý:**
- Nếu không truyền SessionIds → giữ nguyên sessions cũ
- Nếu truyền SessionIds = [] → gỡ tất cả sessions

### 8. Notification Logic

**Gửi cho:**
- Tất cả Equipment Supervisors

**Nội dung:**
- Nếu có sessions: "Đơn yêu cầu thiết bị (Yêu cầu: {requestCode} - {sessionInfo}) vừa được cập nhật..."
- Nếu không có sessions: "Đơn {reservationId} ({startAt}) vừa được cập nhật..."

**Mục đích:**
- Equipment Supervisor kiểm tra lại khả năng đáp ứng
- Đặc biệt khi đổi thời gian hoặc thiết bị

---

## VẤN ĐỀ CẦN LƯU Ý

### 1. Notification TRONG Transaction (CẦN FIX)

**Vấn đề hiện tại:**
```csharp
// Notification GỬI TRƯỚC commit
await _notificationService.SendPushToMembersAsync(...);

await transaction.CommitAsync();
```

**Rủi ro:**
- Nếu notification fail → Exception throw
- Transaction rollback
- Reservation KHÔNG được update (dù logic đúng)

**Giải pháp:**
```csharp
// Commit TRƯỚC
await transaction.CommitAsync();

// Gửi notification SAU commit
try
{
    if (supervisorIds.Any())
    {
        await _notificationService.SendPushToMembersAsync(...);
    }
}
catch (Exception ex)
{
    // Log lỗi nhưng không throw
    _logger.LogError(ex, "Failed to send notification");
}
```

### 2. Hard Delete EquipmentReservations

**Hiện tại:**
```csharp
UnitOfWork.EquipmentReservationRepository.RemoveRange(reservation.EquipmentReservations);
```

**Rủi ro:**
- Mất lịch sử IsTemporarilyCancelled
- Không biết Equipment Supervisor đã xác nhận gì trước đó

**Khuyến nghị:**
- Cân nhắc soft delete hoặc versioning
- Hoặc lưu lịch sử vào bảng audit riêng

### 3. SessionIds = null vs []

**Hiện tại:**
```csharp
var newSessionIds = model.SessionIds ?? oldSessionIds;
```

**Ý nghĩa:**
- null: Giữ nguyên sessions cũ
- []: Gỡ tất cả sessions

**Vấn đề:**
- Client có thể không biết sự khác biệt
- Có thể vô tình gỡ tất cả sessions

**Khuyến nghị:**
- Document rõ ràng behavior
- Hoặc thêm flag riêng: `clearSessions: true`

### 4. Không Validate Session Ownership

**Hiện tại:**
- Có thể gán reservation cho bất kỳ session nào
- Không check session có thuộc request của người tạo không

**Rủi ro:**
- Manager A tạo reservation cho session của request của PC B

**Khuyến nghị:**
```csharp
if (sessions.Any())
{
    var requestIds = sessions.Select(s => s.RequestId).Distinct();
    var requests = await UnitOfWork.RequestRepository.GetByIdsAsync(requestIds);
    
    var isOwner = requests.All(r => r.ProgramCoordinatorId == createdByMember.MemberId);
    var isManager = createdByMember.Role == StaffRole.Manager;
    
    if (!isOwner && !isManager)
        throw new UnauthorizedAccessException("Bạn không có quyền...");
}
```

### 5. Equipment Status Check (Đã Comment)

**Code bị comment:**
```csharp
//var invalidEquipments = await UnitOfWork.EquipmentRepository.GetInvalidEquipmentsAsync(equipmentIds);
```

**Lý do comment:**
- Có thể muốn đặt thiết bị trước dù chưa available
- Equipment Supervisor sẽ xác nhận sau

**Khuyến nghị:**
- Nếu cần check status → uncomment
- Hoặc thêm warning thay vì error

### 6. Race Condition

**Vấn đề:**
- Session có thể bị update status sau khi validate
- Reservation khác có thể tạo/update cùng lúc

**Giải pháp:**
- Dùng transaction isolation level cao hơn
- Hoặc lock sessions/equipments khi validate

### 7. Không Notify Người Tạo

**Hiện tại:**
- Chỉ notify Equipment Supervisors
- Không notify người tạo reservation

**Khuyến nghị:**
- Có thể thêm notification cho người tạo
- Đặc biệt khi Equipment Supervisor update

---

## SO SÁNH CREATE VS UPDATE

| Tiêu chí | Create | Update |
|----------|--------|--------|
| **Bulk operation** | Có (nhiều đơn) | Không (1 đơn) |
| **Ownership check** | Không | Có (chỉ người tạo) |
| **Cho phép khi đã bắt đầu** | N/A | Có (nhưng không đổi thời gian) |
| **Cho phép khi đã kết thúc** | N/A | Không |
| **SessionIds = null** | N/A | Giữ nguyên sessions cũ |
| **IsTemporarilyCancelled** | null (mặc định) | Giữ nguyên hoặc reset |
| **Change tracking** | Không | Có (chi tiết thay đổi) |
| **Notification** | Equipment Supervisors | Equipment Supervisors |
| **Audit log** | 1 log/reservation | 1 log với chi tiết thay đổi |

---

## RESPONSE EXAMPLES

### Request

```http
PUT /api/reservations/456
Authorization: Bearer {token}
Content-Type: application/json

{
  "startAt": "2026-05-10T09:00:00",
  "endAt": "2026-05-10T13:00:00",
  "sessionIds": [123, 125],
  "equipmentReservations": [
    { "equipmentId": 1 },
    { "equipmentId": 3 }
  ]
}
```

### Response Success (200 OK)

```json
{
  "reservationId": 456,
  "createdByMemberId": 10,
  "startAt": "2026-05-10T09:00:00",
  "endAt": "2026-05-10T13:00:00",
  "createdAt": "2026-05-03T14:30:00",
  "isTemporarilyCancelled": null,
  "equipmentReservations": [
    {
      "equipmentReservationId": 789,
      "equipmentId": 1,
      "isTemporarilyCancelled": null
    },
    {
      "equipmentReservationId": 792,
      "equipmentId": 3,
      "isTemporarilyCancelled": null
    }
  ],
  "sessions": [
    {
      "sessionId": 123,
      "sessionNo": 1,
      "reservationId": 456
    },
    {
      "sessionId": 125,
      "sessionNo": 3,
      "reservationId": 456
    }
  ]
}
```

### Response Error - Not Owner (400 Bad Request)

```json
{
  "message": "Bạn không phải là người tạo đơn yêu cầu thiết bị trước này nên không thể cập nhật."
}
```

### Response Error - Already Started (400 Bad Request)

```json
{
  "message": "Đơn yêu cầu thiết bị đã bắt đầu lúc 10/05/2026 08:00. Không thể thay đổi thời gian khi đơn đã bắt đầu."
}
```

### Response Error - No Changes (400 Bad Request)

```json
{
  "message": "Không có thay đổi nào để cập nhật."
}
```

---

## USE CASES

### Use Case 1: Update Trước Khi Bắt Đầu

**Tình huống:**
- Reservation chưa bắt đầu
- Cần đổi thời gian, thiết bị, sessions

**Kết quả:**
- Tất cả thay đổi được áp dụng
- IsTemporarilyCancelled reset về null
- Equipment Supervisors nhận notification

### Use Case 2: Update Sau Khi Bắt Đầu

**Tình huống:**
- Reservation đã bắt đầu
- Cần thêm thiết bị hoặc sessions
- Không đổi thời gian

**Kết quả:**
- Thiết bị/sessions được thêm
- Thời gian giữ nguyên
- IsTemporarilyCancelled của thiết bị cũ giữ nguyên

### Use Case 3: Gỡ Tất Cả Sessions

**Tình huống:**
- Reservation không còn liên quan đến request
- Cần gỡ tất cả sessions

**Kết quả:**
- Truyền sessionIds = []
- Tất cả sessions được gỡ (ReservationId = null)

### Use Case 4: Giữ Nguyên Sessions

**Tình huống:**
- Chỉ muốn đổi thiết bị
- Không muốn động đến sessions

**Kết quả:**
- Không truyền sessionIds (null)
- Sessions giữ nguyên

---

## KHUYẾN NGHỊ CẢI THIỆN

### 1. Fix Notification Outside Transaction

```csharp
await transaction.CommitAsync();

// Gửi notification SAU commit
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
        // ... gửi notification
    }
}
catch (Exception ex)
{
    _logger.LogError(ex, "Failed to send notification for reservation update");
}
```

### 2. Thêm Session Ownership Check

```csharp
if (sessions.Any())
{
    var requestIds = sessions.Select(s => s.RequestId).Distinct();
    var requests = await UnitOfWork.RequestRepository.GetByIdsAsync(requestIds);
    
    var isOwner = requests.All(r => r.ProgramCoordinatorId == createdByMember.MemberId);
    var isManager = createdByMember.Role == StaffRole.Manager;
    
    if (!isOwner && !isManager)
        throw new UnauthorizedAccessException("Bạn không có quyền tạo đơn yêu cầu thiết bị cho request này.");
}
```

### 3. Thêm Flag clearSessions

```csharp
public class ReservationUpdateRequest
{
    public DateTime? StartAt { get; set; }
    public DateTime? EndAt { get; set; }
    public List<long>? SessionIds { get; set; }
    public bool ClearSessions { get; set; } // Rõ ràng hơn
    public List<EquipmentReservationRequest> EquipmentReservations { get; set; }
}

// Logic
if (model.ClearSessions)
{
    newSessionIds = new List<long>();
}
else if (model.SessionIds != null)
{
    newSessionIds = model.SessionIds;
}
else
{
    newSessionIds = oldSessionIds;
}
```

### 4. Soft Delete EquipmentReservations

```csharp
// Thay vì hard delete, mark as deleted
foreach (var er in reservation.EquipmentReservations)
{
    er.IsDeleted = true;
    er.DeletedAt = now;
}

// Thêm mới
foreach (var item in model.EquipmentReservations)
{
    reservation.EquipmentReservations.Add(new EquipmentReservation
    {
        EquipmentId = item.EquipmentId,
        IsTemporarilyCancelled = status,
        CreatedAt = now,
        IsDeleted = false
    });
}
```

### 5. Notify Người Tạo

```csharp
var notifyIds = new HashSet<long>();

// Equipment Supervisors
notifyIds.UnionWith(supervisorIds);

// Người tạo (nếu không phải người update)
if (reservation.CreatedByMemberId != createdByMember.MemberId)
{
    notifyIds.Add(reservation.CreatedByMemberId.Value);
}

await _notificationService.SendPushToMembersAsync(
    memberIds: notifyIds.ToList(),
    type: "RESERVATION",
    title: "Đơn yêu cầu thiết bị đã được cập nhật",
    message: message
);
```

### 6. Thêm Validation Equipment Status

```csharp
// Uncomment code đã comment
var invalidEquipments = await UnitOfWork.EquipmentRepository.GetInvalidEquipmentsAsync(equipmentIds);

if (invalidEquipments.Any())
{
    // Thay vì throw error, trả về warning
    var warnings = invalidEquipments.Select(x => 
        $"{x.EquipmentCode} đang ở trạng thái {GetEquipmentStatusVi(x.Status)}");
    
    // Lưu warnings vào response hoặc log
}
```

---

**Tài liệu được tạo bởi Kiro AI**
**Ngày:** 2026-05-03
