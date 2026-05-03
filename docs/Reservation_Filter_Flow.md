# RESERVATION FILTER - LUỒNG XỬ LÝ

## Endpoint: GET /api/reservations/filter

---

## VALIDATION & LỖI

### Controller
- Token không hợp lệ → 401 Unauthorized
- Không có role check (tất cả user đã login đều có thể filter)

### Service (GetPagedFilteredAsync)
- Không có validation đặc biệt
- Tất cả filter đều optional

---

## LUỒNG XỬ LÝ

```
Client → GET /api/reservations/filter?reservationId=123&pageNumber=1&pageSize=10
         ↓
Controller:
  - Kiểm tra token hợp lệ
  - Map request → filter
         ↓
Service: GetPagedFilteredAsync(filter, pageNumber, pageSize)
         ↓
1. Lấy base query từ repository
         ↓
2. Áp dụng filters (nếu có):
   - ReservationId (exact match)
   - CreatedByMemberId (exact match)
   - StartAt (>=)
   - EndAt (<=)
   - CreatedAt (exact date)
   - IsTemporarilyCancelledStatuses (null/true/false)
         ↓
3. Count tổng số items (sau khi filter)
         ↓
4. Áp dụng pagination:
   - OrderByDescending(CreatedAt)
   - Skip((pageNumber - 1) * pageSize)
   - Take(pageSize)
         ↓
5. Select data với:
   - Reservation info
   - CreatedByMember info (FullName, Avatar, Email)
   - IsTemporarilyCancelled (tính toán từ EquipmentReservations)
   - TotalEquipments (count)
         ↓
6. Build PagedResult:
   - Items
   - PageNumber, PageSize
   - TotalItems, TotalPages
         ↓
Response: 200 OK với PagedResult
```

---

## CHI TIẾT XỬ LÝ

### 1. Filter ReservationId

**Logic:**
```csharp
if (filter.ReservationId > 0)
{
    query = query.Where(x => x.ReservationId == filter.ReservationId);
}
```

**Ý nghĩa:**
- Exact match
- Dùng để tìm 1 reservation cụ thể

### 2. Filter CreatedByMemberId

**Logic:**
```csharp
if (filter.CreatedByMemberId.HasValue && filter.CreatedByMemberId > 0)
{
    query = query.Where(x => x.CreatedByMemberId == filter.CreatedByMemberId);
}
```

**Ý nghĩa:**
- Lọc theo người tạo
- Dùng để xem tất cả reservations của 1 người

### 3. Filter StartAt

**Logic:**
```csharp
if (filter.StartAt.HasValue)
{
    query = query.Where(x => x.StartAt >= filter.StartAt);
}
```

**Ý nghĩa:**
- Lọc reservations bắt đầu từ thời điểm này trở đi
- Dùng để tìm reservations trong tương lai

**Ví dụ:**
```
filter.StartAt = "2026-05-10T00:00:00"
→ Lấy tất cả reservations bắt đầu từ 10/05/2026 trở đi
```

### 4. Filter EndAt

**Logic:**
```csharp
if (filter.EndAt.HasValue)
{
    query = query.Where(x => x.EndAt <= filter.EndAt);
}
```

**Ý nghĩa:**
- Lọc reservations kết thúc trước thời điểm này
- Dùng để tìm reservations trong quá khứ

**Ví dụ:**
```
filter.EndAt = "2026-05-10T23:59:59"
→ Lấy tất cả reservations kết thúc trước 10/05/2026
```

### 5. Filter CreatedAt

**Logic:**
```csharp
if (filter.CreatedAt.HasValue)
{
    var date = filter.CreatedAt.Value.Date;
    
    query = query.Where(x =>
        x.CreatedAt.HasValue &&
        x.CreatedAt.Value.Date == date);
}
```

**Ý nghĩa:**
- Lọc theo ngày tạo (bỏ qua giờ)
- Dùng để xem reservations được tạo trong 1 ngày cụ thể

