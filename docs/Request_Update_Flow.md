# REQUEST UPDATE - LUỒNG XỬ LÝ

## Endpoint: PUT /api/requests/{id}

---

## VALIDATION & LỖI

### Controller
- Token không hợp lệ → 401 Unauthorized
- Role ≠ Manager hoặc Program Coordinator → 403 Forbidden
- Id <= 0 → 400 Bad Request "Id yêu cầu không hợp lệ"
- Request không tồn tại → 404 Not Found "Không tìm thấy yêu cầu"
- Không phải người tạo → 403 Forbidden "Bạn không có quyền sửa yêu cầu của người khác"
- ArgumentException từ service → 400 Bad Request
- ResourceNotFoundException từ service → 404 Not Found

### Service (UpdateAsync)
- id <= 0 → ArgumentException "Id yêu cầu không hợp lệ"
- Request không tồn tại → Return null (Controller trả 404)
- Status không phải Pending/Rejected → ArgumentException "Chỉ có thể chỉnh sửa yêu cầu đang ở trạng thái Chờ duyệt hoặc Từ chối"
- Tất cả validation từ ValidateRequestBusinessRulesForCreateOrUpdateAsync (giống Create)

---

## LUỒNG XỬ LÝ

```
Client → PUT /api/requests/{id}
Body: { RequestUpdateRequest }
         ↓
Controller:
  - Kiểm tra role = Manager hoặc Program Coordinator
  - Lấy memberId từ token
  - Kiểm tra id > 0
  - Lấy request hiện tại
  - Kiểm tra ownership (ProgramCoordinatorId == memberId)
         ↓
Service: UpdateAsync(id, model)
         ↓
1. Validate:
   - id > 0
   - Request tồn tại
   - Status = Pending hoặc Rejected
         ↓
2. Validate Business Rules:
   - Gọi ValidateRequestBusinessRulesForCreateOrUpdateAsync(model)
   - Giống hệt validation khi Create
         ↓
3. Cập nhật các trường Request:
   - ProgramCoordinatorId
   - SubjectId/CourseId/EventId
   - StartDate, IsContinuous
   - RequestName, CustomerName, Note
   - SessionsRequired = model.Sessions.Count
   - Status = Pending (reset về Pending)
   - ApprovedAt = null
   - ApprovedByMemberId = null
   - UpdatedAt = now
   - Note: KHÔNG đổi RequestCode
         ↓
4. Begin Transaction
         ↓
5. Xóa tất cả Sessions cũ và related entities:
   a) Với mỗi session cũ:
      - Xóa TeamSessions
      - Xóa Assignments
      - Xóa Attendances
      - Xóa Contracts
      - Xóa TaskReports
      - Xóa Session
         ↓
6. Tạo Sessions mới:
   - Duyệt qua model.Sessions
   - Tạo Session mới với:
     → Status = Pending
     → TeachersRequired, TasRequired
     → SubjectSessionId/EventSessionId
     → Location, IsOnline
     → StartAt, EndAt, Notes
         ↓
7. Update Request:
   - UnitOfWork.RequestRepository.Update(entity)
         ↓
8. SaveChangesAsync() → Lưu request & sessions
         ↓
9. Ghi AuditLog:
   - Action: "UPDATE_REQUEST"
   - Description: "Program Coordinator {name} đã cập nhật request {code}. Đã cập nhật {count} buổi. Request được reset về Pending để duyệt lại."
         ↓
10. SaveChangesAsync() → Lưu audit log
         ↓
11. Commit Transaction
         ↓
12. Gửi Notification:
    - Gửi SAU KHI commit transaction
    - Nếu fail → log error nhưng không rollback
    - Gửi cho tất cả Managers
    - Title: "Yêu cầu cần duyệt lại"
    - Message: "Yêu cầu {code} đã được cập nhật và cần được duyệt lại"
         ↓
13. Lấy request đầy đủ:
    - GetByIdAsync(id, includeDetails: true)
         ↓
Response: 200 OK với request đã update
```

