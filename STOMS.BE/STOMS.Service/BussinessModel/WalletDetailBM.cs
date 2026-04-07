namespace STOMS.Service.BussinessModel;

public class WalletDetailBM : WalletBM
{
    public IReadOnlyList<TransactionBM>? TransactionItems { get; set; }
}

