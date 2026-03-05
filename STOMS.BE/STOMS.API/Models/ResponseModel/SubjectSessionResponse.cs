

using STOMS.Repository.Models;

namespace STOMS.API.Models.ResponseModel;

public class SubjectSessionResponse
{
    public long SubjectSessionId { get; set; }

    public string Title { get; set; }

    public string Description { get; set; }

    public long? SubjectId { get; set; }

    public TimeSpan? Duration { get; set; }

    public int? SessionNo { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public IReadOnlyList<SessionResponse> Sessions { get; set; } 

    public  SubjectResponse Subject { get; set; }
}