---

## CHI TIẾT XỬ LÝ

### 1. Trạng Thái Cho Phép Update

**Request Status:**
- ✅ **Pending** (Chờ duyệt)
- ✅ **Rejected** (Bị từ chối)
- ❌ Approved (đã duyệt - không cho sửa)
- ❌ Assigning (đang phân công - không cho sửa)
- ❌ Published (đã công bố - không cho sửa)
- ❌ Cancelled (đã hủy - không cho sửa)
- ❌ Completed (đã hoàn thành - không cho sửa)

**Lý do:**
- Pending/Rejected: Chưa có tác động thực tế → có thể sửa
- Approved trở đi: Đã có tác động (assignments, reservations, etc.) → không cho sửa để tránh conflict

### 2. Ownership Check (Ở Controller)

**Logic:**
```csharp
var existing = await _service.GetByIdAsync(id, includeDetails: false);

if (existing.ProgramCoordinatorId != memberId)
    return StatusCode(403, "Bạn không có quyền sửa yêu cầu của người khác.");
```

**Lý do:**
- Chỉ người tạo mới được sửa
- Manager không thể sửa request của PC khác
- Đảm bảo data ownership

### 3. Reset Status Về Pending

**Logic:**
```csharp
entity.Status = RequestStatus.Pending;
entity.ApprovedAt = null;
entity.ApprovedByMemberId = null;
```

**Lý do:**
- Request đã sửa → cần duyệt lại
- Xóa thông tin approval cũ
- Manager sẽ nhận notification để duyệt lại

### 4. Không Đổi RequestCode

**Logic:**
```csharp
// Không update RequestCode
// entity.RequestCode = ... (KHÔNG CÓ)
```

**Lý do:**
- RequestCode là unique identifier
- Đã được reference trong audit logs, notifications
- Giữ nguyên để tracking

### 5. Xóa Toàn Bộ Sessions Cũ (Cascade Delete)

**Thứ tự xóa:**
1. TeamSessions
2. Assignments
3. Attendances
4. Contracts
5. TaskReports
6. Sessions

**Lý do:**
- Hard delete để tránh dữ liệu rác
- Request Pending/Rejected chưa có tác động thực tế
- Tạo lại sessions mới từ đầu

**Lưu ý:**
- Chỉ xóa được vì request đang Pending/Rejected
- Nếu request đã Approved → không cho update → không xóa được

### 6. Tạo Sessions Mới

**Logic:**
```csharp
foreach (var s in model.Sessions)
{
    entity.Sessions.Add(new Session
    {
        Status = SessionStatus.Pending,
        // ... other fields
    });
}
```

**Lý do:**
- Tạo mới hoàn toàn thay vì update
- Đơn giản hơn, tránh conflict
- Sessions mới với status Pending

### 7. Validation Giống Create

**Sử dụng:**
```csharp
await ValidateRequestBusinessRulesForCreateOrUpdateAsync(model);
```

**Bao gồm:**
- Validate Subject/Course/Event
- Validate Sessions (số lượng, duration, SubjectSessionId/EventSessionId)
- Validate RequestName, CustomerName
- Validate StartDate không quá khứ
- Tất cả validation giống Create

### 8. Audit Log

**Thông tin ghi:**
- UserId: userId của Program Coordinator
- EntityType: Request
- Action: "UPDATE_REQUEST"
- Description: "Program Coordinator {name} đã cập nhật request {code}. Đã cập nhật {count} buổi. Request được reset về Pending để duyệt lại."
- EntityId: RequestId

### 9. Notification

**Gửi cho:**
- Tất cả Managers

**Không gửi cho:**
- Program Coordinator (người update)
- Staff (chưa có assignments)

**Timing:**
- Gửi SAU KHI commit transaction
- Có try-catch để không rollback nếu fail

