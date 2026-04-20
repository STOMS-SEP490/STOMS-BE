

using STOMS.Repository.Models;

namespace STOMS.API.Models.ResponseModel;

    public class CategoryResponse
    {
        public long CategoryId { get; set; }

        public string CategoryName { get; set; }

        public string Description { get; set; }

        public DateTime? CreatedAt { get; set; }
        public int TotalEquipment { get; set; }


        public IReadOnlyList<CategoryEquipmentItem> Equipment { get; set; }


    }
public class CategoryFilterResponse
{
    public long CategoryId { get; set; }

    public string CategoryName { get; set; }

    public string Description { get; set; }

    public DateTime? CreatedAt { get; set; }
    public int TotalEquipment { get; set; }


}
public class CategoryEquipmentItem
{
    public long EquipmentId { get; set; }

    public string EquipmentName { get; set; }

    public string EquipmentCode { get; set; }
    public string Status { get; set; }
    public string? ImgLink { get; set; }

}