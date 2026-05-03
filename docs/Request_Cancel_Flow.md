# REQUEST CANCEL - LUỒNG XỬ LÝ

## Endpoint: PUT /api/requests/{id}/cancel

---

## VALIDATION & LỖI

### Controller
- Token không hợp lệ (thiếu memberId) → 401 Unauthorized
- Role ≠ Manager hoặc Program Coordinator → 403 Forbidden (Authorize)
- Request không tồn tại → 404 Not Found

### Service (CancelAsync)
- id <= 0 → ArgumentException "Mã yêu cầu không hợp lệ"
- Request không tồn tại → NotFoundException "Không tìm thấy yêu cầu này"
- memberId <= 0 → ArgumentException "Mã thành viên không hợp lệ"
- Status không phải Approved/Assigning/Published → ArgumentException "Chỉ có thể huỷ yêu cầu khi đang ở trạng thái Đã duyệt, Chờ duyệt phân công, Đã công bố"
- Reason null/empty/whitespace → ArgumentException "Lý do hủy là bắt buộc và không được để trống"
- Reason.Length > 255 → ArgumentException "Lý do hủy vượt quá ký tự cho phép (255 ký tự)"
- Member không tồn tại → ArgumentException "Thành viên không tồn tại"
- Không có session nào chưa diễn ra → ArgumentException "Không có buổi nào chưa diễn ra để huỷ"
- Session status không hợp lệ → ArgumentException "{sessionTypeName} thứ {no} không hợp lệ để huỷ"

---

## LUỒNG XỬ LÝ

```
Client → PUT /api/requests/{id}/cancel
Body: { "reason": "Khách hàng yêu cầu hoãn" }
         ↓
Controller:
  - Kiểm tra role = Manager hoặc Program Coordinator
  - Lấy memberId từ token
  - Lấy reason từ body (optional)
         ↓
Service: CancelAsync(id, memberId, reason)
         ↓
1. Validate:
   - id > 0
   - Request tồn tại
   - memberId > 0
   - Status = Approved/Assigning/Published
   - Reason không rỗng và <= 255 ký tự
   - Member tồn tại
         ↓
2. Kiểm tra sessions đã bắt đầu:
   - hasStartedSession = có session Ongoing hoặc Completed?
         ↓
3. Lọc sessions chưa diễn ra:
   - sessionsToCancel = sessions có StartAt > now
   - Nếu không có → throw "Không có buổi nào chưa diễn ra để huỷ"
         ↓
4. Begin Transaction
         ↓
5. Với mỗi session chưa diễn ra:
   a) Bỏ qua nếu đã Cancelled
   b) Validate status (Approved/Assigning/Assigned/AssignmentRejected)
   c) Cancel session: Status = Cancelled
   d) Ghi audit log cho session
   e) Cancel assignments (Pending/Approved):
      - Status = Cancelled
      - Ghi audit log cho từng assignment
   f) Cancel equipment reservations (nếu có):
      - IsTemporarilyCancelled = true
      - Ghi audit log cho từng reservation
   g) Xóa attendances (nếu có):
      - Hard delete tất cả attendance của session
         ↓
6. Cập nhật Request:
   - Nếu hasStartedSession:
     → Status = Completed
   - Nếu không:
     → Status = Cancelled
   - Reason = reason
   - UpdatedAt = now
         ↓
7. SaveChangesAsync() → Lưu request & sessions
         ↓
8. Ghi AuditLog cho Request:
   - Nếu Completed:
     → Action: "COMPLETE_REQUEST"
     → Description: "...đã hoàn thành yêu cầu...do yêu cầu đã bị hủy"
   - Nếu Cancelled:
     → Action: "CANCEL_REQUEST"
     → Description: "...đã hủy yêu cầu...và toàn bộ buổi chưa diễn ra"
         ↓
9. SaveChangesAsync() → Lưu audit log
         ↓
10. Thu thập danh sách người nhận notification:
    - ProgramCoordinator (người tạo)
    - Từ assignments đã bị cancel (chỉ Pending/Approved):
      → Người assign (luôn luôn)
      → Staff members (chỉ khi request Published)
    - Người tạo reservations
    - Tất cả Managers
         ↓
11. Gửi Notification:
    - Gửi SAU KHI commit transaction
    - Nếu fail → log error nhưng không rollback
    - Request đã được cancel thành công
    - Nếu Status = Cancelled:
      → Title: "Yêu cầu đã bị huỷ"
      → Message: "...Toàn bộ các buổi chưa diễn ra, phân công nhân sự và đơn yêu cầu thiết bị liên quan đã được huỷ..."
    - Nếu Status = Completed:
      → Title: "Yêu cầu đã hoàn thành"
      → Message: "...Các buổi còn lại đã được huỷ..."
         ↓
Response: 200 OK với request đã cancel/completed
```