**Ví dụ:**
```
filter.CreatedAt = "2026-05-03T14:30:00"
→ Lấy tất cả reservations được tạo ngày 03/05/2026 (bất kỳ giờ nào)
```

### 6. Filter IsTemporarilyCancelledStatuses

**Logic phức tạp nhất:**
```csharp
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

        query = query.Where(x =>
            (hasNull && x.EquipmentReservations.Any(er => er.IsTemporarilyCancelled == null)) ||
            (hasTrue && x.EquipmentReservations.Any(er => er.IsTemporarilyCancelled == true)) ||
            (hasFalse && x.EquipmentReservations.All(er => er.IsTemporarilyCancelled == false))
        );
    }
}
```

**Ý nghĩa:**
- Lọc theo trạng thái xác nhận thiết bị
- Có thể chọn nhiều trạng thái cùng lúc (OR logic)

**Giá trị:**
- "null": Chưa xác nhận (mới tạo)
- "true": Không đáp ứng được (Equipment Supervisor cancel)
- "false": Đã xác nhận đáp ứng (Equipment Supervisor confirm)

**Logic chi tiết:**

**hasNull:**
```csharp
x.EquipmentReservations.Any(er => er.IsTemporarilyCancelled == null)
```
- Reservation có ít nhất 1 thiết bị chưa xác nhận

**hasTrue:**
```csharp
x.EquipmentReservations.Any(er => er.IsTemporarilyCancelled == true)
```
- Reservation có ít nhất 1 thiết bị bị cancel

**hasFalse:**
```csharp
x.EquipmentReservations.All(er => er.IsTemporarilyCancelled == false)
```
- Reservation có TẤT CẢ thiết bị đã confirm (không có null, không có true)

**Ví dụ:**

**Scenario 1: Filter ["null"]**
```
Reservation 1: Equipment A (null), Equipment B (null) → Có
Reservation 2: Equipment A (null), Equipment B (false) → Có
Reservation 3: Equipment A (false), Equipment B (false) → Không
```

**Scenario 2: Filter ["true"]**
```
Reservation 1: Equipment A (true), Equipment B (null) → Có
Reservation 2: Equipment A (true), Equipment B (false) → Có
Reservation 3: Equipment A (false), Equipment B (false) → Không
```

**Scenario 3: Filter ["false"]**
```
Reservation 1: Equipment A (false), Equipment B (false) → Có
Reservation 2: Equipment A (false), Equipment B (null) → Không
Reservation 3: Equipment A (false), Equipment B (true) → Không
```

**Scenario 4: Filter ["null", "true"]**
```
Reservation 1: Equipment A (null), Equipment B (null) → Có (có null)
Reservation 2: Equipment A (true), Equipment B (false) → Có (có true)
Reservation 3: Equipment A (false), Equipment B (false) → Không
```

### 7. IsTemporarilyCancelled Calculation

**Logic:**
```csharp
IsTemporarilyCancelled = x.EquipmentReservations.Any(er => er.IsTemporarilyCancelled == null)
    ? (bool?)null
    : x.EquipmentReservations.Any(er => er.IsTemporarilyCancelled == true)
        ? true
        : false
```

**Ý nghĩa:**
- Tính toán trạng thái tổng thể của reservation
- Ưu tiên: null > true > false

**Logic chi tiết:**
1. Nếu có ít nhất 1 thiết bị null → Reservation = null (chưa xác nhận hết)
2. Nếu không có null, có ít nhất 1 thiết bị true → Reservation = true (có thiết bị không đáp ứng)
3. Nếu tất cả thiết bị false → Reservation = false (tất cả đã xác nhận)

**Ví dụ:**
```
Reservation 1: Equipment A (null), Equipment B (false) → null
Reservation 2: Equipment A (true), Equipment B (false) → true
Reservation 3: Equipment A (false), Equipment B (false) → false
```

### 8. Pagination

**Logic:**
```csharp
var items = await query
    .OrderByDescending(x => x.CreatedAt)
    .Skip((pageNumber - 1) * pageSize)
    .Take(pageSize)
    .ToListAsync();
```

