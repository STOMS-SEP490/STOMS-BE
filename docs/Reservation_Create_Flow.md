# RESERVATION CREATE - LUỒNG XỬ LÝ

## Endpoint: POST /api/reservations

---

## VALIDATION & LỖI

### Controller
- Token không hợp lệ (thiếu userId) → 401 Unauthorized
- Role ≠ Manager → 403 Forbidden (Authorize Roles = "1")

### Service (CreateAsync)
- Danh sách null hoặc rỗng → ArgumentException "Danh sách đơn yêu cầu thiết bị không hợp lệ"
- StartAt/EndAt sai định dạng → ArgumentException "Giờ đặt/trả sai định dạng"
- StartAt/EndAt null → ArgumentException "Giờ đặt/trả không được để trống"
- StartAt < now → ArgumentException "Giờ đặt phải >= hiện tại"
- EndAt <= StartAt → ArgumentException "Giờ trả phải > giờ đặt"
- Không có thiết bị → ArgumentException "Phải có ít nhất 1 thiết bị"
- Thiết bị trùng trong đơn → ArgumentException "Thiết bị trùng trong đơn"
- Session không tồn tại → ArgumentException "Các mã phiên sau không tồn tại"
- Session đã có reservation → ArgumentException "Các phiên đã có đơn"
- Session status không hợp lệ → ArgumentException "Chỉ cho phép đặt thiết bị với các buổi ở trạng thái hợp lệ"
- Session trùng giữa các đơn → ArgumentException "Mã phiên bị trùng giữa các đơn yêu cầu thiết bị"
- Thiết bị trùng giữa các đơn → ArgumentException "Bất cập nội bộ giữa các đơn yêu cầu thiết bị"
- Member không tồn tại → ArgumentException "Người tạo đơn yêu cầu thiết bị không tồn tại"
- Thiết bị không tồn tại → ArgumentException "Thiết bị không tồn tại"
- Trùng với borrowing → ArgumentException "Bị trùng thiết bị đang mượn"
- Trùng với reservation khác → ArgumentException "Bị trùng đơn yêu cầu"

---

## LUỒNG XỬ LÝ

```
Client → POST /api/reservations
Body: {
  "reservations": [
    {
      "startAt": "2026-05-10T08:00:00",
      "endAt": "2026-05-10T12:00:00",
      "sessionIds": [123, 124],
      "equipmentReservations": [
        { "equipmentId": 1 },
        { "equipmentId": 2 }
      ]
    }
  ]
}
         ↓
Controller:
  - Kiểm tra role = Manager
  - Lấy userId từ token
         ↓
Service: CreateAsync(model, userId)
         ↓
1. Validate danh sách không null/rỗng
         ↓
2. Validate từng đơn trong danh sách:
   - Parse StartAt/EndAt từ string (nếu có)
   - StartAt/EndAt không null
   - StartAt >= now
   - EndAt > StartAt
   - Có ít nhất 1 thiết bị
   - Không có thiết bị trùng trong đơn
         ↓
3. Thu thập tất cả EquipmentIds và SessionIds
         ↓
4. Validate Sessions (nếu có):
   - Sessions tồn tại
   - Sessions chưa có reservation
   - Sessions ở trạng thái hợp lệ (Approved/Assigning/AssignmentRejected/Assigned)
   - Sessions không trùng giữa các đơn
         ↓
5. Validate thiết bị không trùng giữa các đơn:
   - Kiểm tra overlap thời gian giữa các đơn
   - Nếu cùng thiết bị → thời gian không được chồng lấn
         ↓
6. Check Member tồn tại (userId)
         ↓
7. Check tất cả Equipment tồn tại
         ↓
8. Check Borrowing Conflicts:
   - Với từng đơn, kiểm tra thiết bị có đang được mượn không
   - Thời gian mượn có overlap với thời gian đặt không
         ↓
9. Check Reservation Conflicts:
   - Với từng đơn, kiểm tra thiết bị có đơn khác không
   - Thời gian đơn khác có overlap với thời gian đặt không
   - Chỉ check đơn active (IsTemporarilyCancelled != true)
         ↓
10. Begin Transaction
         ↓
11. Tạo Reservations:
    - Với mỗi đơn trong danh sách:
      → Tạo Reservation entity
      → Thêm EquipmentReservations (IsTemporarilyCancelled = null)
      → Add vào DB
         ↓
12. SaveChangesAsync() → Lưu reservations
         ↓
13. Gán Sessions cho Reservations:
    - Với mỗi reservation vừa tạo:
      → Tìm sessions tương ứng
      → Gán session.ReservationId = reservation.ReservationId
         ↓
14. Ghi AuditLog cho từng Reservation:
    - Action: "CREATE_RESERVATION"
    - Description: Thông tin reservation, thiết bị, sessions
         ↓
15. SaveChangesAsync() → Lưu sessions & audit logs
         ↓
16. Commit Transaction
         ↓
17. Gửi Notification (SAU KHI commit):
    - Gửi cho tất cả Equipment Supervisors
    - Với mỗi reservation:
      → Nếu có sessions: "Đơn yêu cầu thiết bị (Yêu cầu: {requestCode} - {sessionInfo}) vừa được tạo..."
      → Nếu không có sessions: "Đơn {reservationId} ({startAt}) vừa được tạo..."
    - Nếu notification fail → không rollback (đã commit)
         ↓
18. Lấy lại reservations với details
         ↓
Response: 200 OK với danh sách reservations đã tạo
```