---

## CHI TIẾT XỬ LÝ

### 1. Trạng Thái Cho Phép Cancel

**Request Status:**
- ✅ **Approved** (Đã duyệt)
- ✅ **Assigning** (Chờ duyệt phân công)
- ✅ **Published** (Đã công bố)
- ❌ Pending (dùng Delete thay vì Cancel)
- ❌ Rejected (không cần cancel)
- ❌ Cancelled (đã cancel rồi)
- ❌ Completed (đã hoàn thành)

**Session Status (để cancel):**
- ✅ **Approved** (Đã duyệt)
- ✅ **Assigning** (Chờ duyệt phân công)
- ✅ **Assigned** (Đã phân công)
- ✅ **AssignmentRejected** (Phân công bị từ chối)
- ❌ Pending (không thể có vì request đã approved)
- ❌ Ongoing (đang diễn ra - không cancel)
- ❌ Completed (đã hoàn thành - không cancel)
- ❌ Cancelled (đã cancel rồi - bỏ qua)

### 2. Logic Phân Biệt Cancelled vs Completed

**Completed (Request có session đã bắt đầu):**
```csharp
hasStartedSession = request.Sessions.Any(s =>
    s.Status == SessionStatus.Ongoing ||
    s.Status == SessionStatus.Completed
);

if (hasStartedSession)
    request.Status = Completed;
```

**Cancelled (Tất cả sessions chưa bắt đầu):**
```csharp
else
    request.Status = Cancelled;
```

**Ý nghĩa:**
- **Completed:** Request đã có tác động thực tế (có session diễn ra) → đánh dấu hoàn thành
- **Cancelled:** Request chưa có tác động thực tế → đánh dấu hủy

### 3. Xử Lý Sessions

**Chỉ cancel sessions chưa diễn ra:**
```csharp
var sessionsToCancel = request.Sessions
    .Where(s => s.StartAt > now)
    .ToList();
```

**Sessions đã diễn ra hoặc đang diễn ra:**
- Không thay đổi status
- Giữ nguyên để audit

### 4. Xử Lý Assignments

**Chỉ cancel assignments còn hiệu lực:**
```csharp
if (assignment.Status == AssignmentStatus.Pending ||
    assignment.Status == AssignmentStatus.Approved)
{
    assignment.Status = AssignmentStatus.Cancelled;
}
```

**Không cancel:**
- Rejected (đã bị từ chối)
- Cancelled (đã cancel rồi)

### 5. Xử Lý Equipment Reservations

**Soft cancel:**
```csharp
equipment.IsTemporarilyCancelled = true;
```

**Lý do dùng soft cancel:**
- Giữ lại lịch sử reservation
- Có thể khôi phục nếu cần
- Không ảnh hưởng đến dữ liệu audit

### 6. Xử Lý Attendances

**Hard delete:**
```csharp
var attendances = await UnitOfWork.AttendanceRepository
    .GetBySessionIdAsync(session.SessionId);

if (attendances.Any())
{
    UnitOfWork.AttendanceRepository.DeleteRange(attendances);
}
```

**Lý do hard delete:**
- Attendance chỉ có ý nghĩa khi session diễn ra
- Session bị cancel → attendance không còn giá trị
- Tránh dữ liệu rác

### 7. Audit Log Chi Tiết

**Ghi log cho:**
1. **Mỗi session bị cancel** → "CANCEL_SESSION"
2. **Mỗi assignment bị cancel** → "CANCEL_ASSIGNMENT"
3. **Mỗi reservation bị cancel** → "CANCEL_RESERVATION"
4. **Request bị cancel/completed** → "CANCEL_REQUEST" hoặc "COMPLETE_REQUEST"

**Lợi ích:**
- Tracking đầy đủ mọi thay đổi
- Dễ dàng audit và debug
- Biết chính xác ai làm gì, khi nào

### 8. Notification Phức Tạp

**Gửi cho nhiều đối tượng:**
1. **ProgramCoordinator** (người tạo request)
2. **Người assign** (từ assignments đã bị cancel) - **luôn luôn nhận**
3. **Staff members** (từ assignments đã bị cancel) - **chỉ khi:**
   - Request ban đầu đã **Published** (đã công bố)
