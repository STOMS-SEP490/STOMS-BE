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

    /// <summary>
    /// Validate ảnh avatar: phải có đúng 1 khuôn mặt, rõ ràng, không bị che.
    /// Trả về null nếu hợp lệ, trả về thông báo lỗi nếu không hợp lệ.
    /// </summary>
    Task<string?> ValidateAvatarFaceAsync(byte[] imageBytes);
}