---

## CHI TIẾT XỬ LÝ

### 1. Bulk Create

**Đặc điểm:**
- Tạo nhiều đơn yêu cầu thiết bị cùng lúc
- Mỗi đơn có thể có nhiều thiết bị
- Mỗi đơn có thể gán cho nhiều sessions

**Lợi ích:**
- Giảm số lần gọi API
- Đảm bảo tính nhất quán (tất cả thành công hoặc tất cả fail)
- Validate cross-reservation conflicts

### 2. Session Status Hợp Lệ

**Chỉ cho phép đặt thiết bị khi session ở trạng thái:**
- Approved (2): Đã duyệt
- Assigning (4): Đang phân công
- AssignmentRejected (5): Phân công bị từ chối
- Assigned (6): Đã phân công

**Không cho phép:**
- Pending (1): Chưa duyệt
- Rejected (3): Bị từ chối
- Cancelled (7): Đã hủy
- Ongoing (8): Đang diễn ra
- Completed (9): Đã hoàn thành

**Lý do:**
- Session phải được approve trước khi đặt thiết bị
- Session đang diễn ra hoặc đã hoàn thành không cần đặt thiết bị

### 3. Validate Cross-Reservation Conflicts

**Vấn đề:**
- Cùng 1 thiết bị được đặt trong nhiều đơn
- Thời gian có thể overlap

**Giải pháp:**
```csharp
// Thu thập tất cả (index, equipmentId, start, end)
var temp = new List<(int Index, long EquipmentId, DateTime Start, DateTime End)>();

// Group theo equipmentId
var group = temp.GroupBy(x => x.EquipmentId);

// Với mỗi equipment, sort theo thời gian và check overlap
foreach (var g in group)
{
    var sorted = g.OrderBy(x => x.Start).ToList();
    
    for (int i = 0; i < sorted.Count - 1; i++)
    {
        if (sorted[i].End > sorted[i + 1].Start)
        {
            throw new ArgumentException(
                $"Bất cập nội bộ giữa các đơn yêu cầu thiết bị thứ {sorted[i].Index} và {sorted[i + 1].Index}");
        }
    }
}
```

**Ví dụ:**
```
Đơn 1: Equipment 5, 08:00 - 10:00
Đơn 2: Equipment 5, 09:00 - 11:00
→ Lỗi: Overlap (10:00 > 09:00)

Đơn 1: Equipment 5, 08:00 - 10:00
Đơn 2: Equipment 5, 10:00 - 12:00
→ OK: Không overlap (10:00 = 10:00)
```

### 4. Borrowing Conflicts

**Check:**
- Equipment đang được mượn (Status = Borrowed)
- Thời gian mượn overlap với thời gian đặt

**Logic:**
```csharp
borrowing.CheckinAt < reservation.EndAt &&
borrowing.ReturnedDueDate > reservation.StartAt
```