4. **Người tạo reservations** (đã tạo đơn yêu cầu thiết bị)
5. **Tất cả Managers** (để biết request bị cancel)

**Logic thông minh:**
```csharp
// Lưu trạng thái ban đầu TRƯỚC KHI cập nhật
var originalRequestStatus = request.Status;

// Lưu danh sách assignments đã được cancel
var cancelledAssignments = new List<Assignment>();

// Khi cancel assignments
foreach (var assignment in session.Assignments)
{
    // Chỉ cancel assignments Pending/Approved
    if (assignment.Status != AssignmentStatus.Pending &&
        assignment.Status != AssignmentStatus.Approved)
        continue;

    // Lưu assignment trước khi cancel
    cancelledAssignments.Add(assignment);
    
    assignment.Status = AssignmentStatus.Cancelled;
}

// Thu thập notification từ cancelledAssignments
foreach (var assignment in cancelledAssignments)
{
    // Luôn thông báo cho người phân công
    if (assignment.AssignedByMemberId.HasValue)
        notifyIds.Add(assignment.AssignedByMemberId.Value);

    // Chỉ thông báo cho staff khi request ban đầu đã published
    if (assignment.StaffMemberId.HasValue &&
        originalRequestStatus == RequestStatus.Published)
    {
        notifyIds.Add(assignment.StaffMemberId.Value);
    }
}
```

**Lý do phải dùng cancelledAssignments:**
- Chỉ cancel assignments có status **Pending** hoặc **Approved**
- Assignments có status **Rejected** hoặc **Cancelled** không bị cancel → không notify
- **cancelledAssignments** chỉ chứa những assignments thực sự bị cancel → chỉ notify những người thực sự tham gia

**Lý do phải lưu originalRequestStatus:**
- Khi đến bước thu thập notification, `request.Status` đã bị update thành **Cancelled** hoặc **Completed**
- Không thể check `request.Status == Published` vì đã bị thay đổi
- Phải lưu trạng thái ban đầu để biết request có đã published hay chưa

**Lý do logic:**
- **AssignedByMemberId:** Người phân công đã tham gia vào workflow → cần biết khi cancel
- **StaffMemberId:** Staff chỉ biết về assignment khi request đã published
  - Nếu chưa published → staff chưa được thông báo → không cần notify khi cancel
  - Nếu đã published → staff đã biết và chuẩn bị → cần notify để họ điều chỉnh lịch
  - Chỉ notify staff từ assignments đã bị cancel (Pending/Approved) → không notify staff từ assignments Rejected

---

## SO SÁNH DELETE VS CANCEL

| Tiêu chí | Delete | Cancel |
|----------|--------|--------|
| **Trạng thái cho phép** | Chỉ Pending | Approved/Assigning/Published |
| **Ownership check** | Có (chỉ người tạo) | Không (Manager + PC) |
| **Reason bắt buộc** | Không | Có (max 255 ký tự) |
| **Xử lý sessions** | Xóa tất cả | Chỉ cancel sessions chưa diễn ra |
| **Xử lý assignments** | Xóa tất cả | Cancel (Pending/Approved) |
| **Xử lý reservations** | Xóa tất cả | Soft cancel (IsTemporarilyCancelled) |
| **Xử lý attendances** | Xóa tất cả | Xóa (của sessions bị cancel) |
| **Request status sau** | Bị xóa | Cancelled hoặc Completed |
| **Audit log** | 1 log (DELETE_REQUEST) | Nhiều logs (session/assignment/reservation/request) |
| **Notification** | Không | Có (nhiều người) |
| **Có thể khôi phục** | Không (hard delete) | Có thể (soft cancel) |
| **Use case** | Request chưa tác động | Request đã có tác động |

---

## VẤN ĐỀ CẦN LƯU Ý

### 1. Logic Completed vs Cancelled

**Vấn đề:**
- Request có thể có status = Completed nhưng không phải tất cả sessions đều completed
- Có thể gây confusion

**Giải thích:**
- Completed ở đây nghĩa là "Request đã có tác động thực tế"
- Một số sessions đã diễn ra → không thể cancel toàn bộ
- Chỉ cancel được sessions chưa diễn ra
- Status = Completed để phân biệt với Cancelled (chưa có tác động gì)

**Khuyến nghị:**
- Có thể đổi tên status thành "PartiallyCompleted" hoặc "PartiallyCancelled"
- Hoặc thêm field mới: `IsCancelled = true` + `Status = Completed`

