using Microsoft.AspNetCore.Http;

namespace STOMS.API.Models.RequestModel;

public class AttendanceFaceRecognizeRequest
{
    public long SessionId { get; set; }
    public IFormFile ImageFile { get; set; } = null!;
}
