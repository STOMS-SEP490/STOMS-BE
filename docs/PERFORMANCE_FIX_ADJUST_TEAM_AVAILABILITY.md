# Performance Fix: AdjustTeamAvailabilityAsync

## Vấn đề

Trong method `AdjustTeamAvailabilityAsync`, khi xử lý sessions đã approve nhưng chưa có `TeamSessions`, code đang gọi:

```csharp
var potentialTeams = await UnitOfWork.TeamRepository.GetTeamsWithMembersAndSkillsAsync(null);
```

**TRONG VÒNG LẶP `foreach`** → Rất chậm nếu có nhiều approved sessions trùng giờ.

## Giải pháp

### 1. Cache danh sách teams

Thay vì query trong vòng lặp, sử dụng **lazy loading** với cache:

```csharp
// Cache danh sách tất cả teams (để tránh query trong vòng lặp)
List<Team>? allTeamsCache = null;

foreach (var approvedSession in approvedConflictingSessions)
{
    // ... logic khác ...
    
    if (approvedSession.TeamSessions == null || !approvedSession.TeamSessions.Any())
    {
        // Lazy load teams chỉ khi cần (chỉ 1 lần duy nhất)
        if (allTeamsCache == null)
        {
            allTeamsCache = (await UnitOfWork.TeamRepository.GetTeamsWithMembersAndSkillsAsync(null))
                .ToList();
        }

        var potentialTeamIds = allTeamsCache
            .Where(t => t.TeamTopics != null && 
                        t.TeamTopics.Any(tt => approvedTopicIds.Contains(tt.TopicId)))
            .Select(t => t.TeamId)
            .ToList();
        
        // ... trừ TAs ...
    }
}
```

### 2. Kết quả

- **Trước**: N queries (N = số approved sessions chưa có TeamSessions)
- **Sau**: Tối đa 1 query (chỉ khi có ít nhất 1 session chưa có TeamSessions)

## Logic xử lý TAs từ sessions đã approve

### Case 1: Session đã có TeamSessions
→ Trừ TAs từ **teams cụ thể** đã được assign

### Case 2: Session chưa có TeamSessions
→ Trừ TAs từ **TẤT CẢ teams có topic phù hợp** (conservative approach)

**Lý do**: Không biết team nào sẽ được assign, nên phải giả định worst case là bất kỳ team nào có topic phù hợp đều có thể bị dùng.

## Files thay đổi

- `STOMS-BE/STOMS.BE/STOMS.Service/Services/Implementations/RequestService.cs`
  - Method: `AdjustTeamAvailabilityAsync`
  - Thêm cache `allTeamsCache` với lazy loading

## Lưu ý

- Cache chỉ được load **1 lần duy nhất** trong toàn bộ vòng lặp
- Sử dụng `List<Team>?` với null check để implement lazy loading
- Không thay đổi logic nghiệp vụ, chỉ optimize performance
