
namespace STOMS.Service.BussinessModel;

public  class ContractBM
{
    public long ContractId { get; set; }

    public long CreatedByUserId { get; set; }

    public long SessionId { get; set; }

    public double? Amount { get; set; }

    public string ContractCode { get; set; }

    public bool? IsPaid { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public  UserBM CreatedByUser { get; set; }

    public  SessionBM Session { get; set; }
}