### 2. Không Kiểm Tra Ownership

**Khác với Delete:**
- Delete: chỉ người tạo mới được xóa
- Cancel: cả Manager và Program Coordinator đều được cancel

**Lý do:**
- Request đã approved → Manager có trách nhiệm quản lý
- Manager cần quyền cancel nếu có vấn đề
- Program Coordinator cũng cần quyền cancel nếu khách hàng yêu cầu

**Rủi ro:**
- Manager có thể cancel request của PC khác
- Cần thêm notification để PC biết

### 3. Hard Delete Attendances

**Lý do:**
- Attendance chỉ có ý nghĩa khi session diễn ra
- Session cancel → attendance không còn giá trị

**Rủi ro:**
- Mất dữ liệu audit về attendance
- Không biết ai đã điểm danh trước khi cancel

**Khuyến nghị:**
- Cân nhắc soft delete: thêm field `IsDeleted` hoặc `IsCancelled`
- Hoặc giữ lại attendance nhưng đánh dấu session bị cancel

### 4. Soft Cancel Reservations

**Lợi ích:**
- Giữ lại lịch sử reservation
- Có thể khôi phục nếu cần
- Không ảnh hưởng equipment availability (vì IsTemporarilyCancelled)

**Lưu ý:**
- Cần có logic để filter reservations khi check availability
- Cần có UI để hiển thị reservations bị cancel tạm thời

### 5. Transaction Phức Tạp

**Bao gồm:**
- Update nhiều sessions
- Update nhiều assignments
- Update nhiều reservations
- Delete nhiều attendances
- Ghi nhiều audit logs
- Update request

**Rủi ro:**
- Transaction lớn → có thể timeout
- Nếu có lỗi ở giữa → rollback toàn bộ

**Khuyến nghị:**
- Cân nhắc tách audit log ra transaction riêng
- Hoặc dùng background job cho notification

### 6. Notification Không Rollback (ĐÚNG DESIGN)

**Logic hiện tại:**
```csharp
await transaction.CommitAsync(); // Commit TRƯỚC

// Gửi notification SAU commit
try
{
    await _notificationService.SendPushToMembersAsync(...);
}
catch (Exception ex)
{
    // Log lỗi nhưng không throw
    _logger.LogError(ex, "Failed to send notification...");
}
```

**Lợi ích:**
- ✅ Nếu notification fail → **KHÔNG rollback** cancel request
- ✅ Request đã được cancel thành công trong DB
- ✅ Chỉ log error để tracking
- ✅ User vẫn nhận response 200 OK

**Lý do design đúng:**
- Cancel request là business logic quan trọng → phải thành công
- Notification chỉ là "nice to have" → không nên block business logic
- Nếu notification fail → có thể retry sau hoặc user tự kiểm tra

**So sánh với design SAI:**
```csharp
// SAI: Gửi notification TRƯỚC commit
await _notificationService.SendPushToMembersAsync(...);
await transaction.CommitAsync();

// Nếu notification fail:
// → Exception throw
// → Catch block rollback
// → Request KHÔNG được cancel (DÙ LOGIC ĐÚNG)
```

### 7. Notification Logic Thông Minh

**Vấn đề 1:** Khi đến bước thu thập notification, các status đã bị cập nhật:
- Session.Status → **Cancelled**
- Assignment.Status → **Cancelled**
- Request.Status → **Cancelled** hoặc **Completed**

**Vấn đề 2:** Không phải tất cả assignments đều bị cancel:
- Chỉ cancel assignments có status **Pending** hoặc **Approved**
- Assignments **Rejected** hoặc **Cancelled** không bị cancel

**Giải pháp:**
1. Lưu trạng thái ban đầu của request
2. Lưu danh sách assignments đã được cancel

```csharp
// 1. Lưu trạng thái ban đầu
var originalRequestStatus = request.Status;

// 2. Lưu danh sách assignments đã được cancel VÀ status ban đầu
var cancelledAssignments = new List<(Assignment assignment, short originalStatus)>();

// 3. Khi cancel assignments
foreach (var assignment in session.Assignments)
{
    if (assignment.Status != AssignmentStatus.Pending &&
        assignment.Status != AssignmentStatus.Approved)
        continue; // Bỏ qua assignments không cancel

    // Lưu assignment VÀ status ban đầu trước khi cancel
    cancelledAssignments.Add((assignment, assignment.Status));
    assignment.Status = AssignmentStatus.Cancelled;
}

// 4. Thu thập notification từ cancelledAssignments
foreach (var (assignment, originalStatus) in cancelledAssignments)
{
    // Luôn notify người phân công
    if (assignment.AssignedByMemberId.HasValue)
        notifyIds.Add(assignment.AssignedByMemberId.Value);

    // Chỉ notify staff khi request đã published VÀ assignment đã approved
    if (assignment.StaffMemberId.HasValue &&
        originalRequestStatus == RequestStatus.Published &&
        originalStatus == AssignmentStatus.Approved)
    {
        notifyIds.Add(assignment.StaffMemberId.Value);
    }
}
```

