# LUỒNG XỬ LÝ VÀ VALIDATE - REQUEST DELETE API

## Endpoint: DELETE /api/requests/{id}

---

## 1. VALIDATE Ở CONTROLLER (RequestController.Delete)

### 1.1. Validate Authorization
- **Authorize(Roles = "1,3")** → Chỉ Manager (role 1) và Program Coordinator (role 3) được gọi endpoint này
- **Token không có memberId claim** → 401 Unauthorized với message "Token không hợp lệ."
- **memberId không parse được thành long** → 401 Unauthorized với message "Id thành viên không hợp lệ."

### 1.2. Exception Handling từ Service
- **UnauthorizedAccessException** → 403 Forbidden với message từ exception
- **ArgumentException** → 400 Bad Request với message từ exception
- **NotFoundException** → 404 Not Found với message từ exception

---

## 2. VALIDATE Ở SERVICE (RequestService.DeleteAsync)

### 2.1. Validate Input Parameters
- **id <= 0** → ArgumentException "Mã yêu cầu không hợp lệ."
- **memberId <= 0** → ArgumentException "Mã thành viên không hợp lệ."

### 2.2. Validate Request Existence
- **Request không tồn tại** → Return false (Controller trả 404)

### 2.3. Validate Authorization (Ownership)
- **entity.ProgramCoordinatorId != memberId** → UnauthorizedAccessException "Bạn không có quyền xóa yêu cầu của người khác."
  - **Chỉ người tạo request mới được xóa**
  - Manager không thể xóa request của Program Coordinator khác

### 2.4. Validate Request Status
- **entity.Status != RequestStatus.Pending** → ArgumentException "Chỉ có thể xóa yêu cầu đang ở trạng thái Chờ duyệt."
  - **Không thể xóa request đã được Approve**
  - **Không thể xóa request đã bị Reject**
  - **Không thể xóa request đang Assigning**
  - **Không thể xóa request đã Published**
  - **Không thể xóa request đã Completed**
  - **Không thể xóa request đã Cancelled**

### 2.5. Validate Member Existence
- **Member không tồn tại** → NotFoundException "Không tìm thấy thành viên với Id {memberId}."

---

## 3. LUỒNG XỬ LÝ CHÍNH (RequestService.DeleteAsync)

### 3.1. Validate Input
- Kiểm tra id và memberId hợp lệ

### 3.2. Lấy Request với Sessions
```csharp
var entity = await UnitOfWork.RequestRepository.GetByIdWithSessionsAsync(id);
```

### 3.3. Kiểm tra Ownership
- Đảm bảo người xóa là người tạo request

### 3.4. Kiểm tra Status
- Chỉ cho phép xóa khi Status = Pending

### 3.5. Lấy thông tin Member
- Để ghi audit log

### 3.6. Begin Transaction
- Bắt đầu transaction để đảm bảo tính toàn vẹn dữ liệu

### 3.7. Xóa các Entity liên quan (Cascade Delete)

#### 3.7.1. Duyệt qua từng Session
Với mỗi Session, xóa theo thứ tự:

1. **TeamSessions** (nếu có)
   ```csharp
   foreach (var ts in session.TeamSessions.ToList())
   {
       UnitOfWork.TeamSessionRepository.Delete(ts);
   }
   ```

2. **Assignments** (nếu có)
   ```csharp
   foreach (var assignment in session.Assignments.ToList())
   {
       UnitOfWork.AssignmentRepository.Delete(assignment);
   }
   ```

3. **Attendances** (nếu có)
   ```csharp
   foreach (var attendance in session.Attendances.ToList())
   {
       UnitOfWork.AttendanceRepository.Delete(attendance);
   }
   ```

4. **Contracts** (nếu có)
   ```csharp
   foreach (var contract in session.Contracts.ToList())
   {
       UnitOfWork.ContractRepository.Delete(contract);
   }
   ```

5. **TaskReports** (nếu có)
   ```csharp
   foreach (var taskReport in session.TaskReports.ToList())
   {
       UnitOfWork.TaskReportRepository.Delete(taskReport);
   }
   ```

6. **Session** (sau khi xóa hết các entity con)
   ```csharp
   UnitOfWork.SessionRepository.Delete(session);
   ```

