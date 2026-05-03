# REQUEST REJECT - LUỒNG XỬ LÝ

## Endpoint: PUT /api/requests/{id}/reject

---

## VALIDATION & LỖI

### Controller
- Token không hợp lệ → 401 Unauthorized
- Role ≠ Manager → 403 Forbidden
- ArgumentException từ service → 400 Bad Request
- NotFoundException từ service → 404 Not Found

### Service (RejectAsync)
- id <= 0 → ArgumentException "Mã yêu cầu không hợp lệ"
- Request không tồn tại → NotFoundException "Không tìm thấy yêu cầu này"
- Status ≠ Pending → ArgumentException "Chỉ có thể từ chối yêu cầu đang ở trạng thái Chờ duyệt"
- Reason null/empty/whitespace → ArgumentException "Lý do từ chối là bắt buộc và không được để trống"
- Reason.Length > 255 → ArgumentException "Lý do từ chối vượt quá ký tự cho phép (255 ký tự)"
- Member không tồn tại → ArgumentException "Member với Id {id} không tồn tại"

---

## LUỒNG XỬ LÝ

```
Client → PUT /api/requests/{id}/reject
Body: { "reason": "Không đủ ngân sách" }
         ↓
Controller:
  - Kiểm tra role = Manager
  - Lấy memberId từ token
  - Lấy reason từ body
         ↓
Service: RejectAsync(id, reason, memberId)
         ↓
1. Validate:
   - id > 0
   - Request tồn tại
   - Status = Pending
   - Reason không rỗng và <= 255 ký tự
   - Member tồn tại
         ↓
2. Cập nhật Request:
   - Status = Rejected
   - ApprovedByMemberId = memberId (người từ chối)
   - ApprovedAt = null
   - UpdatedAt = now
         ↓
3. Cập nhật tất cả Sessions:
   - Status = Rejected
   - Note: Không xử lý reservation vì request Pending chưa có reservation
         ↓
4. Xử lý Reason (đánh số lần từ chối):
   - Parse reason hiện có để tìm số lần từ chối cao nhất
   - Tạo entry mới: "Từ chối lần {n}: {reason}"
   - Append vào reason cũ (nếu có)
         ↓
5. Begin Transaction
         ↓
6. SaveChangesAsync() → Lưu request & sessions
         ↓
7. Ghi AuditLog:
   - Action: "REJECT_REQUEST"
   - Description: "Manager {name} đã từ chối request {code} lần {n}. Lý do: {reason}"
         ↓
8. SaveChangesAsync() → Lưu audit log
         ↓
9. Commit Transaction
         ↓
10. Gửi Notification:
    - Gửi SAU KHI commit transaction
    - Nếu fail → log error nhưng không rollback
    - Gửi cho ProgramCoordinator (người tạo)
    - Title: "Yêu cầu bị từ chối"
    - Message: "Yêu cầu {code} đã bị từ chối lần {n}. Lý do: {reason}"
         ↓
Response: 200 OK với request đã từ chối
```

---

## CHI TIẾT XỬ LÝ

### 1. Xử Lý Reason (Đánh Số Lần Từ Chối)

**Logic:**
```csharp
// Tìm số lần từ chối cao nhất trong reason hiện có
var existingReason = entity.Reason ?? string.Empty;
var matches = Regex.Matches(existingReason, @"Từ chối lần (\d+)");
var maxN = 0;
foreach (Match m in matches)
{
    if (m.Success && int.TryParse(m.Groups[1].Value, out var n) && n > maxN)
        maxN = n;
}
var nextN = maxN + 1;

// Tạo entry mới
var newEntry = $"Từ chối lần {nextN}: {reason.Trim()}";

// Append vào reason cũ
entity.Reason = string.IsNullOrWhiteSpace(existingReason)
    ? newEntry
    : existingReason + "\n" + newEntry;
```

**Ví dụ:**
- Lần 1: `"Từ chối lần 1: Không đủ ngân sách"`
- Lần 2: `"Từ chối lần 1: Không đủ ngân sách\nTừ chối lần 2: Thời gian không phù hợp"`
- Lần 3: `"Từ chối lần 1: Không đủ ngân sách\nTừ chối lần 2: Thời gian không phù hợp\nTừ chối lần 3: Thiếu giảng viên"`

### 2. Cập Nhật Status

**Request:**
- Status: Pending → Rejected

**Sessions:**
- Tất cả sessions: Status → Rejected

**Lưu ý:**
- **Không xử lý Equipment Reservations** vì request đang Pending chưa có reservation
- Reservation chỉ được tạo sau khi session approved

### 3. Audit Log

**Thông tin ghi:**
- UserId: userId của Manager từ chối
- EntityType: Request
- Action: "REJECT_REQUEST"
- Description: "Manager {fullName} đã từ chối request {requestCode} (RequestId: {id}) lần {n}. Lý do: {reason}"
- EntityId: RequestId

### 4. Notification

**Gửi cho:**
- ProgramCoordinator (người tạo request)

**Nội dung:**
- Type: "REQUEST"
- Title: "Yêu cầu bị từ chối"
- Message: "Yêu cầu {requestCode} đã bị từ chối lần {n}. Lý do: {reason}"

