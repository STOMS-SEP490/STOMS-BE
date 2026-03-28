using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Common;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Interfaces
{
    public interface ISessionService : ICrudService<SessionBM>
    {
        Task<IReadOnlyList<SuitableTeamSuggestionBM>?> SuggestSuitableTeamsAsync(long sessionId);

        Task<PagedResult<SessionBM>> GetSessionsForMemberWithContractFilterAsync(
    long memberId,
    bool? hasContract,
    int pageNumber,
    int pageSize);

        Task<IReadOnlyList<SessionBM>> GetByTeamIdAsync(long teamId);

        Task<IReadOnlyList<SessionBM>> GetByRequestAndTeamAsync(long requestId, long teamId);

        Task<IReadOnlyList<SessionBM>> GetByRequestAndMemberAsync(long requestId, long memberId);

        Task<SessionBM?> GetDetailsByIdAsync(long id, long memberId, long? roleId);
        Task CancelSessionsAsync(CancelSessionsBM request, long memberId);

        Task<PagedResult<SessionBM>> GetPublishedSessionsForManagerAsync(
            int pageNumber,
            int pageSize);

        Task<PagedResult<SessionBM>> GetPublishedSessionsForTeamLeaderAsync(
            long leaderMemberId,
            int pageNumber,
            int pageSize);

        Task<PagedResult<SessionBM>> GetPagedFilteredWithExtrasAsync(
            SessionBM filter,
            int pageNumber,
            int pageSize);
    }
}
