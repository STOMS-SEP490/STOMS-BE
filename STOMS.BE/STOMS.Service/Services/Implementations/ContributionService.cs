using AutoMapper;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;
using STOMS.Repository.UnitOfWork;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Interfaces;

namespace STOMS.Service.Services.Implementations;

public class ContributionService : CrudService<Contribution, ContributionBM>, IContributionService
{
    private readonly IMapper _mapper;

    public ContributionService(IUnitOfWork unitOfWork, IMapper mapper)
        : base(unitOfWork, mapper)
    {
        _mapper = mapper;
    }

    protected override IEntityRepository<Contribution> GetRepository()
        => UnitOfWork.ContributionRepository;
}

