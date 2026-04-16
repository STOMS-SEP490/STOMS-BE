namespace STOMS.API.Models.RequestModel;

public class DashboardExportRequest
{
    public DateTime? StartAt { get; set; }

    public DateTime? EndAt { get; set; }

    public List<int> SheetTypes { get; set; } = [];
}