---

## SO SÁNH CREATE VS UPDATE

| Tiêu chí | Create | Update |
|----------|--------|--------|
| **Trạng thái cho phép** | N/A (tạo mới) | Chỉ Pending/Rejected |
| **Ownership check** | Không (tự tạo) | Có (chỉ người tạo) |
| **RequestCode** | Generate mới | Giữ nguyên |
| **Sessions** | Tạo mới | Xóa cũ + tạo mới |
| **Status sau** | Pending | Pending (reset) |
| **Validation** | Đầy đủ | Đầy đủ (giống Create) |
| **Audit log** | CREATE_REQUEST | UPDATE_REQUEST |
| **Notification** | Gửi cho Managers | Gửi cho Managers |
| **Xóa data cũ** | Không | Có (sessions + related) |

---

## VẤN ĐỀ CẦN LƯU Ý

### 1. Hard Delete Sessions Cũ

**Lợi ích:**
- Đơn giản, không có dữ liệu rác
- Request chưa có tác động thực tế

**Rủi ro:**
- Mất lịch sử sessions cũ
- Không biết request đã sửa những gì

**Khuyến nghị:**
- Có thể log sessions cũ trước khi xóa
- Hoặc lưu snapshot trong audit log

### 2. Reset Status Về Pending

**Lợi ích:**
- Manager phải duyệt lại
- Đảm bảo request đã sửa được review

**Lưu ý:**
- Nếu request đang Rejected → sửa → Pending
- Manager sẽ nhận notification mới

### 3. Không Update Attachment

**Logic:**
```csharp
// Attachment không cập nhật qua Update request
// Dùng API attachments (POST/PUT) riêng
```

**Lý do:**
- Attachment upload qua multipart API riêng
- Tách biệt logic upload file và update request

### 4. Ownership Check Ở Controller

**Vị trí:**
- Controller check ownership
- Service không check

**Lý do:**
- Controller có access token claims
- Service chỉ nhận memberId

**Lưu ý:**
- Nếu gọi service trực tiếp → không có ownership check
- Cần cẩn thận khi refactor

### 5. Transaction Bao Gồm Xóa Nhiều Entity

**Bao gồm:**
- Xóa TeamSessions, Assignments, Attendances, Contracts, TaskReports
- Xóa Sessions
- Tạo Sessions mới
- Update Request
- Ghi Audit Log

**Rủi ro:**
- Transaction lớn → có thể timeout
- Nhiều operations → có thể slow

**Khuyến nghị:**
- Monitor performance
- Cân nhắc batch delete nếu có nhiều sessions

### 6. Notification Không Rollback (ĐÚNG DESIGN)

**Logic:**
```csharp
await transaction.CommitAsync();

try
{
    await _notificationService.SendPushToMembersAsync(...);
}
catch (Exception ex)
{
    _logger.LogError(ex, "Failed to send update notification");
}
```

**Lợi ích:**
- Request đã update thành công
- Notification fail không ảnh hưởng business logic

### 7. GetByIdAsync Sau Update

**Logic:**
```csharp
return await GetByIdAsync(entity.RequestId, includeDetails: true);
```

**Lý do:**
- Trả về request đầy đủ với sessions mới
- Client nhận được data mới nhất

**Lưu ý:**
- Thêm 1 query sau update
- Có thể optimize bằng cách map trực tiếp entity

---

## RESPONSE EXAMPLES

### Request

```http
PUT /api/requests/123
Authorization: Bearer {token}
Content-Type: application/json

{
  "subjectId": 1,
  "startDate": "2026-05-15",
  "isContinuous": true,
  "requestName": "Lớp Java nâng cao K02",
  "customerName": "Công ty XYZ",
  "note": "Đã sửa thời gian và tên lớp",
  "sessions": [
    {
      "sessionNo": 1,
      "startAt": "2026-05-15T08:00:00",
      "endAt": "2026-05-15T10:00:00",
      "subjectSessionId": 1,
      "teachersRequired": 1,
      "tasRequired": 2,
      "location": "Phòng B201",
      "isOnline": false
    }
  ]
}
```

