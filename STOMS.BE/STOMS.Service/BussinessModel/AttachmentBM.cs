

namespace STOMS.Service.BussinessModel;

public  class AttachmentBM
{
    public long AttachmentId { get; set; }

    public long RequestId { get; set; }

    public long UploadedByMemberId { get; set; }

    public string FileName { get; set; }

    public string FileUrl { get; set; }

    public DateTime? UploadedAt { get; set; }

    public  RequestBM Request { get; set; }

    public  MemberBM UploadedByMember { get; set; }
}