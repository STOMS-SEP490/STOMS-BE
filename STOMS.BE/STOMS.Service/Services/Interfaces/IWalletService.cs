using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Common;

namespace STOMS.Service.Services.Interfaces;

public interface IWalletService : ICrudService<WalletBM>
{
    Task<WalletDetailBM?> GetDetailAsync(long id);

    Task<WalletBM> CreateForMemberAsync(
        long memberId,
        string walletName,
        string? description);

    Task<WalletBM?> UpdateForAuthorizedAsync(
        long walletId,
        long memberId,
        bool isManager,
        string walletName,
        string? description);

    Task<bool> DeleteForAuthorizedAsync(
        long walletId,
        long memberId,
        bool isManager);
}

