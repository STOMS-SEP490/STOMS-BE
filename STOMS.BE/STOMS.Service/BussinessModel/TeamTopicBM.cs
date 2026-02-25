
namespace STOMS.Service.BussinessModel;

public  class TeamTopicBM
{
    public long TeamId { get; set; }

    public long TopicId { get; set; }

    public bool IsActive { get; set; }

    public DateTime? CreatedAt { get; set; }

    public  TeamBM Team { get; set; }

    public  TopicBM Topic { get; set; }
}