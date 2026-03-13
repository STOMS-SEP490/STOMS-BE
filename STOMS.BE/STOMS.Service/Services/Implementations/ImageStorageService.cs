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

    private static readonly string[] AllowedImageTypes = { "image/jpeg", "image/png", "image/gif", "image/webp" };
    private const long MaxAvatarSizeBytes = 5 * 1024 * 1024; // 5 MB
    private const long MaxPaymentImgSizeBytes = 10 * 1024 * 1024; // 10 MB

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

        if (string.IsNullOrWhiteSpace(contentType) || !AllowedImageTypes.Contains(contentType))
            throw new ArgumentException("Chỉ chấp nhận ảnh: JPEG, PNG, GIF, WebP.");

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
}

