using STOMS.Repository.Models;

namespace STOMS.Repository.Repositories.Interfaces;

public interface IExpenseRepository : IEntityRepository<Expense>
{
    Task<(IReadOnlyList<Expense> Items, int Total)> GetPagedWithDetailsAsync(
        Expense? filter,
           DateTime? startAt,
            DateTime? endAt,
        int pageNumber,
        int pageSize);
}

