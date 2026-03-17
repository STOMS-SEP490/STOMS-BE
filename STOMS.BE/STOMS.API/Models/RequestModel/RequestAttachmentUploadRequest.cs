namespace STOMS.API.Models.RequestModel;

public class RequestAttachmentUploadRequest
{
    /// <summary>
    /// Nếu null thì controller có thể fallback sang memberId trong JWT (nếu bạn bật auth).
    /// Hiện tại để đơn giản, bắt buộc truyền từ client.
    /// </summary>
    public long UploadedByMemberId { get; set; }
}