**Ý nghĩa:**
- Sắp xếp theo CreatedAt giảm dần (mới nhất trước)
- Skip: Bỏ qua các items của các trang trước
- Take: Lấy số lượng items của trang hiện tại

**Ví dụ:**
```
pageNumber = 1, pageSize = 10
→ Skip(0), Take(10) → Items 1-10

pageNumber = 2, pageSize = 10
→ Skip(10), Take(10) → Items 11-20
```

### 9. Select Data

**Chỉ select các fields cần thiết:**
- ReservationId, CreatedByMemberId
- StartAt, EndAt, CreatedAt
- CreatedByMember (FullName, Avatar, Email)
- IsTemporarilyCancelled (tính toán)
- TotalEquipments (count)

**Lợi ích:**
- Giảm dữ liệu truyền tải
- Tăng performance
- Không load các related entities không cần thiết

---

## VẤN ĐỀ CẦN LƯU Ý

### 1. Filter StartAt và EndAt

**Vấn đề:**
- StartAt >= filter.StartAt
- EndAt <= filter.EndAt
- Có thể gây confusion

**Ví dụ:**
```
filter.StartAt = "2026-05-10T00:00:00"
filter.EndAt = "2026-05-15T23:59:59"

Reservation 1: 2026-05-09 08:00 - 2026-05-11 12:00 → Không match (StartAt < filter.StartAt)
Reservation 2: 2026-05-10 08:00 - 2026-05-16 12:00 → Không match (EndAt > filter.EndAt)
Reservation 3: 2026-05-10 08:00 - 2026-05-15 12:00 → Match
```

**Khuyến nghị:**
- Document rõ ràng behavior
- Hoặc thêm filter khác: StartAtFrom, StartAtTo, EndAtFrom, EndAtTo

### 2. IsTemporarilyCancelledStatuses Logic

**Vấn đề:**
- Logic phức tạp, dễ nhầm lẫn
- hasFalse dùng All thay vì Any

**Lý do hasFalse dùng All:**
- false nghĩa là TẤT CẢ thiết bị đã confirm
- Nếu dùng Any → sẽ match cả reservations có 1 thiết bị false + 1 thiết bị null/true

**Ví dụ:**
```
Reservation: Equipment A (false), Equipment B (null)

Nếu dùng Any(er => er.IsTemporarilyCancelled == false):
→ Match (có 1 thiết bị false)
→ SAI: Vì còn thiết bị null chưa xác nhận

Nếu dùng All(er => er.IsTemporarilyCancelled == false):
→ Không match (không phải tất cả đều false)
→ ĐÚNG
```

### 3. Không Filter Theo Equipment

**Hiện tại:**
- Không thể filter theo EquipmentId
- Không thể tìm reservations có thiết bị cụ thể

**Khuyến nghị:**
```csharp
if (filter.EquipmentIds != null && filter.EquipmentIds.Any())
{
    query = query.Where(x =>
        x.EquipmentReservations.Any(er =>
            filter.EquipmentIds.Contains(er.EquipmentId)));
}
```

### 4. Không Filter Theo Session

**Hiện tại:**
- Không thể filter theo SessionId
- Không thể tìm reservations của session cụ thể

**Khuyến nghị:**
```csharp
if (filter.SessionIds != null && filter.SessionIds.Any())
{
    query = query.Where(x =>
        x.Sessions.Any(s =>
            filter.SessionIds.Contains(s.SessionId)));
}
```

### 5. Không Filter Theo Request

**Hiện tại:**
- Không thể filter theo RequestId
- Không thể tìm reservations của request cụ thể

**Khuyến nghị:**
```csharp
if (filter.RequestId.HasValue && filter.RequestId > 0)
{
    query = query.Where(x =>
        x.Sessions.Any(s => s.RequestId == filter.RequestId));
}
```

### 6. Performance với IsTemporarilyCancelled

**Vấn đề:**
- Filter IsTemporarilyCancelledStatuses dùng Any/All trong WHERE
- Có thể chậm với dữ liệu lớn