#### 3.7.2. Xóa Attachments của Request
```csharp
foreach (var attachment in entity.Attachments.ToList())
{
    UnitOfWork.AttachmentRepository.Delete(attachment);
}
```

#### 3.7.3. Xóa Request
```csharp
UnitOfWork.RequestRepository.Delete(entity);
await UnitOfWork.SaveChangesAsync();
```

### 3.8. Ghi Audit Log
```csharp
await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
    member.UserId,
    (short)AuditEntityType.Request,
    "DELETE_REQUEST",
    $"{actorName} đã xóa request \"{entity.RequestCode}\" (Id: {entity.RequestId}, Sessions: {entity.SessionsRequired})",
    entity.RequestId
);
await UnitOfWork.SaveChangesAsync();
```

### 3.9. Commit Transaction
```csharp
await transaction.CommitAsync();
return true;
```

### 3.10. Exception Handling
- **Nếu có lỗi bất kỳ:**
  - Rollback transaction
  - Throw exception lên Controller

---

## 4. GHI CHÚ VÀ LƯU Ý

### 4.1. Về Authorization
- **2 lớp kiểm tra:**
  1. **Controller level:** Authorize(Roles = "1,3") - chỉ Manager và Program Coordinator
  2. **Service level:** Kiểm tra ownership - chỉ người tạo mới được xóa
- **Manager không thể xóa request của Program Coordinator khác** → đảm bảo data ownership

### 4.2. Về Status Restriction
- **Chỉ xóa được khi Pending** → tránh xóa request đã có tác động đến hệ thống
- **Lý do:**
  - Request đã Approve → có thể đã có Assignment, Attendance, Contract
  - Request đã Reject → cần giữ lại để audit
  - Request đã Published → đã công bố cho staff
  - Request đã Completed/Cancelled → dữ liệu lịch sử

### 4.3. Về Cascade Delete
- **Hard delete** (không phải soft delete)
- **Xóa theo thứ tự:** Child entities → Parent entity
- **Các entity bị xóa:**
  - TeamSessions
  - Assignments
  - Attendances
  - Contracts
  - TaskReports
  - Sessions
  - Attachments
  - Request

### 4.4. Về Transaction
- **Sử dụng transaction** để đảm bảo:
  - Tất cả entity được xóa hoàn toàn hoặc không xóa gì cả
  - Audit log được ghi cùng với việc xóa
- **Rollback nếu có lỗi** → đảm bảo tính toàn vẹn dữ liệu

### 4.5. Về Audit Log
- **Ghi log sau khi xóa thành công**
- **Thông tin log:**
  - UserId: người thực hiện xóa
  - EntityType: Request
  - Action: "DELETE_REQUEST"
  - Description: tên người xóa, RequestCode, RequestId, số Sessions
  - EntityId: RequestId (đã bị xóa)

### 4.6. Về Notification
- **Không gửi notification** khi xóa request
- **Lý do:** Request chỉ ở trạng thái Pending → chưa có ai liên quan ngoài người tạo

### 4.7. So sánh với Cancel API
| Tiêu chí | Delete API | Cancel API |
|----------|-----------|------------|
| Trạng thái cho phép | Chỉ Pending | Approved, Assigning, Published |
| Ownership check | Có (chỉ người tạo) | Có (chỉ người tạo hoặc Manager) |
| Xóa dữ liệu | Hard delete | Soft delete (set status) |
| Notification | Không | Có (gửi cho nhiều người) |
| Audit log | Có | Có |
| Transaction | Có | Có |
| Cascade delete | Xóa hết | Chỉ update status |

### 4.8. Rủi ro và Hạn chế
1. **Hard delete → mất dữ liệu vĩnh viễn**
   - Không thể khôi phục
   - Mất lịch sử audit nếu cần tra cứu sau này
   
2. **Không có soft delete option**
   - Cân nhắc thêm IsDeleted flag thay vì hard delete
   
3. **Không kiểm tra foreign key constraints**
   - Nếu có entity khác reference đến Request → có thể gây lỗi
   
4. **Không có confirmation step**
   - Client nên implement confirmation dialog
   
5. **Audit log vẫn tồn tại sau khi xóa**
   - EntityId trong audit log trỏ đến Request đã không còn
   - Cần cân nhắc có nên xóa audit log liên quan không

