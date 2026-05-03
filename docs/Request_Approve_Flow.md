# REQUEST APPROVE - LUỒNG XỬ LÝ

## Endpoint: PUT /api/requests/{id}/approve

---

## VALIDATION & LỖI

### Controller
- Token không hợp lệ → 401 Unauthorized
- Role ≠ Manager → 403 Forbidden
- Request body null → Xử lý như `isConfirmed = false`
- ArgumentException từ service → 400 Bad Request
- NotFoundException từ service → 404 Not Found

### Service

**CheckApprovalWarningsAsync (isConfirmed = false):**
- id <= 0 → ArgumentException "Mã yêu cầu không hợp lệ"
- Request không tồn tại → NotFoundException
- Status ≠ Pending → ArgumentException "Chỉ kiểm tra được yêu cầu đang Chờ duyệt"

**ApproveAsync (isConfirmed = true):**
- id <= 0 → ArgumentException
- Request không tồn tại → NotFoundException
- Status ≠ Pending → ArgumentException "Chỉ duyệt được yêu cầu đang Chờ duyệt"
- Không có session → ArgumentException "Yêu cầu phải có ít nhất một buổi học"

---

## LUỒNG XỬ LÝ

### BƯỚC 1: KIỂM TRA CẢNH BÁO (isConfirmed = false)

```
Client → PUT /api/requests/{id}/approve
Body: { "isConfirmed": false }
         ↓
Controller: Kiểm tra role = Manager, lấy memberId từ token
         ↓
Service: CheckApprovalWarningsAsync(id)
```

#### Khởi Tạo
1. Validate request id và status = Pending
2. Sắp xếp sessions theo thời gian
3. Lấy tổng số teachers trong hệ thống
4. Lấy tất cả teams với members và topics
5. Khởi tạo tracking: teachers và TAs đã allocate trong request này

#### Với Mỗi Session Trong Request

**1️⃣ Tính Teachers Available (Chỉ Số Lượng)**

```
Available = Tổng Teachers - Reserved (sessions khác) - Allocated (trong request này)
```

Chi tiết:
- Lấy sessions "sẽ diễn ra" trùng giờ (APPROVED, ASSIGNING, ASSIGNED, ASSIGNMENT_REJECTED, ONGOING)
- Trừ thẳng số TeachersRequired từ mỗi session trùng giờ
- Trừ teachers đã allocate cho sessions trước trong request này (nếu trùng giờ)
- **Không quan tâm topic/skill**

**2️⃣ Tính TAs Available (Chỉ Tổng Số Lượng)**

```
Available = Tổng TAs (từ teams phù hợp) - Reserved (sessions khác) - Allocated (trong request này)
```

a) **Lọc teams phù hợp:**
   - Lấy teams có topic phù hợp với session hiện tại

b) **Tính tổng TAs:**
   - Cộng tổng TAs từ tất cả teams phù hợp
   - Tính leader nếu có member role là TA

c) **Tính TAs đã bị reserve:**
   - Lấy sessions "sẽ diễn ra" trùng giờ (APPROVED, ASSIGNING, ASSIGNED, ASSIGNMENT_REJECTED, ONGOING)
   - Với mỗi session conflict:
     - Lấy topics của session conflict
     - Tìm teams có thể phụ trách session conflict (có topic phù hợp)
     - Nếu có ít nhất 1 team trong danh sách teams phù hợp (đang xét) có thể phụ trách:
       - Trừ TasRequired từ tổng (không phân biệt team cụ thể)

d) **Trừ TAs đã allocate:**
   - Trừ TAs đã allocate cho sessions trước trong request này (nếu trùng giờ)

**3️⃣ Kiểm Tra Đủ Nhân Viên**

```
✓ canFulfillTeachers = availableTeacherCount ≥ teachersRequired
✓ canFulfillTas = totalAvailableTas ≥ tasRequired
✓ canFulfill = canFulfillTeachers AND canFulfillTas
```

**4️⃣ Tạo Warning Message**

- Có đủ teachers? → "Có đủ X giảng viên" / "THIẾU giảng viên: Yêu cầu X nhưng chỉ có Y"
- Có đủ TAs? → "Có đủ X trợ giảng" / "THIẾU trợ giảng: Yêu cầu X nhưng chỉ có Y"

**5️⃣ Track Allocation (Cho Sessions Sau)**

- Nếu đủ teachers → đánh dấu đã allocate (dùng dummy IDs)
- Nếu đủ TAs → đánh dấu team đầu tiên đã allocate

**Response:** 200 OK với danh sách warnings cho từng session

---

### BƯỚC 2: XÁC NHẬN DUYỆT (isConfirmed = true)

