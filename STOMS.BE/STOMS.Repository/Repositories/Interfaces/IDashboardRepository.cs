using Microsoft.EntityFrameworkCore;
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
      short AssignmentStatus,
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

    Task<(int TotalEvents, int ActiveEvents, int TotalSessions, int UpcomingEvents)> GetEventSummaryAsync();
    Task<List<(string Status, int TotalEvents)>> GetEventStatusDistributionRawAsync();
    Task<List<int>> GetSessionCountPerEventAsync();

    Task<(List<Request> Requests, int TotalItems)> GetUpcomingEventRequestsAsync(
    string? keyword,
    DateOnly currentDate,
    DateOnly? fromDate,
    DateOnly? toDate,
    int pageNumber,
    int pageSize);

    Task<(int TotalContracts, int PaidContracts, int UnpaidContracts)> GetContractSummaryAsync();
    Task<(decimal TotalValue, decimal HighestValue, decimal LowestValue, int TotalContracts)> GetContractValueStatisticsAsync();
    Task<(int totalContracts,
                      int paidContracts,
                      int unpaidContracts,
                      decimal paidValue,
                      decimal unpaidValue)> GetMemberContractSummaryAsync(long memberId);
    Task<(List<Contract> Items, int TotalItems)>GetMemberContractsAsync(long memberId, string? keyword, DateTime? fromDate, DateTime? toDate, int pageNumber, int pageSize);
    Task<(int TotalSkills, int ActiveSkills, int MembersWithSkill, int TotalMemberSkills)> GetSkillStatisticsSummaryAsync();
    Task<List<(long SkillId, string SkillName, int MemberCount)>> GetSkillDistributionAsync();
    Task<List<Wallet>> GetWalletsWithTransactionsAsync(long? walletId);
    Task<List<Transaction>> GetWalletTransactionsAsync(long? walletId,DateTime start, DateTime end);

    Task<(decimal TotalContribution, decimal TotalExpense)>GetWalletMetricsAsync(long? walletId, DateTime start, DateTime end);
    Task<List<Transaction>> GetContributionTransactionsAsync(
    long? walletId,
    DateTime from,
    DateTime to);

    Task<(int TotalRequests,
                    int PendingRequests,
                    int RejectedRequests,
                    int ApprovedRequests,
                    int AssigningRequests,
                    int PublishedRequests,
                    int CompletedRequests,
                    int CancelledRequests)> GetRequestSummaryAsync(DateTime from, DateTime to);

    Task<(int TotalSessions,
                   int PendingSessions,
                   int ApprovedSessions,
                   int RejectedSessions,
                   int AssigningSessions,
                   int AssignmentRejectedSessions,
                   int AssignedSessions,
                   int CancelledSessions,
                   int OngoingSessions,
                   int CompletedSessions)> GetSessionSummaryAsync(DateTime? fromDate, DateTime? toDate);
}

