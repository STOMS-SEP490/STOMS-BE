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
    }
}