**Ví dụ:**
```
Borrowing: 08:00 - 12:00
Reservation: 10:00 - 14:00
→ Conflict (12:00 > 10:00 && 08:00 < 14:00)

Borrowing: 08:00 - 10:00
Reservation: 10:00 - 12:00
→ OK (10:00 = 10:00, không overlap)
```

### 5. Reservation Conflicts

**Check:**
- Equipment đã có đơn khác
- Đơn khác chưa bị cancel tạm thời (IsTemporarilyCancelled != true)
- Thời gian overlap

**Logic:**
```csharp
reservation.StartAt < newReservation.EndAt &&
reservation.EndAt > newReservation.StartAt &&
equipmentReservation.IsTemporarilyCancelled != true
```

**Lưu ý:**
- Chỉ check đơn active (IsTemporarilyCancelled != true)
- Đơn bị cancel tạm thời không tính là conflict

### 6. IsTemporarilyCancelled

**Giá trị:**
- null: Chưa xác nhận (mới tạo)
- true: Không đáp ứng được (Equipment Supervisor cancel)
- false: Đã xác nhận đáp ứng (Equipment Supervisor confirm)

**Khi tạo:**
- Mặc định = null (chờ Equipment Supervisor xác nhận)

### 7. Session Linking

**Logic:**
- Mỗi reservation có thể gán cho nhiều sessions
- Mỗi session chỉ có thể có 1 reservation
- Session.ReservationId = reservation.ReservationId

**Lợi ích:**
- Biết session nào cần thiết bị gì
- Dễ dàng tracking và quản lý

### 8. Audit Log Chi Tiết

**Ghi log cho từng reservation:**
- Action: "CREATE_RESERVATION"
- Description: 
  - Người tạo
  - ReservationId
  - Thời gian (StartAt - EndAt)
  - Danh sách EquipmentIds
  - Danh sách SessionIds (nếu có)

**Lợi ích:**
- Tracking đầy đủ mọi thay đổi
- Dễ dàng audit và debug

### 9. Notification Logic

**Gửi cho:**
- Tất cả Equipment Supervisors

**Nội dung:**
- Nếu có sessions: "Đơn yêu cầu thiết bị (Yêu cầu: {requestCode} - Buổi {sessionNo}) vừa được tạo..."
- Nếu không có sessions: "Đơn {reservationId} ({startAt}) vừa được tạo..."

**Mục đích:**
- Equipment Supervisor kiểm tra thiết bị
- Xác nhận khả năng đáp ứng (confirm hoặc cancel)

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
- Reservation KHÔNG được tạo (dù logic đúng)

**Giải pháp:**
```csharp
// Commit TRƯỚC
await transaction.CommitAsync();

// Gửi notification SAU commit
try
{
    foreach (var pair in pairsNotify)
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

**Lợi ích:**
- Reservation được tạo thành công
- Notification fail không ảnh hưởng business logic
- Có thể retry notification sau

### 2. Bulk Notification

**Hiện tại:**
- Gửi notification riêng cho từng reservation
- Có thể gửi nhiều notification cho cùng 1 người

**Cải thiện:**
```csharp
// Gộp tất cả reservations vào 1 notification
var allSessionInfo = pairsNotify
    .SelectMany(p => p.sessionList)
    .Select(s => $"Buổi {s.SessionNo}")
    .Distinct();

await _notificationService.SendPushToMembersAsync(
    memberIds: supervisorIds,
    type: "RESERVATION",
    title: "Có đơn yêu cầu thiết bị mới",
    message: $"{model.Count} đơn yêu cầu thiết bị vừa được tạo ({string.Join(", ", allSessionInfo)}). Vui lòng kiểm tra..."
);
```

### 3. Equipment Status Check (Đã Comment)

**Code bị comment:**
```csharp
//var invalidEquipments = await UnitOfWork.EquipmentRepository.GetInvalidEquipmentsAsync(equipmentIds);
//if (invalidEquipments.Any())
//{
//    throw new ArgumentException($"Thiết bị sau không khả dụng: {message}");
//}
```

**Lý do comment:**
- Có thể muốn đặt thiết bị trước dù chưa available
- Equipment Supervisor sẽ xác nhận sau

**Khuyến nghị:**
- Nếu cần check status → uncomment
- Hoặc thêm warning thay vì error

### 4. DateTime Parsing

**Hỗ trợ 2 cách:**
1. Truyền DateTime trực tiếp: `startAt: "2026-05-10T08:00:00"`
2. Truyền string: `startAtInput: "10/05/2026 08:00"`

**Logic:**
```csharp
if (!string.IsNullOrWhiteSpace(item.StartAtInput))
{
    if (!TryParseReservationDateTime(item.StartAtInput.Trim(), out var startDt))
        errors.Add($"Giờ đặt sai định dạng.");
    else
        item.StartAt = startDt;
}
else if (!item.StartAt.HasValue)
    errors.Add($"Giờ đặt không được để trống");