**Giải pháp:**
- Thêm computed column trong DB
- Hoặc index trên IsTemporarilyCancelled

### 7. Không Có Search

**Hiện tại:**
- Không thể search theo text
- Không thể tìm theo tên người tạo, equipment name, etc.

**Khuyến nghị:**
```csharp
if (!string.IsNullOrWhiteSpace(filter.SearchText))
{
    var search = filter.SearchText.Trim().ToLower();
    
    query = query.Where(x =>
        x.CreatedByMember.FullName.ToLower().Contains(search) ||
        x.EquipmentReservations.Any(er =>
            er.Equipment.EquipmentName.ToLower().Contains(search) ||
            er.Equipment.EquipmentCode.ToLower().Contains(search)));
}
```

---

## RESPONSE EXAMPLES

### Request - Filter Cơ Bản

```http
GET /api/reservations/filter?pageNumber=1&pageSize=10
Authorization: Bearer {token}
```

### Request - Filter Theo Người Tạo

```http
GET /api/reservations/filter?createdByMemberId=10&pageNumber=1&pageSize=10
Authorization: Bearer {token}
```

### Request - Filter Theo Thời Gian

```http
GET /api/reservations/filter?startAt=2026-05-10T00:00:00&endAt=2026-05-15T23:59:59&pageNumber=1&pageSize=10
Authorization: Bearer {token}
```

### Request - Filter Theo Trạng Thái

```http
GET /api/reservations/filter?isTemporarilyCancelledStatuses=null&isTemporarilyCancelledStatuses=true&pageNumber=1&pageSize=10
Authorization: Bearer {token}
```

### Response Success (200 OK)

```json
{
  "pageNumber": 1,
  "pageSize": 10,
  "totalItems": 25,
  "totalPages": 3,
  "items": [
    {
      "reservationId": 456,
      "createdByMemberId": 10,
      "startAt": "2026-05-10T08:00:00",
      "endAt": "2026-05-10T12:00:00",
      "createdAt": "2026-05-03T14:30:00",
      "isTemporarilyCancelled": null,
      "totalEquipments": 2,
      "createdByMember": {
        "memberId": 10,
        "fullName": "Nguyễn Văn A",
        "avatarUrl": "https://...",
        "phone": "0123456789",
        "userId": 5,
        "user": {
          "email": "nguyenvana@example.com"
        }
      }
    },
    {
      "reservationId": 457,
      "createdByMemberId": 10,
      "startAt": "2026-05-12T08:00:00",
      "endAt": "2026-05-12T12:00:00",
      "createdAt": "2026-05-03T14:30:00",
      "isTemporarilyCancelled": true,
      "totalEquipments": 1,
      "createdByMember": {
        "memberId": 10,
        "fullName": "Nguyễn Văn A",
        "avatarUrl": "https://...",
        "phone": "0123456789",
        "userId": 5,
        "user": {
          "email": "nguyenvana@example.com"
        }
      }
    }
  ]
}
```

---

## USE CASES

### Use Case 1: Xem Tất Cả Reservations

**Tình huống:**
- Manager muốn xem tất cả reservations
- Không filter gì

**Request:**
```
GET /api/reservations/filter?pageNumber=1&pageSize=20
```

**Kết quả:**
- Tất cả reservations, sắp xếp theo CreatedAt giảm dần

### Use Case 2: Xem Reservations Của Mình

**Tình huống:**
- User muốn xem reservations mình đã tạo

**Request:**
```
GET /api/reservations/filter?createdByMemberId=10&pageNumber=1&pageSize=10
```

**Kết quả:**
- Chỉ reservations của user có memberId = 10

### Use Case 3: Xem Reservations Chưa Xác Nhận

**Tình huống:**
- Equipment Supervisor muốn xem reservations chưa xác nhận

**Request:**
```
GET /api/reservations/filter?isTemporarilyCancelledStatuses=null&pageNumber=1&pageSize=10
```

**Kết quả:**
- Reservations có ít nhất 1 thiết bị chưa xác nhận

### Use Case 4: Xem Reservations Có Vấn Đề