**Phân biệt người nhận:**

**AssignedByMemberId (Người phân công):**
- ✅ Luôn nhận notification (từ assignments đã bị cancel)
- Lý do: Đã tham gia vào workflow phân công → cần biết khi cancel

**StaffMemberId (Staff được phân công):**
- ✅ Nhận notification khi: Request ban đầu = **Published** VÀ Assignment ban đầu = **Approved**
- ❌ Không nhận khi: Request chưa Published (Approved/Assigning)
- ❌ Không nhận khi: Assignment ban đầu = **Pending** (chưa được duyệt)
- ❌ Không nhận khi: Assignment ban đầu = Rejected (không bị cancel)
- Lý do: 
  - Staff chỉ biết về assignment sau khi request published
  - Chỉ notify staff từ assignments **Approved** (đã được duyệt chính thức)
  - Không notify staff từ assignments **Pending** (chưa được duyệt, chưa chắc tham gia)
  - Không notify staff từ assignments Rejected (họ đã không tham gia)

**Ví dụ:**

**Scenario 1: Request Approved, Assignment Approved**
```
Request ban đầu: Approved (chưa Published)
Assignment ban đầu: Approved
→ Assignment bị cancel
→ Chỉ notify AssignedByMemberId
→ Không notify StaffMemberId (chưa published)
```

**Scenario 2: Request Published, Assignment Approved**
```
Request ban đầu: Published
Assignment ban đầu: Approved
→ Assignment bị cancel
→ Notify cả AssignedByMemberId và StaffMemberId
```

**Scenario 3: Request Published, Assignment Pending**
```
Request ban đầu: Published
Assignment ban đầu: Pending (chưa duyệt)
→ Assignment bị cancel
→ Chỉ notify AssignedByMemberId
→ Không notify StaffMemberId (chưa được duyệt chính thức)
```

**Scenario 4: Request Published, Assignment Rejected**
```
Request ban đầu: Published
Assignment ban đầu: Rejected
→ Assignment KHÔNG bị cancel
→ Không notify ai (assignment không trong cancelledAssignments)
```

**Lợi ích:**
- Chỉ notify những người thực sự tham gia và đã được duyệt (assignments Approved)
- Không notify staff từ assignments Pending (chưa được duyệt chính thức)
- Không notify staff từ assignments Rejected (không tham gia)
- Tránh spam notification cho staff khi họ chưa biết về assignment hoặc chưa được duyệt
- Logic đúng dù status đã bị update

### 8. Không Validate Reason Format

**Hiện tại:**
- Chỉ check null/empty và length <= 255
- Không validate nội dung

**Khuyến nghị:**
- Có thể thêm validation cho special characters
- Hoặc sanitize input để tránh XSS

---

## RESPONSE EXAMPLES

### Request

```http
PUT /api/requests/123/cancel
Authorization: Bearer {token}
Content-Type: application/json

{
  "reason": "Khách hàng yêu cầu hoãn do lý do cá nhân"
}
```

### Response Success - Cancelled (200 OK)

```json
{
  "requestId": 123,
  "requestCode": "S-JAVA01-123456",
  "status": 6,
  "reason": "Khách hàng yêu cầu hoãn do lý do cá nhân",
  "updatedAt": "2026-05-03T14:30:00",
  "sessions": [
    {
      "sessionId": 456,
      "sessionNo": 1,
      "status": 6,
      "startAt": "2026-05-10T08:00:00",
      "assignments": [
        {
          "assignmentId": 789,
          "status": 4
        }
      ]
    },
    {
      "sessionId": 457,
      "sessionNo": 2,
      "status": 6,
      "startAt": "2026-05-12T08:00:00"
    }
  ]
}
```

### Response Success - Completed (200 OK)

