

using STOMS.Repository.Models;

namespace STOMS.API.Models.ResponseModel;

public class AttachmentResponse
{
    public long AttachmentId { get; set; }

    public long RequestId { get; set; }

    public long UploadedByMemberId { get; set; }

    public string FileName { get; set; }

    public string FileUrl { get; set; }

    public DateTime? UploadedAt { get; set; }

    public RequestResponse Request { get; set; }

}