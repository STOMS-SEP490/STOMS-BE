

namespace STOMS.API.Models.RequestModel;

public class AttachmentFilterRequest
{
    public long? AttachmentId { get; set; }

    public long? RequestId { get; set; }

    public long? UploadedByMemberId { get; set; }

    public string? FileName { get; set; }

    public DateTime? UploadedAt { get; set; }
    
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public class AttachmentCreateRequest
{

    public long RequestId { get; set; }

    public long UploadedByMemberId { get; set; }

    public string FileName { get; set; }

    public string FileUrl { get; set; }

}
public class AttachmentUpdateRequest
{

    public long RequestId { get; set; }

    public long UploadedByMemberId { get; set; }

    public string FileName { get; set; }

    public string FileUrl { get; set; }

}