```
Client → PUT /api/requests/{id}/approve
Body: { "isConfirmed": true }
         ↓
Controller: Kiểm tra role = Manager, lấy memberId từ token
         ↓
Service: ApproveAsync(id, memberId)
         ↓
1. Cập nhật request:
   - Status = Approved
   - ApprovedAt = now
   - ApprovedByMemberId = memberId
         ↓
2. Cập nhật tất cả sessions:
   - Status = Approved
   - Nếu TeachersRequired > 0:
     → Tạo sẵn Assignment với:
       - StaffRole = "Teacher"
       - Status = Pending
       - AssignedByMemberId = memberId (người duyệt)
       - StaffMemberId = null (chưa assign)
         ↓
3. SaveChangesAsync() → Lưu request & sessions
         ↓
4. Ghi AuditLog:
   - Action: "APPROVE_REQUEST"
   - Description: "Manager {name} đã duyệt request {code}"
         ↓
5. SaveChangesAsync() → Lưu audit log
         ↓
6. Commit Transaction
         ↓
7. Gửi Notification:
   - Gửi SAU KHI commit transaction
   - Nếu fail → log error nhưng không rollback
   - Gửi cho ProgramCoordinator
   - Title: "Yêu cầu đã được duyệt"
   - Message: "Yêu cầu {code} đã được duyệt..."
         ↓
Response: 200 OK với request đã duyệt
```

---

## VẤN ĐỀ CẦN LƯU Ý

### 1. Không kiểm tra lại staff availability khi approve (nếu isConfirmed: true lần đầu)

**Vấn đề:**
- Manager có thể approve trực tiếp mà không xem warnings
- Rủi ro: Approve request không đủ nhân viên

**Giải thích:**
- Chỉ tính các trường hợp happy case và trừ dựa trên số TA và Teachers yêu cầu
- Không biết chi tiết cụ thể từng người
- "Khi check warning, hệ thống ước tính dựa trên số lượng sessions đã duyệt. Khi vào assign (team suggestion), hệ thống check chi tiết từng TA đã được phân công chưa, nên có thể ít hơn. Điều này bình thường vì có TAs đã bận từ các requests khác."

### 2. Tạo Assignment rỗng cho Teacher

**Mục đích:**
- Chuẩn bị sẵn slots để Manager/PC assign teacher sau
- Số lượng Assignment = TeachersRequired của session

**Trạng thái:**
- Status = Pending (chưa assign)
- StaffMemberId = null (chưa có người)
- AssignedByMemberId = người duyệt request

### 3. Notification

**Gửi cho:**
- ProgramCoordinator (người tạo request)

**Không gửi cho:**
- Teachers/TAs (vì chưa assign)
- Managers khác

**Timing:**
- Gửi **SAU KHI** commit transaction
- Nếu fail → log error nhưng không rollback
- Request đã được approve thành công

**Code:**
```csharp
await transaction.CommitAsync();

// Gửi notification sau commit
try
{
    await _notificationService.SendPushToMembersAsync(...);
}
catch (Exception ex)
{
    _logger.LogError(ex, "Failed to send approval notification");
}
```

---

## RESPONSE EXAMPLES

### Response 1: Check Warnings (isConfirmed = false)

```json
{
  "requestId": 123,
  "requestCode": "S-JAVA01-123456",
  "requestName": "Lớp Java cơ bản K01",
  "sessionWarnings": [
    {
      "sessionId": 456,
      "sessionNo": 1,
      "startAt": "2026-05-10T08:00:00",
      "endAt": "2026-05-10T10:00:00",
      "location": "Phòng A101",
      "teachersRequired": 1,
      "tasRequired": 2,
      "availableTeacherCount": 3,
      "availableTaCount": 5,
      "canFulfillRequirement": true,
      "warningMessage": "Có đủ 1 giảng viên. Có đủ 2 trợ giảng."
    },
    {
      "sessionId": 457,
      "sessionNo": 2,
      "startAt": "2026-05-12T08:00:00",
      "endAt": "2026-05-12T10:00:00",
      "location": "Phòng A101",
      "teachersRequired": 1,
      "tasRequired": 3,
      "availableTeacherCount": 2,
      "availableTaCount": 2,
      "canFulfillRequirement": false,
      "warningMessage": "Có đủ 1 giảng viên. THIẾU trợ giảng: Yêu cầu 3 nhưng tổng cộng chỉ có 2 khả dụng từ tất cả nhóm."
    }
  ]
}
```

### Response 2: Approve Success (isConfirmed = true)

```json
{
  "requestId": 123,
  "requestCode": "S-JAVA01-123456",
  "status": 2,
  "approvedAt": "2026-05-03T14:30:00",
  "approvedByMemberId": 1,
  "sessions": [
    {
      "sessionId": 456,
      "sessionNo": 1,
      "status": 2,
      "assignments": [
        {
          "assignmentId": 789,
          "staffRole": "Teacher",
          "status": 1,
          "assignedByMemberId": 1,
          "staffMemberId": null
        }
      ]
    }
  ]
}
```

---

**Tài liệu được tạo bởi Kiro AI**
**Ngày:** 2026-05-03