### 4.9. Khuyến nghị cải thiện
1. **Cân nhắc soft delete thay vì hard delete**
   ```csharp
   entity.IsDeleted = true;
   entity.DeletedAt = VietnamTimeHelper.Now();
   entity.DeletedByMemberId = memberId;
   ```

2. **Thêm confirmation token/flag**
   ```csharp
   public async Task<bool> DeleteAsync(long id, long memberId, bool confirmed = false)
   ```

3. **Trả về thông tin request đã xóa**
   ```csharp
   public async Task<RequestBM?> DeleteAsync(long id, long memberId)
   ```

4. **Thêm validation cho foreign key constraints**
   - Kiểm tra xem có entity nào khác đang reference không

5. **Gửi notification cho Manager**
   - Để Manager biết request đã bị xóa (optional)

6. **Lưu snapshot của request trước khi xóa**
   - Để có thể khôi phục nếu cần

7. **Thêm rate limiting**
   - Tránh spam delete requests

8. **Log chi tiết hơn**
   - Log tất cả entity con bị xóa
   - Log số lượng từng loại entity

---

## 5. RESPONSE STATUS CODES

| Status Code | Condition | Message |
|-------------|-----------|---------|
| 204 No Content | Xóa thành công | Không có body |
| 400 Bad Request | Id không hợp lệ | "Mã yêu cầu không hợp lệ." |
| 400 Bad Request | Status không phải Pending | "Chỉ có thể xóa yêu cầu đang ở trạng thái Chờ duyệt." |
| 401 Unauthorized | Token không hợp lệ | "Token không hợp lệ." |
| 401 Unauthorized | MemberId không parse được | "Id thành viên không hợp lệ." |
| 403 Forbidden | Không phải người tạo | "Bạn không có quyền xóa yêu cầu của người khác." |
| 404 Not Found | Request không tồn tại | "Không tìm thấy yêu cầu." |
| 404 Not Found | Member không tồn tại | Message từ NotFoundException |
| 500 Internal Server Error | Lỗi không xác định | Exception message |

---

## 6. EXAMPLE SCENARIOS

### 6.1. Scenario 1: Xóa thành công
**Request:**
```http
DELETE /api/requests/123
Authorization: Bearer {token với memberId=5, roleId=3}
```

**Điều kiện:**
- Request 123 tồn tại
- ProgramCoordinatorId = 5 (trùng với memberId trong token)
- Status = Pending

**Response:**
```http
HTTP/1.1 204 No Content
```

**Audit Log:**
```
UserId: 10 (userId của member 5)
EntityType: Request
Action: DELETE_REQUEST
Description: "Nguyễn Văn A đã xóa request \"S-JAVA01-123456\" (Id: 123, Sessions: 5)"
EntityId: 123
```

---

### 6.2. Scenario 2: Không phải người tạo
**Request:**
```http
DELETE /api/requests/123
Authorization: Bearer {token với memberId=6, roleId=3}
```

**Điều kiện:**
- Request 123 tồn tại
- ProgramCoordinatorId = 5 (khác với memberId=6 trong token)

**Response:**
```http
HTTP/1.1 403 Forbidden
Content-Type: application/json

{
  "message": "Bạn không có quyền xóa yêu cầu của người khác."
}
```

---

### 6.3. Scenario 3: Request đã được Approve
**Request:**
```http
DELETE /api/requests/123
Authorization: Bearer {token với memberId=5, roleId=3}
```

**Điều kiện:**
- Request 123 tồn tại
- ProgramCoordinatorId = 5 (trùng với memberId trong token)
- Status = Approved (không phải Pending)

**Response:**
```http
HTTP/1.1 400 Bad Request
Content-Type: application/json

{
  "message": "Chỉ có thể xóa yêu cầu đang ở trạng thái Chờ duyệt."
}
```

---

### 6.4. Scenario 4: Request không tồn tại
**Request:**
```http
DELETE /api/requests/999
Authorization: Bearer {token với memberId=5, roleId=3}
```

**Điều kiện:**
- Request 999 không tồn tại

**Response:**
```http
HTTP/1.1 404 Not Found
Content-Type: application/json

{
  "message": "Không tìm thấy yêu cầu."
}
```

