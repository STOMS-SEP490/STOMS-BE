# EQUIPMENT CHECK AVAILABILITY - LUỒNG XỬ LÝ

## Endpoint: GET /api/reservations/availability

---

## MỤC ĐÍCH

API này dùng để **kiểm tra thiết bị nào còn available** trong khoảng thời gian cụ thể.

**Use case chính:**
- Manager muốn tạo reservation → cần biết thiết bị nào còn trống
- Kiểm tra thiết bị trước khi đặt
- Tránh conflict với reservations/borrowings khác

---

## VALIDATION & LỖI

### Controller
- Token không hợp lệ → 401 Unauthorized
- Không có role check (tất cả user đã login đều có thể check)

### Service (GetPagedAvailabilityAsync)
- StartAt null → ArgumentException "Giờ đặt không được để trống"
- EndAt null → ArgumentException "Giờ trả không được để trống"
- StartAt >= EndAt → ArgumentException "Giờ trả phải lớn hơn giờ đặt"

---

## LUỒNG XỬ LÝ

```
Client → GET /api/reservations/availability?startAt=2026-05-10T08:00:00&endAt=2026-05-10T12:00:00&pageNumber=1&pageSize=10
         ↓
Controller:
  - Kiểm tra token hợp lệ
  - Map request → filter
         ↓
Service: GetPagedAvailabilityAsync(filter, pageNumber, pageSize)
         ↓
1. Validate Required:
   - StartAt không null
   - EndAt không null
   - EndAt > StartAt
         ↓
2. Lấy base query (tất cả equipments)
         ↓
3. Áp dụng filters (optional):
   - Statuses (Available, Borrowed, etc.)
   - CategoryIds
   - EquipmentName (contains)
   - EquipmentCode (contains)
         ↓
4. Filter KHÔNG có Reservation Overlap:
   - Loại bỏ equipments đang có reservation active
   - Reservation.StartAt < filter.EndAt
   - Reservation.EndAt > filter.StartAt
   - IsTemporarilyCancelled != true
         ↓
5. Filter KHÔNG có Borrowing Overlap:
   - Loại bỏ equipments đang được mượn
   - Borrowing.Status = Borrowed
   - Borrowing.CheckinAt < filter.EndAt
   - Borrowing.ReturnedDueDate > filter.StartAt
         ↓
6. Count tổng số items (sau khi filter)
         ↓
7. Áp dụng pagination:
   - OrderBy(Status), ThenBy(EquipmentName)
   - Skip((pageNumber - 1) * pageSize)
   - Take(pageSize)
         ↓
8. Select equipment data với category info
         ↓
9. Build PagedResult
         ↓
Response: 200 OK với danh sách equipments available
```

---

## CHI TIẾT XỬ LÝ

### 1. Validate Time Range

**Logic:**
```csharp
if (!filter.StartAt.HasValue)
    throw new ArgumentException("Giờ đặt không được để trống");

if (!filter.EndAt.HasValue)
    throw new ArgumentException("Giờ trả không được để trống");

if (filter.StartAt >= filter.EndAt)
    throw new ArgumentException("Giờ trả phải lớn hơn giờ đặt");
```

**Ý nghĩa:**
- StartAt và EndAt là bắt buộc
- EndAt phải > StartAt (không cho phép =)

### 2. Filter Statuses

**Logic:**
```csharp
if (filter.Statuses != null && filter.Statuses.Any())
{
    var statusValues = new List<short>();

    foreach (var s in filter.Statuses)
    {
        if (string.IsNullOrWhiteSpace(s))
            continue;

        // Parse số: "1", "2"
        if (short.TryParse(s, out var num))
        {
            statusValues.Add(num);
            continue;
        }

        // Parse enum: "Available", "Borrowed"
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
```

**Ý nghĩa:**
- Hỗ trợ 2 format: số (1, 2) hoặc tên enum (Available, Borrowed)
- Case-insensitive
- Có thể chọn nhiều status cùng lúc

**Equipment Status:**
- 1: Available (Sẵn sàng)
- 2: Borrowed (Đang mượn)
- 3: Damaged (Hỏng)
- 4: Lost (Mất)
- 5: Unavailable (Không khả dụng)

