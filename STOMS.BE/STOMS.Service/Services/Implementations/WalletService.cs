using AutoMapper;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;
using STOMS.Repository.UnitOfWork;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Interfaces;

namespace STOMS.Service.Services.Implementations;

public class WalletService : CrudService<Wallet, WalletBM>, IWalletService
{
    private readonly IMapper _mapper;

    public WalletService(IUnitOfWork unitOfWork, IMapper mapper)
        : base(unitOfWork, mapper)
    {
        _mapper = mapper;
    }

    protected override IEntityRepository<Wallet> GetRepository()
        => UnitOfWork.WalletRepository;
}

