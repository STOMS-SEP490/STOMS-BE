using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using STOMS.Service.Services.Interfaces;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Implementations;

public class ImageStorageService : IImageStorageService
{
    private readonly Cloudinary _cloudinary;

    private static readonly HashSet<string> AllowedImageTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg", "image/jpg", "image/png", "image/gif", "image/webp"
    };

    private static readonly Dictionary<string, string> ExtensionToMimeType = new(StringComparer.OrdinalIgnoreCase)
    {
        { ".jpg", "image/jpeg" },
        { ".jpeg", "image/jpeg" },
        { ".png", "image/png" },
        { ".gif", "image/gif" },
        { ".webp", "image/webp" }
    };
    private const long MaxAvatarSizeBytes = 5 * 1024 * 1024; // 5 MB
    private const long MaxPaymentImgSizeBytes = 10 * 1024 * 1024; // 10 MB
    // Cloudinary thường giới hạn upload file ~10MB tuỳ plan, đồng bộ để tránh FE cho chọn file quá lớn rồi fail khi upload.
    private const long MaxRequestAttachmentSizeBytes = 10 * 1024 * 1024; // 10 MB

    public ImageStorageService(Cloudinary cloudinary)
    {
        _cloudinary = cloudinary;
    }

    public Task<string> UploadAvatarAsync(
        long memberId,
        Stream fileStream,
        string fileName,
        string contentType,
        long contentLength)
    {
        return UploadImageInternalAsync(
            fileStream,
            fileName,
            contentType,
            contentLength,
            MaxAvatarSizeBytes,
            "Kích thước file tối đa 5 MB.",
            "members/avatars",
            $"member_{memberId}_{Guid.NewGuid():N}");
    }

    public Task<string> UploadContributionPaymentAsync(
        long walletId,
        long memberId,
        Stream fileStream,
        string fileName,
        string contentType,
        long contentLength)
    {
        return UploadImageInternalAsync(
            fileStream,
            fileName,
            contentType,
            contentLength,
            MaxPaymentImgSizeBytes,
            "Kích thước ảnh thanh toán tối đa 10 MB.",
            "wallets/contributions",
            $"contribution_{walletId}_{memberId}_{Guid.NewGuid():N}");
    }

    public Task<string> UploadExpensePaymentAsync(
        long memberId,
        long requestId,
        long? sessionId,
        Stream fileStream,
        string fileName,
        string contentType,
        long contentLength)
    {
        var sessionPart = sessionId.HasValue && sessionId.Value > 0 ? $"s{sessionId.Value}_" : string.Empty;
        return UploadImageInternalAsync(
            fileStream,
            fileName,
            contentType,
            contentLength,
            MaxPaymentImgSizeBytes,
            "Kích thước ảnh thanh toán tối đa 10 MB.",
            "task-reports/expenses",
            $"expense_{requestId}_{sessionPart}{memberId}_{Guid.NewGuid():N}");
    }

    public Task<string> UploadEquipmentImageAsync(
        long equipmentId,
        Stream fileStream,
        string fileName,
        string contentType,
        long contentLength)
    {
        return UploadImageInternalAsync(
            fileStream,
            fileName,
            contentType,
            contentLength,
            MaxPaymentImgSizeBytes,
            "Kích thước ảnh thiết bị tối đa 10 MB.",
            "equipments/images",
            $"equipment_{equipmentId}_{Guid.NewGuid():N}");
    }

    public Task<string> UploadEquipmentHandoverMinuteAsync(
        long equipmentId,
        Stream fileStream,
        string fileName,
        string contentType,
        long contentLength)
    {
        return UploadImageInternalAsync(
            fileStream,
            fileName,
            contentType,
            contentLength,
            MaxPaymentImgSizeBytes,
            "Kích thước ảnh biên bản bàn giao tối đa 10 MB.",
            "equipments/handover-minutes",
            $"equipment_handover_{equipmentId}_{Guid.NewGuid():N}");
    }

    public async Task<string> UploadRequestAttachmentAsync(
        long requestId,
        long uploadedByMemberId,
        Stream fileStream,
        string fileName,
        string contentType,
        long contentLength)
    {
        if (fileStream == null || contentLength <= 0)
            throw new ArgumentException("Vui lòng chọn file đính kèm.");

        if (contentLength > MaxRequestAttachmentSizeBytes)
            throw new ArgumentException("Kích thước file đính kèm tối đa 10 MB.");

        var extension = Path.GetExtension(fileName).ToLower();
        bool isPreviewable = contentType == "application/pdf";
        string publicId = $"request_{requestId}_m{uploadedByMemberId}_{Guid.NewGuid():N}";

        // Attachment có thể là nhiều loại file, không giới hạn như ảnh.
        // Nếu muốn giới hạn loại file sau này, hãy bổ sung whitelist contentType tại đây.
        if (isPreviewable)
        {
            var uploadParams = new ImageUploadParams
            {
                File = new FileDescription(fileName, fileStream),
                Folder = "requests/attachments",
                PublicId = publicId
            };

            var result = await _cloudinary.UploadAsync(uploadParams);

            if (result.Error != null)
                throw new ArgumentException($"Upload thất bại: {result.Error.Message}");

            return result.SecureUrl
                .ToString()
                .Replace("/upload/", "/upload/fl_attachment/");
        }
        else
        {
            // File khác → dùng RawUploadParams
            var uploadParams = new RawUploadParams
            {
                File = new FileDescription(fileName, fileStream),
                Folder = "requests/attachments",
                PublicId = publicId
            };

            var result = await _cloudinary.UploadAsync(uploadParams);

            if (result.Error != null)
                throw new ArgumentException($"Upload thất bại: {result.Error.Message}");

            return result.SecureUrl.ToString();
        }
    }

    public Task<string> UploadAttendanceImageAsync(
        long sessionId,
        long actingMemberId,
        string checkType,
        Stream fileStream,
        string fileName,
        string contentType,
        long contentLength)
    {
        return UploadImageInternalAsync(
            fileStream,
            fileName,
            contentType,
            contentLength,
            MaxPaymentImgSizeBytes,
            "Kích thước ảnh điểm danh tối đa 10 MB.",
            "attendances",
            $"attendance_{checkType}_s{sessionId}_m{actingMemberId}_{Guid.NewGuid():N}");
    }

    private async Task<string> UploadImageInternalAsync(
        Stream fileStream,
        string fileName,
        string contentType,
        long contentLength,
        long maxSizeBytes,
        string maxSizeErrorMessage,
        string folder,
        string publicId)
    {
        if (fileStream == null || contentLength <= 0)
            throw new ArgumentException("Vui lòng chọn file ảnh.");

        if (contentLength > maxSizeBytes)
            throw new ArgumentException(maxSizeErrorMessage);

        var resolvedContentType = ResolveImageContentType(contentType, fileName);
        if (resolvedContentType == null)
            throw new ArgumentException("Chỉ chấp nhận ảnh: JPG, JPEG, PNG, GIF, WebP.");

        var uploadParams = new ImageUploadParams
        {
            File = new FileDescription(fileName, fileStream),
            Folder = folder,
            PublicId = publicId
        };

        var uploadResult = await _cloudinary.UploadAsync(uploadParams);
        if (uploadResult.Error != null)
            throw new ArgumentException($"Upload thất bại: {uploadResult.Error.Message}");

        var url = uploadResult.SecureUrl?.ToString();
        if (string.IsNullOrWhiteSpace(url))
            throw new ArgumentException("Upload thất bại: không nhận được URL.");

        return url;
    }

    private static string? ResolveImageContentType(string? contentType, string? fileName)
    {
        if (!string.IsNullOrWhiteSpace(contentType) && AllowedImageTypes.Contains(contentType))
            return contentType;

        if (!string.IsNullOrWhiteSpace(fileName))
        {
            var ext = Path.GetExtension(fileName);
            if (ext != null && ExtensionToMimeType.TryGetValue(ext, out var mime))
                return mime;
        }

        return null;
    }
}

