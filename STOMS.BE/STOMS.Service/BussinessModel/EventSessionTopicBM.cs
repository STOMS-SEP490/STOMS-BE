

namespace STOMS.Service.BussinessModel;

public  class EventSessionTopicBM
{
    public long EventSessionId { get; set; }

    public long TopicId { get; set; }

    public bool IsActive { get; set; }

    public DateTime? CreatedAt { get; set; }

    public  EventSessionBM EventSession { get; set; }

    public  TopicBM Topic { get; set; }
}