```

**Lợi ích:**
- Linh hoạt cho client
- Hỗ trợ nhiều định dạng

### 5. Transaction Lớn

**Bao gồm:**
- Tạo nhiều reservations
- Tạo nhiều equipment reservations
- Update nhiều sessions
- Ghi nhiều audit logs
- Gửi nhiều notifications

**Rủi ro:**
- Transaction lớn → có thể timeout
- Nếu có lỗi ở giữa → rollback toàn bộ

**Khuyến nghị:**
- Giới hạn số lượng reservations trong 1 request (max 10-20)
- Hoặc tách audit log ra transaction riêng

### 6. Session Validation

**Vấn đề:**
- Session có thể bị update status sau khi validate
- Race condition nếu có request khác update session

**Giải pháp:**
- Dùng transaction isolation level cao hơn
- Hoặc lock sessions khi validate

### 7. Không Validate Ownership

**Hiện tại:**
- Bất kỳ Manager nào cũng có thể tạo reservation cho bất kỳ session nào

**Rủi ro:**
- Manager A có thể tạo reservation cho request của PC B

**Khuyến nghị:**
- Thêm check: chỉ PC của request hoặc Manager mới được tạo reservation
- Hoặc thêm notification cho PC khi có reservation mới

---

## SO SÁNH CREATE VS UPDATE

| Tiêu chí | Create | Update |
|----------|--------|--------|
| **Bulk operation** | Có (nhiều đơn) | Không (1 đơn) |
| **Session linking** | Có | Có (có thể thay đổi) |
| **Ownership check** | Không | Có (chỉ người tạo) |
| **Thay đổi thời gian** | N/A | Chỉ khi chưa bắt đầu |
| **IsTemporarilyCancelled** | null (mặc định) | Giữ nguyên nếu không đổi thời gian |
| **Notification** | Equipment Supervisors | Equipment Supervisors |
| **Audit log** | 1 log/reservation | 1 log với chi tiết thay đổi |

---

## RESPONSE EXAMPLES

### Request

```http
POST /api/reservations
Authorization: Bearer {token}
Content-Type: application/json