---

## SO SÁNH APPROVE VS REJECT

| Tiêu chí | Approve | Reject |
|----------|---------|--------|
| **Trạng thái cho phép** | Pending | Pending |
| **Reason bắt buộc** | Không | Có (max 255 ký tự) |
| **Check warnings** | Có (optional) | Không |
| **Cập nhật Request Status** | Approved | Rejected |
| **Cập nhật Session Status** | Approved | Rejected |
| **Tạo Assignment** | Có (Teacher slots) | Không |
| **Xử lý Equipment** | Không | Không (chưa có reservation) |
| **Đánh số lần** | Không | Có (Từ chối lần 1, 2, 3...) |
| **ApprovedAt** | Set = now | Set = null |
| **ApprovedByMemberId** | Set = memberId | Set = memberId |
| **Notification** | "Đã được duyệt" | "Bị từ chối" |
| **Có thể làm lại** | Không | Có (PC có thể Update và gửi lại) |

---

## SAU KHI REJECT

### Program Coordinator có thể:

1. **Xem lý do từ chối:**
   - Đọc field `Reason` của Request
   - Xem tất cả lần từ chối trước đó

2. **Cập nhật Request:**
   - Sửa thông tin Request (PUT /api/requests/{id})
   - Chỉ được sửa khi Status = Rejected
   - Sau khi Update, Status reset về Pending

3. **Gửi lại để duyệt:**
   - Manager sẽ nhận notification về request cần duyệt lại

### Manager có thể:

1. **Từ chối nhiều lần:**
   - Không giới hạn số lần từ chối
   - Mỗi lần đều ghi lại lý do

2. **Xem lịch sử từ chối:**
   - Đọc field `Reason` để xem tất cả lần từ chối

---

## VẤN ĐỀ CẦN LƯU Ý

### 1. Reason được append, không overwrite

**Lợi ích:**
- Giữ lại lịch sử tất cả lần từ chối
- Manager và PC có thể xem lại các lý do trước đó

**Hạn chế:**
- Field Reason có thể rất dài nếu từ chối nhiều lần
- Cần cân nhắc giới hạn số lần từ chối hoặc tách ra bảng riêng

### 2. Không xử lý Equipment Reservation

**Lý do:**
- Request chỉ có thể reject khi đang ở trạng thái **Pending**
- Reservation chỉ được tạo **sau khi session approved**
- Do đó, khi reject request Pending → **không có reservation nào tồn tại**

**Kết luận:**
- Không cần xử lý IsTemporarilyCancelled
- Code đơn giản hơn, tránh query không cần thiết

### 3. Không xóa dữ liệu

**Soft reject:**
- Chỉ update status, không xóa
- Giữ lại toàn bộ dữ liệu để audit và có thể sửa lại

### 4. Transaction đảm bảo tính toàn vẹn

**Rollback nếu:**
- Lỗi khi update request/sessions
- Lỗi khi ghi audit log
- Lỗi khi gửi notification (không rollback, chỉ log error)

---

## RESPONSE EXAMPLES

### Request

```http
PUT /api/requests/123/reject
Authorization: Bearer {token}
Content-Type: application/json

{
  "reason": "Không đủ ngân sách cho khóa học này"
}
```

### Response Success (200 OK)

```json
{
  "requestId": 123,
  "requestCode": "S-JAVA01-123456",
  "programCoordinatorId": 5,
  "status": 3,
  "reason": "Từ chối lần 1: Không đủ ngân sách cho khóa học này",
  "approvedAt": null,
  "approvedByMemberId": 1,
  "updatedAt": "2026-05-03T14:30:00",
  "sessions": [
    {
      "sessionId": 456,
      "sessionNo": 1,
      "status": 3
    },
    {
      "sessionId": 457,
      "sessionNo": 2,
      "status": 3
    }
  ]
}
```

### Response Error - Reason Empty (400 Bad Request)

```json
{
  "message": "Lý do từ chối là bắt buộc và không được để trống"
}
```

### Response Error - Status Not Pending (400 Bad Request)

```json
{
  "message": "Chỉ có thể từ chối yêu cầu đang ở trạng thái Chờ duyệt"
}
```

### Response Error - Not Found (404 Not Found)

```json
{
  "message": "Không tìm thấy yêu cầu này"
}
```

---

## KHUYẾN NGHỊ

### 1. Giới hạn số lần từ chối
```csharp
if (nextN > 3)
    throw new ArgumentException("Yêu cầu đã bị từ chối quá 3 lần. Vui lòng tạo yêu cầu mới.");
```

### 2. Tách bảng RejectHistory
- Lưu từng lần từ chối vào bảng riêng
- Giữ field Reason ngắn gọn (chỉ lần gần nhất)

### 3. Thêm notification cho Manager khác
- Để các Manager khác biết request đã bị từ chối
- Tránh duplicate effort

### 4. Thêm deadline cho việc sửa lại
- Sau khi reject, PC có X ngày để sửa
- Quá hạn thì tự động cancel

---

**Tài liệu được tạo bởi Kiro AI**
**Ngày:** 2026-05-03
