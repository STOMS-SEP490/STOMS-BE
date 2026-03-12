using AutoMapper;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;
using STOMS.Repository.UnitOfWork;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Interfaces;

namespace STOMS.Service.Services.Implementations;

public class ExpenseService : CrudService<Expense, ExpenseBM>, IExpenseService
{
    private readonly IMapper _mapper;

    public ExpenseService(IUnitOfWork unitOfWork, IMapper mapper)
        : base(unitOfWork, mapper)
    {
        _mapper = mapper;
    }

    protected override IEntityRepository<Expense> GetRepository()
        => UnitOfWork.ExpenseRepository;
}