**Tình huống:**
- Manager muốn xem reservations có thiết bị không đáp ứng

**Request:**
```
GET /api/reservations/filter?isTemporarilyCancelledStatuses=true&pageNumber=1&pageSize=10
```

**Kết quả:**
- Reservations có ít nhất 1 thiết bị bị cancel

### Use Case 5: Xem Reservations Trong Khoảng Thời Gian

**Tình huống:**
- Manager muốn xem reservations trong tuần tới

**Request:**
```
GET /api/reservations/filter?startAt=2026-05-10T00:00:00&endAt=2026-05-17T23:59:59&pageNumber=1&pageSize=10
```

**Kết quả:**
- Reservations bắt đầu từ 10/05 và kết thúc trước 17/05

---

## KHUYẾN NGHỊ CẢI THIỆN

### 1. Thêm Filter Theo Equipment

```csharp
if (filter.EquipmentIds != null && filter.EquipmentIds.Any())
{
    query = query.Where(x =>
        x.EquipmentReservations.Any(er =>
            filter.EquipmentIds.Contains(er.EquipmentId)));
}
```

### 2. Thêm Filter Theo Session/Request

```csharp
if (filter.SessionIds != null && filter.SessionIds.Any())
{
    query = query.Where(x =>
        x.Sessions.Any(s => filter.SessionIds.Contains(s.SessionId)));
}

if (filter.RequestId.HasValue && filter.RequestId > 0)
{
    query = query.Where(x =>
        x.Sessions.Any(s => s.RequestId == filter.RequestId));
}
```

### 3. Thêm Search Text

```csharp
if (!string.IsNullOrWhiteSpace(filter.SearchText))
{
    var search = filter.SearchText.Trim().ToLower();
    
    query = query.Where(x =>
        x.CreatedByMember.FullName.ToLower().Contains(search) ||
        x.EquipmentReservations.Any(er =>
            er.Equipment.EquipmentName.ToLower().Contains(search) ||
            er.Equipment.EquipmentCode.ToLower().Contains(search)));
}
```

### 4. Thêm Filter StartAt/EndAt Range

```csharp
// StartAt range
if (filter.StartAtFrom.HasValue)
{
    query = query.Where(x => x.StartAt >= filter.StartAtFrom);
}

if (filter.StartAtTo.HasValue)
{
    query = query.Where(x => x.StartAt <= filter.StartAtTo);
}

// EndAt range
if (filter.EndAtFrom.HasValue)
{
    query = query.Where(x => x.EndAt >= filter.EndAtFrom);
}

if (filter.EndAtTo.HasValue)
{
    query = query.Where(x => x.EndAt <= filter.EndAtTo);
}
```

### 5. Thêm Sort Options

```csharp
query = filter.SortBy switch
{
    "startAt" => filter.SortDesc 
        ? query.OrderByDescending(x => x.StartAt)
        : query.OrderBy(x => x.StartAt),
    "endAt" => filter.SortDesc
        ? query.OrderByDescending(x => x.EndAt)
        : query.OrderBy(x => x.EndAt),
    _ => query.OrderByDescending(x => x.CreatedAt)
};
```

### 6. Optimize IsTemporarilyCancelled

```csharp
// Thêm computed column trong DB
ALTER TABLE Reservation 
ADD IsTemporarilyCancelled AS (
    CASE 
        WHEN EXISTS (
            SELECT 1 FROM EquipmentReservation 
            WHERE ReservationId = Reservation.ReservationId 
            AND IsTemporarilyCancelled IS NULL
        ) THEN NULL
        WHEN EXISTS (
            SELECT 1 FROM EquipmentReservation 
            WHERE ReservationId = Reservation.ReservationId 
            AND IsTemporarilyCancelled = 1
        ) THEN 1
        ELSE 0
    END
) PERSISTED;

// Index
CREATE INDEX IX_Reservation_IsTemporarilyCancelled 
ON Reservation(IsTemporarilyCancelled);
```

---

**Tài liệu được tạo bởi Kiro AI**
**Ngày:** 2026-05-03
