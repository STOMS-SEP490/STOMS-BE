using System.IO;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Interfaces;

/// <summary>
/// Dịch vụ dùng chung để upload ảnh (Cloudinary).
/// </summary>
public interface IImageStorageService
{
    Task<string> UploadAvatarAsync(
        long memberId,
        Stream fileStream,
        string fileName,
        string contentType,
        long contentLength);

    Task<string> UploadContributionPaymentAsync(
        long walletId,
        long memberId,
        Stream fileStream,
        string fileName,
        string contentType,
        long contentLength);

    Task<string> UploadExpensePaymentAsync(
        long memberId,
        long requestId,
        long? sessionId,
        Stream fileStream,
        string fileName,
        string contentType,
        long contentLength);

    Task<string> UploadEquipmentImageAsync(
        long equipmentId,
        Stream fileStream,
        string fileName,
        string contentType,
        long contentLength);

    Task<string> UploadEquipmentHandoverMinuteAsync(
        long equipmentId,
        Stream fileStream,
        string fileName,
        string contentType,
        long contentLength);

    Task<string> UploadRequestAttachmentAsync(
        long requestId,
        long uploadedByMemberId,
        Stream fileStream,
        string fileName,
        string contentType,
        long contentLength);

    Task<string> UploadAttendanceImageAsync(
        long sessionId,
        long actingMemberId,
        string checkType,
        Stream fileStream,
        string fileName,
        string contentType,
        long contentLength);
}