---

### 6.5. Scenario 5: Manager cố xóa request của Program Coordinator khác
**Request:**
```http
DELETE /api/requests/123
Authorization: Bearer {token với memberId=1, roleId=1}
```

**Điều kiện:**
- Request 123 tồn tại
- ProgramCoordinatorId = 5 (khác với memberId=1 trong token)
- User là Manager (roleId=1)

**Response:**
```http
HTTP/1.1 403 Forbidden
Content-Type: application/json

{
  "message": "Bạn không có quyền xóa yêu cầu của người khác."
}
```

**Giải thích:** Dù là Manager nhưng vẫn không được xóa request của người khác. Chỉ người tạo mới được xóa.

---

## 7. FLOW DIAGRAM

```
┌─────────────────────────────────────────────────────────────┐
│                    DELETE /api/requests/{id}                 │
└─────────────────────────────────────────────────────────────┘
                              ↓
                    ┌─────────────────────┐
                    │  Authorize Check    │
                    │  (Roles = "1,3")    │
                    └─────────────────────┘
                              ↓
                    ┌─────────────────────┐
                    │  Extract memberId   │
                    │  from Token         │
                    └─────────────────────┘
                              ↓
                    ┌─────────────────────┐
                    │  Validate id > 0    │
                    │  memberId > 0       │
                    └─────────────────────┘
                              ↓
                    ┌─────────────────────┐
                    │  Get Request by Id  │
                    │  with Sessions      │
                    └─────────────────────┘
                              ↓
                    ┌─────────────────────┐
                    │  Request exists?    │
                    └─────────────────────┘
                         ↓ No        Yes ↓
                    404 Not Found    ┌─────────────────────┐
                                     │  Check Ownership    │
                                     │  (ProgramCoordinator│
                                     │   == memberId?)     │
                                     └─────────────────────┘
                                          ↓ No        Yes ↓
                                     403 Forbidden   ┌─────────────────────┐
                                                     │  Check Status       │
                                                     │  (== Pending?)      │
                                                     └─────────────────────┘
                                                          ↓ No        Yes ↓
                                                     400 Bad Request ┌─────────────────────┐
                                                                     │  Begin Transaction  │
                                                                     └─────────────────────┘
                                                                              ↓
                                                                     ┌─────────────────────┐
                                                                     │  Delete Sessions    │
                                                                     │  & Related Entities │
                                                                     └─────────────────────┘
                                                                              ↓
                                                                     ┌─────────────────────┐
                                                                     │  Delete Attachments │
                                                                     └─────────────────────┘
                                                                              ↓
                                                                     ┌─────────────────────┐
                                                                     │  Delete Request     │
                                                                     └─────────────────────┘
                                                                              ↓
                                                                     ┌─────────────────────┐
                                                                     │  SaveChanges        │
                                                                     └─────────────────────┘
                                                                              ↓
                                                                     ┌─────────────────────┐
                                                                     │  Write Audit Log    │
                                                                     └─────────────────────┘
                                                                              ↓
                                                                     ┌─────────────────────┐
                                                                     │  SaveChanges        │
                                                                     └─────────────────────┘
                                                                              ↓
                                                                     ┌─────────────────────┐
                                                                     │  Commit Transaction │
                                                                     └─────────────────────┘
                                                                              ↓
                                                                     ┌─────────────────────┐
                                                                     │  204 No Content     │
                                                                     └─────────────────────┘
```

---

## 8. SECURITY CONSIDERATIONS

### 8.1. Authorization Layers
1. **Role-based:** Chỉ Manager và Program Coordinator
2. **Ownership-based:** Chỉ người tạo request
3. **Status-based:** Chỉ khi Pending

### 8.2. Data Protection
- **Transaction:** Đảm bảo không xóa một phần dữ liệu
- **Audit Log:** Ghi lại ai xóa, xóa cái gì, khi nào

### 8.3. Potential Attacks
1. **Unauthorized deletion:** Ngăn chặn bởi ownership check
2. **Mass deletion:** Cần thêm rate limiting
3. **Timing attack:** Không áp dụng (không có sensitive data)

---

**Tài liệu này được tạo tự động bởi Kiro AI**
**Ngày tạo:** 2026-05-03
**Version:** 1.0
