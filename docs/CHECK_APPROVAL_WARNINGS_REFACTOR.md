# Refactor: CheckApprovalWarningsAsync - Tính Availability Độc Lập

## Vấn đề ban đầu

### Double Counting Issue
Code cũ gọi `SuggestSuitableTeamsAsync` (SessionService) để lấy team suggestions, nhưng method này **ĐÃ TRỪ** sessions có status "sẽ diễn ra" (APPROVED, ASSIGNING, ASSIGNED, ONGOING) rồi.

Sau đó `AdjustTeamAvailabilityAsync` lại trừ thêm lần nữa → **BỊ TRỪ 2 LẦN!**

### Logic phức tạp
- Phụ thuộc vào `SuggestSuitableTeamsAsync` (SessionService)
- Phải điều chỉnh lại kết quả từ SessionService
- Khó maintain và debug

## Giải pháp: Tính toán độc lập

### Nguyên tắc mới
`CheckApprovalWarningsAsync` **TỰ TÍNH TOÁN** availability từ đầu, không phụ thuộc vào SessionService.

### Logic mới

#### 1. Teachers
```csharp
GetAllAvailableTeachersAsync(session)
```
- Lấy tất cả teachers trong hệ thống
- Lọc bỏ teachers có conflict với assignments đã assign
- Trừ số teachers đã bị "reserve" bởi sessions "sẽ diễn ra":
  - **APPROVED** (2)
  - **ASSIGNING** (4)
  - **ASSIGNED** (6)
  - **ONGOING** (8)
- Trừ thẳng theo `TeachersRequired` (không phụ thuộc topic/team)

#### 2. TAs (theo Team)
```csharp
CalculateTeamAvailabilitiesAsync(session, currentTopicIds, allTeams, allocatedTasByTeam)
```
- Lấy teams có topic phù hợp với session
- Trừ TAs đã bị "reserve" bởi sessions "sẽ diễn ra" (APPROVED/ASSIGNING/ASSIGNED/ONGOING):
  - **Nếu session đã có TeamSessions**: Trừ từ teams cụ thể
  - **Nếu session chưa có TeamSessions**: Trừ từ TẤT CẢ teams có topic phù hợp (conservative)
- Trừ TAs đã allocate trong request hiện tại (từ sessions trước)

#### 3. Allocation trong request
- Track teachers đã allocate: `allocatedTeachers`
- Track TAs đã allocate theo team: `allocatedTasByTeam`
- Xử lý tuần tự theo thời gian sessions

## Session Statuses được tính là "sẽ diễn ra"

```csharp
new[] { 
    (short)SessionStatus.Approved,    // 2
    (short)SessionStatus.Assigning,   // 4
    (short)SessionStatus.Assigned,    // 6
    (short)SessionStatus.Ongoing      // 8
}
```

**KHÔNG tính**:
- PENDING (1) - Chưa duyệt
- REJECTED (3) - Từ chối
- ASSIGNMENT_REJECTED (5) - Từ chối phân công
- CANCELLED (7) - Huỷ
- COMPLETED (9) - Hoàn thành

## Files thay đổi

### Service Layer
**STOMS-BE/STOMS.BE/STOMS.Service/Services/Implementations/RequestService.cs**

#### Methods mới:
1. `GetAllAvailableTeachersAsync(Session session)`
   - Tính teachers available (không phụ thuộc SessionService)
   - Trừ sessions "sẽ diễn ra" theo `TeachersRequired`

2. `CalculateTeamAvailabilitiesAsync(Session, HashSet<long> topicIds, List<Team>, Dictionary allocations)`
   - Tính team availabilities từ đầu
   - Trừ sessions "sẽ diễn ra" theo `TasRequired` + topic matching

#### Methods giữ lại:
- `GetSessionTopicIdsAsync` - Lấy topics của session
- `ExtractSessionSkillIds` - Lấy skills của session
- `IsAllocated` - Check member đã allocate chưa
- `CountMatchedSkills` - Đếm skills match
- `HasScheduleConflict` - Check conflict với assignments

#### Methods XÓA:
- ~~`GetTeacherSuggestionsForSessionAsync`~~ → Thay bằng `GetAllAvailableTeachersAsync`
- ~~`AdjustTeamAvailabilityAsync`~~ → Logic merge vào `CalculateTeamAvailabilitiesAsync`
- ~~`ConvertToTeamAvailabilities`~~ → Không cần nữa

### Repository Layer
**STOMS-BE/STOMS.BE/STOMS.Repository/Repositories/Interfaces/ISessionRepository.cs**

#### Method mới:
```csharp
Task<IReadOnlyList<Session>> GetConflictingSessionsByStatusAsync(
    long excludeSessionId,
    DateTime sessionStart,
    DateTime sessionEnd,
    short[] statuses);
```

**STOMS-BE/STOMS.BE/STOMS.Repository/Repositories/Implementations/SessionRepository.cs**
- Implement `GetConflictingSessionsByStatusAsync`
- Giữ lại `GetApprovedConflictingSessionsAsync` (có thể dùng cho mục đích khác)

## Ưu điểm

### 1. Không double counting
Mỗi session chỉ được tính 1 lần duy nhất.

### 2. Logic rõ ràng
- Tự tính toán từ đầu
- Không phụ thuộc SessionService
- Dễ debug và maintain

### 3. Linh hoạt
- Dễ thay đổi danh sách statuses được tính
- Dễ thêm logic mới

### 4. Performance tốt hơn
- Không gọi `SuggestSuitableTeamsAsync` (phức tạp)
- Cache `allTeams` 1 lần cho tất cả sessions
- Ít queries hơn

## Testing checklist

- [ ] Request có 1 session → warnings đúng
- [ ] Request có nhiều sessions trùng giờ → allocation đúng
- [ ] Sessions có topic khác nhau → TAs không bị trừ nhầm
- [ ] Sessions có topic giống nhau → TAs bị trừ đúng
- [ ] Sessions khác đã APPROVED trùng giờ → bị trừ
- [ ] Sessions khác đã ASSIGNED trùng giờ → bị trừ
- [ ] Sessions khác PENDING/CANCELLED trùng giờ → KHÔNG bị trừ
- [ ] Session chưa có TeamSessions → trừ conservative (tất cả teams có topic)
- [ ] Session đã có TeamSessions → trừ chính xác teams đó
