using STOMS.Service.BussinessModel;

namespace STOMS.Service.Services.Interfaces;

public interface IFaceRecognitionService
{
    /// <summary>
    /// Nhận diện khuôn mặt từ ảnh tập thể và gợi ý điểm danh.
    /// </summary>
    Task<FaceRecognizeResultBM> RecognizeGroupPhotoAsync(
        long sessionId,
        long memberId,
        Stream imageStream,
        string contentType);
}