{
  "reservations": [
    {
      "startAt": "2026-05-10T08:00:00",
      "endAt": "2026-05-10T12:00:00",
      "sessionIds": [123, 124],
      "equipmentReservations": [
        { "equipmentId": 1 },
        { "equipmentId": 2 }
      ]
    },
    {
      "startAt": "2026-05-12T08:00:00",
      "endAt": "2026-05-12T12:00:00",
      "sessionIds": [125],
      "equipmentReservations": [
        { "equipmentId": 3 }
      ]
    }
  ]
}
```

### Response Success (200 OK)

```json
[
  {
    "reservationId": 456,
    "createdByMemberId": 10,
    "startAt": "2026-05-10T08:00:00",
    "endAt": "2026-05-10T12:00:00",
    "createdAt": "2026-05-03T14:30:00",
    "isTemporarilyCancelled": null,
    "equipmentReservations": [
      {
        "equipmentReservationId": 789,
        "equipmentId": 1,
        "isTemporarilyCancelled": null
      },
      {
        "equipmentReservationId": 790,
        "equipmentId": 2,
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
        "sessionId": 124,
        "sessionNo": 2,
        "reservationId": 456
      }
    ]
  },
  {
    "reservationId": 457,
    "createdByMemberId": 10,
    "startAt": "2026-05-12T08:00:00",
    "endAt": "2026-05-12T12:00:00",
    "createdAt": "2026-05-03T14:30:00",
    "isTemporarilyCancelled": null,
    "equipmentReservations": [
      {
        "equipmentReservationId": 791,
        "equipmentId": 3,
        "isTemporarilyCancelled": null
      }
    ],
    "sessions": [
      {
        "sessionId": 125,
        "sessionNo": 3,
        "reservationId": 457
      }
    ]
  }
]
```

### Response Error - Validation (400 Bad Request)

```json
{
  "message": "Đơn yêu cầu thiết bị thứ 1: Giờ trả phải > giờ đặt (2026-05-10T08:00:00 -> 2026-05-10T07:00:00); Đơn yêu cầu thiết bị thứ 2: Thiết bị trùng trong đơn: 1, 2"
}
```

### Response Error - Session Conflict (400 Bad Request)

```json
{
  "message": "Mã phiên 123 đã được gán cho đơn yêu cầu thiết bị có mã là 450"
}
```

### Response Error - Equipment Conflict (400 Bad Request)

```json
{
  "message": "Đơn yêu cầu thiết bị (10/05/2026 08:00 - 10/05/2026 12:00) bị trùng đơn yêu cầu: EQ001 - Máy chiếu, Mã đơn yêu cầu thiết bị 450 (10/05/2026 09:00-10/05/2026 13:00)"
}
```

---

## USE CASES

### Use Case 1: Tạo Đơn Cho Sessions

**Tình huống:**
- Request đã được approve
- Cần đặt thiết bị cho các sessions
- Manager tạo reservation và gán cho sessions

**Kết quả:**
- Reservations được tạo
- Sessions được gán ReservationId
- Equipment Supervisors nhận notification

### Use Case 2: Tạo Đơn Không Có Sessions

**Tình huống:**
- Cần đặt thiết bị cho mục đích khác (không liên quan request)
- Manager tạo reservation không gán sessions

**Kết quả:**
- Reservations được tạo
- Không có sessions nào được gán
- Equipment Supervisors nhận notification

### Use Case 3: Tạo Nhiều Đơn Cùng Lúc

**Tình huống:**
- Request có nhiều sessions
- Mỗi session cần thiết bị khác nhau
- Manager tạo nhiều reservations trong 1 request

**Kết quả:**
- Tất cả reservations được tạo
- Mỗi session được gán reservation tương ứng
- Validate cross-reservation conflicts

---

## KHUYẾN NGHỊ CẢI THIỆN

### 1. Fix Notification Outside Transaction

```csharp
await transaction.CommitAsync();

// Gửi notification SAU commit
try
{
    if (supervisorIds.Any())
    {
        foreach (var pair in pairsNotify)
        {
            // ... gửi notification
        }
    }
}
catch (Exception ex)
{
    _logger.LogError(ex, "Failed to send notification for reservations");
}
```

### 2. Gộp Notifications

```csharp
// Thay vì gửi từng reservation, gộp lại
var totalReservations = createdReservations.Count;
var allSessions = sessions.Select(s => $"Buổi {s.SessionNo}").Distinct();

await _notificationService.SendPushToMembersAsync(
    memberIds: supervisorIds,
    type: "RESERVATION",
    title: "Có đơn yêu cầu thiết bị mới",
    message: $"{totalReservations} đơn yêu cầu thiết bị vừa được tạo ({string.Join(", ", allSessions)}). Vui lòng kiểm tra..."
);
```

### 3. Thêm Ownership Check

```csharp
// Chỉ PC của request hoặc Manager mới được tạo reservation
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

### 4. Giới Hạn Bulk Size

```csharp
if (model.Count > 20)
    throw new ArgumentException("Chỉ cho phép tạo tối đa 20 đơn yêu cầu thiết bị trong 1 lần.");
```

### 5. Thêm Validation Equipment Status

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

### 6. Background Job Cho Notification

```csharp
await transaction.CommitAsync();

// Queue notification job
await _backgroundJobService.EnqueueAsync(
    new SendReservationNotificationJob(
        reservationIds: createdReservations.Select(r => r.ReservationId).ToList(),
        supervisorIds: supervisorIds
    )
);
```

---

**Tài liệu được tạo bởi Kiro AI**
**Ngày:** 2026-05-03
