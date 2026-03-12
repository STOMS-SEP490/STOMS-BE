using STOMS.Repository.Models;

namespace STOMS.Repository.Repositories.Interfaces;

public interface IDashboardRepository
{
    Task<(int TotalUsers, int ActiveUsers, int LockedUsers, int ManagerUsers, int LoggedInTodayUsers)>
        GetUsersSummaryAsync(DateTime dayStart, DateTime dayEndExclusive, long managerRoleId);

    Task<IReadOnlyList<(long RoleId, string RoleName, int UserCount)>> GetUserRoleDistributionAsync();

    Task<(IReadOnlyList<Assignment> Items, int Total)>
       GetUserTeachingHistoryAssignmentsPagedAsync(
           long memberId,
           string? keyword,
           DateTime? from,
           DateTime? toExclusive,
           short? sessionStatus,
           string? staffRole,
           bool? isOnline,
           int pageNumber,
           int pageSize);

    Task<IReadOnlyList<(
      long SessionId,
      DateTime StartAt,
      DateTime EndAt,
      short SessionStatus,
      bool HasCompletedAttendance,
      decimal ContractAmount
  )>> GetUserWorkloadSessionsAsync(
      long memberId,
      DateTime startAtInclusive,
      DateTime endAtExclusive);

    Task<(List<Attendance> Items, int Total)> GetUserAttendanceHistoryPagedAsync(
    long memberId,
    string? keyword,
    DateTime? from,
    DateTime? toExclusive,
    bool? missingCheckin,
    bool? missingCheckout,
    int pageNumber,
    int pageSize);

    Task<List<(long TeamId, string TeamName, int TotalMembers, int ActiveMembers, int TotalSessions, int CompletedSessions, int CanceledSessions, int UpcomingSessions, double TotalTeachingHours)>> GetTeamStatisticsRawAsync(
    long? teamId,
    string? keyword,
    DateTime? from,
    DateTime? toExclusive);

    Task<List<(long TopicId, string TopicName, int TeamCount)>>
        GetTopicDistributionRawAsync();

    Task<(int TotalEquipment, int Available, int Borrowed, int Damaged, int Lost, int Unavailable)> GetEquipmentStatisticsRawAsync();
    Task<List<(long CategoryId, string CategoryName, int TotalEquipment)>>GetEquipmentCategoryDistributionRawAsync();

    Task<(int TotalCourses, int ActiveCourses, int TotalSubjects, int TotalSubjectSessions)>GetCourseSummaryRawAsync();
    Task<List<(long TopicId, string TopicName, int TotalSubjects)>>GetSubjectTopicDistributionRawAsync();

    Task<List<int>> GetSessionCountPerSubjectAsync();
    Task<List<(long CourseId, string CourseName, string CourseCode, int TotalEnrollments)>>GetPopularCoursesRawAsync();
}

