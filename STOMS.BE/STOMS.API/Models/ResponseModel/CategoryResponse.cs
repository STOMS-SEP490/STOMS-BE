

using STOMS.Repository.Models;

namespace STOMS.API.Models.ResponseModel;

public class CategoryResponse
{
    public long CategoryId { get; set; }

    public string CategoryName { get; set; }

    public string Description { get; set; }

    public DateTime? CreatedAt { get; set; }

    public IReadOnlyList<EquipmentResponse> Equipment { get; set; }


}