**Ví dụ:**
```
statuses=Available&statuses=Borrowed
→ Lấy equipments có status = 1 hoặc 2
```

### 3. Filter CategoryIds

**Logic:**
```csharp
if (filter.CategoryIds != null && filter.CategoryIds.Any())
{
    query = query.Where(e => filter.CategoryIds.Contains(e.CategoryId));
}
```

**Ý nghĩa:**
- Lọc theo danh mục thiết bị
- Có thể chọn nhiều categories cùng lúc

**Ví dụ:**
```
categoryIds=1&categoryIds=2
→ Lấy equipments thuộc category 1 hoặc 2
```

### 4. Filter EquipmentName

**Logic:**
```csharp
if (!string.IsNullOrWhiteSpace(filter.EquipmentName))
{
    var name = filter.EquipmentName.Trim().ToLower();
    query = query.Where(e => e.EquipmentName.ToLower().Contains(name));
}
```

**Ý nghĩa:**
- Search theo tên thiết bị
- Contains (không phải exact match)
- Case-insensitive

**Ví dụ:**
```
equipmentName=máy chiếu
→ Lấy equipments có tên chứa "máy chiếu"
```

### 5. Filter EquipmentCode

**Logic:**
```csharp
if (!string.IsNullOrWhiteSpace(filter.EquipmentCode))
{
    var code = filter.EquipmentCode.Trim().ToLower();
    query = query.Where(e => e.EquipmentCode.ToLower().Contains(code));
}
```

**Ý nghĩa:**
- Search theo mã thiết bị
- Contains (không phải exact match)
- Case-insensitive

**Ví dụ:**
```
equipmentCode=EQ001
→ Lấy equipments có mã chứa "EQ001"
```

### 6. Filter Reservation Overlap (QUAN TRỌNG)

**Logic:**
```csharp
query = query.Where(e =>
    !e.EquipmentReservations.Any(er =>
        er.IsTemporarilyCancelled != true &&
        er.Reservation.StartAt < filter.EndAt &&
        er.Reservation.EndAt > filter.StartAt));
```

**Ý nghĩa:**
- Loại bỏ equipments đang có reservation trong khoảng thời gian
- Chỉ check reservations active (IsTemporarilyCancelled != true)
- Overlap logic: StartAt < filter.EndAt AND EndAt > filter.StartAt

**Overlap Logic:**
```
Reservation: [--------]
Filter:           [--------]
→ Overlap (Reservation.StartAt < filter.EndAt && Reservation.EndAt > filter.StartAt)

Reservation: [--------]
Filter:                  [--------]
→ Không overlap (Reservation.EndAt <= filter.StartAt)

Reservation:                  [--------]
Filter:      [--------]
→ Không overlap (Reservation.StartAt >= filter.EndAt)
```

**Ví dụ:**

**Scenario 1: Không overlap**
```
Reservation: 08:00 - 10:00
Filter:      10:00 - 12:00
→ Equipment available (10:00 = 10:00, không overlap)
```

**Scenario 2: Overlap**
```
Reservation: 08:00 - 11:00
Filter:      10:00 - 12:00
→ Equipment KHÔNG available (11:00 > 10:00, overlap)
```

**Scenario 3: Reservation bị cancel**
```
Reservation: 08:00 - 11:00 (IsTemporarilyCancelled = true)
Filter:      10:00 - 12:00
→ Equipment available (reservation bị cancel, không tính)
```

### 7. Filter Borrowing Overlap (QUAN TRỌNG)

**Logic:**
```csharp
query = query.Where(e =>
    !e.EquipmentBorrowings.Any(b =>
        b.Status == (short)EquipmentBorrowingStatus.Borrowed &&
        b.CheckinAt < filter.EndAt &&
        b.Borrowing.ReturnedDueDate > filter.StartAt));
```

**Ý nghĩa:**
- Loại bỏ equipments đang được mượn trong khoảng thời gian
- Chỉ check borrowings có status = Borrowed
- Overlap logic: CheckinAt < filter.EndAt AND ReturnedDueDate > filter.StartAt

