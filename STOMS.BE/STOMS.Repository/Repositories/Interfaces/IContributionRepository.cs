using STOMS.Repository.Models;

namespace STOMS.Repository.Repositories.Interfaces;

public interface IContributionRepository : IEntityRepository<Contribution>
{
    Task<List<Contribution>> GetContributionsForExportAsync(DateTime? startAt, DateTime? endAt);
}

