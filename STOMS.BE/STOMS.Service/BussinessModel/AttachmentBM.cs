

namespace STOMS.Service.BussinessModel;

public  class AttachmentBM
{
    public long AttachmentId { get; set; }

    public long RequestId { get; set; }

    public long UploadedByUserId { get; set; }

    public string FileName { get; set; }

    public string FileUrl { get; set; }

    public DateTime? UploadedAt { get; set; }

    public  RequestBM Request { get; set; }

    public  UserBM UploadedByUser { get; set; }
}