**Borrowing Status:**
- Borrowed: Đang mượn (chưa trả)
- Returned: Đã trả

**Ví dụ:**

**Scenario 1: Không overlap**
```
Borrowing: 08:00 - 10:00 (ReturnedDueDate)
Filter:    10:00 - 12:00
→ Equipment available (10:00 = 10:00, không overlap)
```

**Scenario 2: Overlap**
```
Borrowing: 08:00 - 11:00 (ReturnedDueDate)
Filter:    10:00 - 12:00
→ Equipment KHÔNG available (11:00 > 10:00, overlap)
```

**Scenario 3: Borrowing đã trả**
```
Borrowing: 08:00 - 11:00 (Status = Returned)
Filter:    10:00 - 12:00
→ Equipment available (đã trả, không tính)
```

### 8. Sorting

**Logic:**
```csharp
var items = await query
    .OrderBy(e => e.Status)
    .ThenBy(e => e.EquipmentName)
    .Skip((pageNumber - 1) * pageSize)
    .Take(pageSize)
    .ToListAsync();
```

**Ý nghĩa:**
- Sắp xếp theo Status trước (Available trước, Borrowed sau)
- Sau đó sắp xếp theo EquipmentName (A-Z)

**Thứ tự:**
1. Available equipments (Status = 1)
2. Borrowed equipments (Status = 2)
3. Damaged equipments (Status = 3)
4. Lost equipments (Status = 4)
5. Unavailable equipments (Status = 5)

### 9. Select Data

**Chỉ select các fields cần thiết:**
- EquipmentId, CategoryId
- EquipmentName, EquipmentCode
- Status, ImgLink
- CreatedAt, SponsoredBy
- Description, HandoverMinute
- Category (CategoryId, CategoryName)

**Lợi ích:**
- Giảm dữ liệu truyền tải
- Tăng performance
- Không load các related entities không cần thiết

---

## VẤN ĐỀ CẦN LƯU Ý

### 1. Không Check Equipment Status Mặc Định

**Hiện tại:**
- Không filter status mặc định
- Có thể trả về equipments Damaged, Lost, Unavailable

**Vấn đề:**
- User có thể thấy equipments không thể đặt
- Gây confusion

**Khuyến nghị:**
```csharp
// Nếu không truyền statuses, mặc định chỉ lấy Available
if (filter.Statuses == null || !filter.Statuses.Any())
{
    query = query.Where(e => e.Status == (short)EquipmentStatus.Available);
}
```

### 2. Overlap Logic

**Vấn đề:**
- Overlap logic có thể khó hiểu
- StartAt < EndAt AND EndAt > StartAt

**Giải thích:**
```
A.StartAt < B.EndAt AND A.EndAt > B.StartAt
→ A và B overlap

Ví dụ:
A: [08:00 - 10:00]
B: [09:00 - 11:00]
→ 08:00 < 11:00 (true) AND 10:00 > 09:00 (true)
→ Overlap

A: [08:00 - 10:00]
B: [10:00 - 12:00]
→ 08:00 < 12:00 (true) AND 10:00 > 10:00 (false)
→ Không overlap
```

### 3. IsTemporarilyCancelled != true

**Logic:**
```csharp
er.IsTemporarilyCancelled != true
```

**Ý nghĩa:**
- Chỉ check reservations active
- IsTemporarilyCancelled = null hoặc false → active
- IsTemporarilyCancelled = true → cancelled, không tính

**Lưu ý:**
- null != true → true (active)
- false != true → true (active)
- true != true → false (cancelled)

### 4. Performance với Overlap Check

**Vấn đề:**
- Overlap check dùng Any trong WHERE
- Có thể chậm với dữ liệu lớn

**Giải pháp:**
- Index trên StartAt, EndAt
- Index trên CheckinAt, ReturnedDueDate
- Hoặc denormalize data

### 5. Không Có Buffer Time

**Hiện tại:**
- Không có buffer time giữa các reservations/borrowings
- Equipment có thể được đặt liên tục không có khoảng trống

