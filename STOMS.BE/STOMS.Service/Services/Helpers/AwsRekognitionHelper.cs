using Amazon;
using Amazon.Rekognition;
using Amazon.Rekognition.Model;
using Microsoft.Extensions.Configuration;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Processing;

namespace STOMS.Service.Services.Helpers;

/// <summary>
/// Wrapper cho AWS Rekognition: detect faces + compare faces.
/// </summary>
public class AwsRekognitionHelper
{
    private readonly AmazonRekognitionClient _client;
    private readonly float _similarityThreshold;
    private readonly IHttpClientFactory _httpClientFactory;

    public AwsRekognitionHelper(IConfiguration config, IHttpClientFactory httpClientFactory)
    {
        var accessKey = config["Aws:AccessKey"]!;
        var secretKey = config["Aws:SecretKey"]!;
        var region = config["Aws:Region"] ?? "ap-southeast-1";
        _similarityThreshold = float.TryParse(config["Aws:FaceSimilarityThreshold"], out var t) ? t : 90f;

        _client = new AmazonRekognitionClient(
            accessKey, secretKey,
            RegionEndpoint.GetBySystemName(region));

        _httpClientFactory = httpClientFactory;
    }

    /// <summary>Detect tất cả khuôn mặt trong ảnh. Trả về danh sách BoundingBox (tỉ lệ 0-1).</summary>
    public async Task<List<BoundingBox>> DetectFacesAsync(byte[] imageBytes)
    {
        var request = new DetectFacesRequest
        {
            Image = new Amazon.Rekognition.Model.Image
            {
                Bytes = new MemoryStream(imageBytes)
            },
            Attributes = new List<string> { "DEFAULT" }
        };

        var response = await _client.DetectFacesAsync(request);
        return response.FaceDetails.Select(f => f.BoundingBox).ToList();
    }

    /// <summary>
    /// So sánh một cropped face (bytes) với ảnh avatar từ URL.
    /// Trả về similarity (0-100), hoặc null nếu không match / lỗi.
    /// </summary>
    public async Task<float?> CompareFaceAsync(byte[] croppedFaceBytes, string avatarUrl)
    {
        byte[] avatarBytes;
        try
        {
            avatarBytes = await DownloadImageAsync(avatarUrl);
        }
        catch
        {
            // Avatar URL lỗi → bỏ qua member này
            return null;
        }

        try
        {
            var request = new CompareFacesRequest
            {
                SourceImage = new Amazon.Rekognition.Model.Image
                {
                    Bytes = new MemoryStream(avatarBytes)
                },
                TargetImage = new Amazon.Rekognition.Model.Image
                {
                    Bytes = new MemoryStream(croppedFaceBytes)
                },
                SimilarityThreshold = _similarityThreshold
            };

            var response = await _client.CompareFacesAsync(request);

            if (response.FaceMatches.Count == 0)
                return null;

            return response.FaceMatches.Max(m => m.Similarity);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>Crop khuôn mặt từ ảnh gốc theo BoundingBox của Rekognition.</summary>
    public static byte[] CropFace(byte[] imageBytes, BoundingBox box)
    {
        using var image = SixLabors.ImageSharp.Image.Load(imageBytes);

        int imgW = image.Width;
        int imgH = image.Height;

        // BoundingBox của Rekognition là tỉ lệ (0-1), có thể âm hoặc > 1 nếu face ở rìa
        int x = Math.Max(0, (int)(box.Left * imgW));
        int y = Math.Max(0, (int)(box.Top * imgH));
        int w = Math.Min(imgW - x, (int)(box.Width * imgW));
        int h = Math.Min(imgH - y, (int)(box.Height * imgH));

        if (w <= 0 || h <= 0)
            return imageBytes; // fallback: trả nguyên ảnh

        image.Mutate(ctx => ctx.Crop(new Rectangle(x, y, w, h)));

        using var ms = new MemoryStream();
        image.SaveAsJpeg(ms);
        return ms.ToArray();
    }

    public float SimilarityThreshold => _similarityThreshold;

    /// <summary>
    /// Validate ảnh avatar: đúng 1 khuôn mặt, không bị che, pose không quá nghiêng.
    /// Trả về null nếu hợp lệ, trả về thông báo lỗi nếu không hợp lệ.
    /// </summary>
    public async Task<string?> ValidateAvatarFaceAsync(byte[] imageBytes)
    {
        var request = new DetectFacesRequest
        {
            Image = new Amazon.Rekognition.Model.Image
            {
                Bytes = new MemoryStream(imageBytes)
            },
            Attributes = new List<string> { "ALL" }
        };

        DetectFacesResponse response;
        try
        {
            response = await _client.DetectFacesAsync(request);
        }
        catch
        {
            return "Không thể phân tích ảnh. Vui lòng thử lại.";
        }

        if (response.FaceDetails.Count == 0)
            return "Không phát hiện khuôn mặt trong ảnh. Vui lòng chụp ảnh rõ mặt hơn.";

        if (response.FaceDetails.Count > 1)
            return $"Ảnh chứa {response.FaceDetails.Count} khuôn mặt. Avatar chỉ được có đúng 1 khuôn mặt.";

        var face = response.FaceDetails[0];

        // Confidence thấp → ảnh mờ hoặc khuôn mặt không rõ
        if (face.Confidence < 90f)
            return "Khuôn mặt không đủ rõ ràng. Vui lòng chụp ảnh sáng hơn và rõ hơn.";

        // Kiểm tra che mặt (occlusion)
        var occ = face.FaceOccluded;
        if (occ != null && occ.Value && occ.Confidence > 80f)
            return "Khuôn mặt bị che khuất. Vui lòng chụp ảnh không bị che mặt.";

        // Kiểm tra góc nghiêng đầu (pose) — quá nghiêng sẽ ảnh hưởng nhận diện
        var pose = face.Pose;
        if (pose != null)
        {
            if (Math.Abs(pose.Yaw)   > 45f) return "Khuôn mặt quay ngang quá nhiều. Vui lòng nhìn thẳng vào camera.";
            if (Math.Abs(pose.Pitch) > 30f) return "Khuôn mặt ngửa/cúi quá nhiều. Vui lòng nhìn thẳng vào camera.";
            if (Math.Abs(pose.Roll)  > 30f) return "Ảnh bị nghiêng quá nhiều. Vui lòng chụp ảnh thẳng.";
        }

        // Kiểm tra độ sáng (brightness) và độ nét (sharpness)
        var quality = face.Quality;
        if (quality != null)
        {
            if (quality.Brightness < 20f) return "Ảnh quá tối. Vui lòng chụp ở nơi có đủ ánh sáng.";
            if (quality.Sharpness  < 20f) return "Ảnh bị mờ. Vui lòng chụp ảnh sắc nét hơn.";
        }

        return null; // Hợp lệ
    }

    private async Task<byte[]> DownloadImageAsync(string url)
    {
        var http = _httpClientFactory.CreateClient();
        http.Timeout = TimeSpan.FromSeconds(10);
        return await http.GetByteArrayAsync(url);
    }
}