```json
{
  "requestId": 123,
  "requestCode": "S-JAVA01-123456",
  "status": 5,
  "reason": "Khách hàng yêu cầu hoãn do lý do cá nhân",
  "updatedAt": "2026-05-03T14:30:00",
  "sessions": [
    {
      "sessionId": 456,
      "sessionNo": 1,
      "status": 5,
      "startAt": "2026-05-08T08:00:00"
    },
    {
      "sessionId": 457,
      "sessionNo": 2,
      "status": 6,
      "startAt": "2026-05-12T08:00:00"
    }
  ]
}
```

### Response Error - Status Invalid (400 Bad Request)

```json
{
  "message": "Chỉ có thể huỷ yêu cầu khi đang ở trạng thái Đã duyệt, Chờ duyệt phân công, Đã công bố."
}
```

### Response Error - No Future Sessions (400 Bad Request)

```json
{
  "message": "Không có buổi nào chưa diễn ra để huỷ."
}
```

### Response Error - Reason Empty (400 Bad Request)

```json
{
  "message": "Lý do hủy là bắt buộc và không được để trống"
}
```

---

## USE CASES

### Use Case 1: Cancel Request Chưa Bắt Đầu

**Tình huống:**
- Request đã approved
- Tất cả sessions chưa diễn ra
- Khách hàng yêu cầu hủy

**Kết quả:**
- Request.Status = Cancelled
- Tất cả sessions.Status = Cancelled
- Tất cả assignments.Status = Cancelled
- Reservations.IsTemporarilyCancelled = true
- Attendances bị xóa (nếu có)

### Use Case 2: Cancel Request Đã Bắt Đầu

**Tình huống:**
- Request đã approved
- Một số sessions đã completed/ongoing
- Một số sessions chưa diễn ra
- Cần cancel các sessions còn lại

**Kết quả:**
- Request.Status = Completed (vì đã có session diễn ra)
- Sessions chưa diễn ra: Status = Cancelled
- Sessions đã diễn ra: giữ nguyên status
- Chỉ cancel assignments/reservations của sessions chưa diễn ra

### Use Case 3: Manager Cancel Request Của PC Khác

**Tình huống:**
- PC A tạo request
- Manager B cancel request

**Kết quả:**
- Request bị cancel thành công
- PC A nhận notification
- Manager B cũng nhận notification (vì trong danh sách Managers)

---

## KHUYẾN NGHỊ CẢI THIỆN

### 1. Thêm Confirmation Step

```csharp
public class RequestCancelRequest
{
    public string? Reason { get; set; }
    public bool IsConfirmed { get; set; }
}
```

**Bước 1:** Client gửi `isConfirmed = false` → Server trả về danh sách sessions sẽ bị cancel
**Bước 2:** Client gửi `isConfirmed = true` → Server thực hiện cancel

### 2. Thêm Ownership Check (Optional)

```csharp
// Chỉ cho phép người tạo hoặc Manager cancel
if (request.ProgramCoordinatorId != memberId && memberRole != StaffRole.Manager)
    throw new UnauthorizedAccessException("Bạn không có quyền hủy yêu cầu này.");
```

### 3. Soft Delete Attendances

```csharp
foreach (var attendance in attendances)
{
    attendance.IsCancelled = true;
}
```

### 4. Tách Audit Log Ra Transaction Riêng

```csharp
await transaction.CommitAsync();

// Ghi audit log sau khi commit (không rollback nếu fail)
try
{
    await WriteAuditLogsAsync(...);
}
catch (Exception ex)
{
    _logger.LogError(ex, "Failed to write audit logs");
}
```

### 5. Background Job Cho Notification

**Hiện tại đã tốt:**
```csharp
await transaction.CommitAsync();

try
{
    await _notificationService.SendPushToMembersAsync(...);
}
catch (Exception ex)
{
    _logger.LogError(ex, "Failed to send notification");
}
```

**Cải thiện thêm (optional):**
```csharp
await transaction.CommitAsync();

// Queue notification job để retry nếu fail
await _backgroundJobService.EnqueueAsync(
    new SendCancelNotificationJob(requestId, notifyIds)
);
```

**Lợi ích:**
- Tự động retry nếu notification fail
- Không block response
- Đảm bảo notification được gửi

### 6. Thêm Field PartiallyCancelled

```csharp
public class Request
{
    public bool IsPartiallyCancelled { get; set; }
}

// Trong CancelAsync
if (hasStartedSession)
{
    request.Status = RequestStatus.Completed;
    request.IsPartiallyCancelled = true;
}
```

---

**Tài liệu được tạo bởi Kiro AI**
**Ngày:** 2026-05-03