**Vấn đề:**
- Không có thời gian chuẩn bị, kiểm tra thiết bị
- Không có thời gian di chuyển thiết bị

**Khuyến nghị:**
```csharp
// Thêm buffer time (ví dụ 30 phút)
var bufferMinutes = 30;

query = query.Where(e =>
    !e.EquipmentReservations.Any(er =>
        er.IsTemporarilyCancelled != true &&
        er.Reservation.StartAt.AddMinutes(-bufferMinutes) < filter.EndAt &&
        er.Reservation.EndAt.AddMinutes(bufferMinutes) > filter.StartAt));
```

### 6. Không Validate StartAt >= Now

**Hiện tại:**
- Không check StartAt >= now
- Có thể check availability cho quá khứ

**Khuyến nghị:**
```csharp
var now = VietnamTimeHelper.Now();

if (filter.StartAt < now)
    throw new ArgumentException("Giờ đặt phải >= hiện tại");
```

### 7. Không Có Max Range

**Hiện tại:**
- Không giới hạn khoảng thời gian
- Có thể check availability cho 1 năm

**Khuyến nghị:**
```csharp
var maxDays = 30;
var range = (filter.EndAt.Value - filter.StartAt.Value).TotalDays;

if (range > maxDays)
    throw new ArgumentException($"Khoảng thời gian tối đa là {maxDays} ngày");
```

---

## RESPONSE EXAMPLES

### Request - Check Availability Cơ Bản

```http
GET /api/reservations/availability?startAt=2026-05-10T08:00:00&endAt=2026-05-10T12:00:00&pageNumber=1&pageSize=10
Authorization: Bearer {token}
```

### Request - Check Với Filters

```http
GET /api/reservations/availability?startAt=2026-05-10T08:00:00&endAt=2026-05-10T12:00:00&statuses=Available&categoryIds=1&equipmentName=máy chiếu&pageNumber=1&pageSize=10
Authorization: Bearer {token}
```

### Response Success (200 OK)

```json
{
  "pageNumber": 1,
  "pageSize": 10,
  "totalItems": 5,
  "totalPages": 1,
  "items": [
    {
      "equipmentId": 1,
      "categoryId": 1,
      "category": {
        "categoryId": 1,
        "categoryName": "Thiết bị chiếu"
      },
      "equipmentName": "Máy chiếu Epson EB-X05",
      "equipmentCode": "EQ001",
      "status": 1,
      "imgLink": "https://...",
      "createdAt": "2026-01-01T00:00:00",
      "sponsoredBy": "Công ty ABC",
      "description": "Máy chiếu độ phân giải HD",
      "handoverMinute": "https://..."
    },
    {
      "equipmentId": 3,
      "categoryId": 1,
      "category": {
        "categoryId": 1,
        "categoryName": "Thiết bị chiếu"
      },
      "equipmentName": "Máy chiếu Sony VPL-DX221",
      "equipmentCode": "EQ003",
      "status": 1,
      "imgLink": "https://...",
      "createdAt": "2026-01-01T00:00:00",
      "sponsoredBy": "Công ty XYZ",
      "description": "Máy chiếu độ sáng cao",
      "handoverMinute": "https://..."
    }
  ]
}
```

### Response Error - Missing StartAt (400 Bad Request)

```json
{
  "message": "Giờ đặt không được để trống"
}
```

### Response Error - Invalid Time Range (400 Bad Request)

```json
{
  "message": "Giờ trả phải lớn hơn giờ đặt"
}
```

---

## USE CASES

### Use Case 1: Check Availability Trước Khi Tạo Reservation

**Tình huống:**
- Manager muốn tạo reservation cho session
- Cần biết thiết bị nào còn trống

**Request:**
```
GET /api/reservations/availability?startAt=2026-05-10T08:00:00&endAt=2026-05-10T12:00:00&pageNumber=1&pageSize=20
```

**Kết quả:**
- Danh sách equipments available trong khoảng thời gian
- Không có reservation/borrowing conflict

### Use Case 2: Check Availability Theo Category

**Tình huống:**
- Manager cần máy chiếu cho session
- Chỉ muốn xem máy chiếu available