### Response Success (200 OK)

```json
{
  "requestId": 123,
  "requestCode": "S-JAVA01-123456",
  "programCoordinatorId": 5,
  "status": 1,
  "requestName": "Lớp Java nâng cao K02",
  "customerName": "Công ty XYZ",
  "note": "Đã sửa thời gian và tên lớp",
  "approvedAt": null,
  "approvedByMemberId": null,
  "updatedAt": "2026-05-03T15:30:00",
  "sessions": [
    {
      "sessionId": 789,
      "sessionNo": 1,
      "status": 1,
      "startAt": "2026-05-15T08:00:00",
      "endAt": "2026-05-15T10:00:00"
    }
  ]
}
```

### Response Error - Status Invalid (400 Bad Request)

```json
{
  "message": "Chỉ có thể chỉnh sửa yêu cầu đang ở trạng thái Chờ duyệt hoặc Từ chối."
}
```

### Response Error - Not Owner (403 Forbidden)

```json
{
  "message": "Bạn không có quyền sửa yêu cầu của người khác."
}
```

---

## USE CASES

### Use Case 1: Sửa Request Pending

**Tình huống:**
- PC tạo request
- Chưa được Manager duyệt (Pending)
- PC phát hiện sai thông tin → sửa

**Kết quả:**
- Request được update thành công
- Status vẫn là Pending
- Managers nhận notification "cần duyệt lại"

### Use Case 2: Sửa Request Rejected

**Tình huống:**
- Manager từ chối request với lý do
- PC đọc lý do → sửa theo yêu cầu
- Gửi lại để duyệt

**Kết quả:**
- Request được update thành công
- Status reset về Pending
- Reason vẫn giữ lịch sử từ chối
- Managers nhận notification "cần duyệt lại"

### Use Case 3: Manager Không Thể Sửa Request Của PC Khác

**Tình huống:**
- PC A tạo request
- Manager B cố sửa request

**Kết quả:**
- 403 Forbidden
- "Bạn không có quyền sửa yêu cầu của người khác"

---

## KHUYẾN NGHỊ CẢI THIỆN

### 1. Log Sessions Cũ Trước Khi Xóa

```csharp
// Trước khi xóa
var oldSessionsSnapshot = entity.Sessions.Select(s => new {
    s.SessionNo,
    s.StartAt,
    s.EndAt
}).ToList();

// Log vào audit
await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
    ...,
    "UPDATE_REQUEST_OLD_SESSIONS",
    $"Sessions cũ: {JsonSerializer.Serialize(oldSessionsSnapshot)}",
    ...
);
```

### 2. Soft Delete Thay Vì Hard Delete

```csharp
foreach (var session in entity.Sessions)
{
    session.IsDeleted = true;
    session.DeletedAt = now;
}
```

### 3. Thêm Version Field

```csharp
public class Request
{
    public int Version { get; set; }
}

// Khi update
entity.Version++;
```

### 4. Optimistic Concurrency

```csharp
// Check version trước khi update
if (entity.Version != model.Version)
    throw new ConcurrencyException("Request đã được sửa bởi người khác");
```

### 5. Notification Cho PC

```csharp
// Notify PC rằng request đã được update thành công
if (entity.ProgramCoordinatorId.HasValue)
{
    await _notificationService.SendPushToMembersAsync(
        memberIds: new List<long> { entity.ProgramCoordinatorId.Value },
        type: "REQUEST",
        title: "Yêu cầu đã được cập nhật",
        message: $"Yêu cầu {entity.RequestCode} đã được cập nhật thành công"
    );
}
```

---

**Tài liệu được tạo bởi Kiro AI**
**Ngày:** 2026-05-03
