

using STOMS.Repository.Models;

namespace STOMS.API.Models.ResponseModel;

public class CategoryResponse
{
    public long CategoryId { get; set; }

    public string CategoryName { get; set; }

    public string Description { get; set; }

    public DateTime? CreatedAt { get; set; }

    public IReadOnlyList<CategoryEquipment> Equipment { get; set; }


}
public class CategoryEquipment
{
    public long EquipmentId { get; set; }

    public string EquipmentName { get; set; }

    public string EquipmentCode { get; set; }
    public string Status { get; set; }

}