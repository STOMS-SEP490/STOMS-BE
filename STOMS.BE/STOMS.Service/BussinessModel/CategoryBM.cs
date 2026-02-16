

namespace STOMS.Service.BussinessModel;

public class CategoryBM
{
    public long CategoryId { get; set; }

    public string CategoryName { get; set; }

    public string Description { get; set; }

    public DateTime? CreatedAt { get; set; }

    public IReadOnlyList<EquipmentBM> Equipment { get; set; }
}