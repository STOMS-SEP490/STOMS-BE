using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Common;

namespace STOMS.Service.Services.Interfaces;

public interface IDashboardService
{
    Task<DashboardUsersSummaryBM> GetUsersSummaryAsync();

    Task<IReadOnlyList<DashboardUserRoleDistributionBM>> GetUserRoleDistributionAsync();

    Task<DashboardUsersOverviewBM> GetUsersOverviewAsync();

    Task<PagedResult<DashboardTeachingHistoryItemBM>> GetUserTeachingHistoryAsync(
              long memberId,
              string? keyword,
              DateTime? from,
              DateTime? toExclusive,
              string? sessionStatus,
              string? staffRole,
              bool? isOnline,
              int pageNumber,
              int pageSize);

    Task<DashboardUserWorkloadBM> GetUserWorkloadAsync(
        long memberId,
        string? range,
        DateTime? from,
        DateTime? to);

    Task<PagedResult<DashboardAttendanceHistoryItemBM>> GetUserAttendanceHistoryAsync(
    long memberId,
    string? keyword,
    DateTime? from,
    DateTime? toExclusive,
    bool? missingCheckin,
    bool? missingCheckout,
    int pageNumber,
    int pageSize);

    Task<PagedResult<DashboardTeamStatisticsBM>> GetTeamStatisticsAsync(
    long? teamId,
    string? keyword,
    DateTime? from,
    DateTime? toExclusive,
    int pageNumber,
    int pageSize);
    Task<List<DashboardTeamTopicDistributionBM>> GetTopicDistributionAsync();

    Task<DashboardEquipmentStatisticsBM> GetEquipmentStatisticsAsync();
    Task<List<DashboardEquipmentCategoryDistributionBM>> GetEquipmentCategoryDistributionAsync();
    Task<DashboardCourseSummaryBM> GetCourseSummaryAsync();
    Task<List<DashboardSubjectTopicDistributionBM>>GetSubjectTopicDistributionAsync();

    Task<DashboardSubjectSessionStatisticsBM> GetSubjectSessionStatisticsAsync();
    Task<List<DashboardPopularCourseBM>> GetPopularCoursesAsync();

    Task<DashboardEventSummaryBM> GetEventSummaryAsync();

    Task<List<DashboardEventStatusDistributionBM>>GetEventStatusDistributionAsync();
    Task<DashboardEventSessionStatisticsBM> GetEventSessionStatisticsAsync();
    Task<PagedResult<DashboardUpcomingEventBM>> GetUpcomingEventsAsync(
    string? keyword,
    DateOnly? fromDate,
    DateOnly? toDate,
    int pageNumber,
    int pageSize);
    Task<DashboardContractSummaryBM> GetContractSummaryAsync();
    Task<DashboardContractValueStatisticsBM> GetContractValueStatisticsAsync();

    Task<DashboardMemberContractSummaryBM> GetMemberContractsAsync(long memberId, DashboardMemberContractBM request);
    Task<DashboardSkillStatisticsBM> GetSkillStatisticsAsync();

    Task<List<DashboardWalletSummaryBM>> GetWalletSummaryAsync(DashboardWalletBMRequest request);

    Task<List<DashboardWalletMetricsBM>> GetWalletMetricsAsync(DashboardWalletBMRequest request);

    Task<List<DashboardWalletTopContributorsResultBM>>GetWalletTopContributorsAsync(DashboardWalletTopContributorsBM request);
    Task<DashboardRequestSummaryBM> GetRequestSummaryAsync(DashboardSessionRequestBM request);
    Task<DashboardSessionSummaryBM> GetSessionSummaryAsync(DashboardSessionRequestBM request);
    Task<byte[]> ExportDashboardAsync(long exportedByMemberId, DateTime? startAt, DateTime? endAt, IReadOnlyCollection<int> sheetTypes);
    
 }

