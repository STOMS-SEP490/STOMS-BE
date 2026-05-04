using AutoMapper;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;
using STOMS.Repository.UnitOfWork;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Common;
using STOMS.Service.Services.Helpers;
using STOMS.Service.Services.Interfaces;
using System;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Implementations;

public class WalletService : CrudService<Wallet, WalletBM>, IWalletService
{
    private readonly IMapper _mapper;
    private readonly IUnitOfWork _unitOfWork;

    public WalletService(IUnitOfWork unitOfWork, IMapper mapper)
        : base(unitOfWork, mapper)
    {
        _mapper = mapper;
        _unitOfWork = unitOfWork;
    }

    protected override IEntityRepository<Wallet> GetRepository()
        => UnitOfWork.WalletRepository;

    public override async Task<PagedResult<WalletBM>> GetPagedFilteredAsync(
        WalletBM filter, int pageNumber, int pageSize)
    {
        if (pageNumber <= 0) pageNumber = 1;
        if (pageSize <= 0) pageSize = 10;
        return await base.GetPagedFilteredAsync(filter, pageNumber, pageSize);
    }

    public async Task<WalletDetailBM?> GetDetailAsync(long id)
    {
        var entity = await _unitOfWork.WalletRepository.GetByIdWithDetailsAsync(id);
        if (entity == null)
            return null;

        var baseBm = _mapper.Map<WalletBM>(entity);

        var detail = new WalletDetailBM
        {
            WalletId = baseBm.WalletId,
            MemberId = baseBm.MemberId,
            WalletName = baseBm.WalletName,
            Balance = baseBm.Balance,
            Description = baseBm.Description,
            CreatedAt = baseBm.CreatedAt,
            UpdatedAt = baseBm.UpdatedAt,
            Member = baseBm.Member,
        };

        // Map transactions và cắt vòng lặp: mỗi tx không trả Wallet.
        var txItems = entity.Transactions == null
            ? null
            : _mapper.Map<IReadOnlyList<TransactionBM>>(entity.Transactions);

        if (txItems != null)
        {
            foreach (var tx in txItems)
                tx.Wallet = null;
        }

        detail.TransactionItems = txItems;
        return detail;
    }

    public async Task<WalletBM> CreateForMemberAsync(
        long memberId,
        string walletName,
        string? description)
    {
        if (memberId <= 0)
            throw new ArgumentException("MemberId không hợp lệ.");

        if (string.IsNullOrWhiteSpace(walletName))
            throw new ArgumentException("WalletName không được để trống.");

        var member = await UnitOfWork.MemberRepository.GetByIdAsync(memberId, trackChanges: false);
        if (member == null)
            throw new ArgumentException("Member không tồn tại.");

        var now = VietnamTimeHelper.Now();

        var wallet = new Wallet
        {
            MemberId = memberId,
            WalletName = walletName.Trim(),
            Balance = 0m,
            Description = description?.Trim(),
            CreatedAt = now,
            UpdatedAt = now
        };

        await UnitOfWork.WalletRepository.AddAsync(wallet);
        await UnitOfWork.SaveChangesAsync();

        return _mapper.Map<WalletBM>(wallet);
    }

    public async Task<WalletBM?> UpdateForAuthorizedAsync(
        long walletId,
        long memberId,
        bool isManager,
        string walletName,
        string? description)
    {
        if (walletId <= 0)
            throw new ArgumentException("WalletId không hợp lệ.");
        if (memberId <= 0)
            throw new ArgumentException("MemberId không hợp lệ.");
        if (string.IsNullOrWhiteSpace(walletName))
            throw new ArgumentException("WalletName không được để trống.");

        var wallet = await UnitOfWork.WalletRepository.GetByIdAsync(walletId, trackChanges: true);
        if (wallet == null)
            return null;

        if (!isManager && wallet.MemberId != memberId)
            throw new UnauthorizedAccessException("Bạn không có quyền cập nhật quỹ này.");

        wallet.WalletName = walletName.Trim();
        wallet.Description = description?.Trim();
        wallet.UpdatedAt = VietnamTimeHelper.Now();

        UnitOfWork.WalletRepository.Update(wallet);
        await UnitOfWork.SaveChangesAsync();

        return _mapper.Map<WalletBM>(wallet);
    }

    public async Task<bool> DeleteForAuthorizedAsync(
        long walletId,
        long memberId,
        bool isManager)
    {
        if (walletId <= 0)
            throw new ArgumentException("WalletId không hợp lệ.");
        if (memberId <= 0)
            throw new ArgumentException("MemberId không hợp lệ.");

        var wallet = await UnitOfWork.WalletRepository.GetByIdAsync(walletId, trackChanges: true, w => w.Transactions);
        if (wallet == null)
            return false;

        if (!isManager && wallet.MemberId != memberId)
            throw new UnauthorizedAccessException("Bạn không có quyền xoá quỹ này.");

        if (wallet.Transactions != null && wallet.Transactions.Count > 0)
            throw new ArgumentException("Không thể xoá quỹ đã có giao dịch.");

        UnitOfWork.WalletRepository.Delete(wallet);
        await UnitOfWork.SaveChangesAsync();
        return true;
    }
}