**Request:**
```
GET /api/reservations/availability?startAt=2026-05-10T08:00:00&endAt=2026-05-10T12:00:00&categoryIds=1&pageNumber=1&pageSize=10
```

**Kết quả:**
- Chỉ máy chiếu (category 1) available

### Use Case 3: Search Equipment Cụ Thể

**Tình huống:**
- Manager muốn đặt máy chiếu Epson
- Search theo tên

**Request:**
```
GET /api/reservations/availability?startAt=2026-05-10T08:00:00&endAt=2026-05-10T12:00:00&equipmentName=Epson&pageNumber=1&pageSize=10
```

**Kết quả:**
- Chỉ equipments có tên chứa "Epson" và available

### Use Case 4: Check Availability Cho Nhiều Ngày

**Tình huống:**
- Manager cần thiết bị cho cả tuần
- Check availability cho 5 ngày

**Request:**
```
GET /api/reservations/availability?startAt=2026-05-10T08:00:00&endAt=2026-05-15T17:00:00&pageNumber=1&pageSize=20
```

**Kết quả:**
- Equipments available trong cả 5 ngày
- Không có conflict với bất kỳ reservation/borrowing nào

---

## KHUYẾN NGHỊ CẢI THIỆN

### 1. Filter Status Mặc Định

```csharp
// Nếu không truyền statuses, mặc định chỉ lấy Available
if (filter.Statuses == null || !filter.Statuses.Any())
{
    query = query.Where(e => e.Status == (short)EquipmentStatus.Available);
}
```

### 2. Validate StartAt >= Now

```csharp
var now = VietnamTimeHelper.Now();

if (filter.StartAt < now)
    throw new ArgumentException($"Giờ đặt phải >= hiện tại ({now:dd/MM/yyyy HH:mm})");
```

### 3. Thêm Max Range

```csharp
var maxDays = 30;
var range = (filter.EndAt.Value - filter.StartAt.Value).TotalDays;

if (range > maxDays)
    throw new ArgumentException($"Khoảng thời gian tối đa là {maxDays} ngày");
```

### 4. Thêm Buffer Time

```csharp
// Thêm buffer time từ Equipment.HandoverMinute hoặc mặc định 30 phút
var bufferMinutes = 30;

query = query.Where(e =>
    !e.EquipmentReservations.Any(er =>
        er.IsTemporarilyCancelled != true &&
        er.Reservation.StartAt.AddMinutes(-bufferMinutes) < filter.EndAt &&
        er.Reservation.EndAt.AddMinutes(bufferMinutes) > filter.StartAt));
```

### 5. Thêm Conflict Info

```csharp
// Thêm thông tin về conflicts (optional)
public class EquipmentAvailabilityBM : EquipmentBM
{
    public List<ConflictInfo> Conflicts { get; set; }
}

public class ConflictInfo
{
    public string Type { get; set; } // "Reservation" hoặc "Borrowing"
    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }
}
```

### 6. Optimize Performance

```csharp
// Index
CREATE INDEX IX_EquipmentReservation_Overlap 
ON EquipmentReservation(EquipmentId, IsTemporarilyCancelled)
INCLUDE (ReservationId);

CREATE INDEX IX_Reservation_Time 
ON Reservation(StartAt, EndAt);

CREATE INDEX IX_EquipmentBorrowing_Overlap 
ON EquipmentBorrowing(EquipmentId, Status)
INCLUDE (BorrowingId, CheckinAt);

CREATE INDEX IX_Borrowing_Time 
ON Borrowing(ReturnedDueDate);
```

### 7. Thêm Response Metadata

```csharp
public class AvailabilityResponse
{
    public PagedResult<EquipmentBM> Equipments { get; set; }
    public AvailabilityMetadata Metadata { get; set; }
}

public class AvailabilityMetadata
{
    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }
    public int TotalAvailable { get; set; }
    public int TotalUnavailable { get; set; }
    public string Message { get; set; }
}
```

---

**Tài liệu được tạo bởi Kiro AI**
**Ngày:** 2026-05-03
