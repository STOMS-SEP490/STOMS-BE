namespace STOMS.API.Models.ResponseModel;

public class AttendanceFaceRecognizeResponse
{
    public long SessionId { get; set; }
    public int TotalFacesDetected { get; set; }
    public List<long> MatchedAttendanceIds { get; set; } = new();
    public List<FaceMatchResult> MatchedResults { get; set; } = new();
    /// <summary>Tất cả khuôn mặt detect được (matched + unmatched). Index = detectedFaceIndex.</summary>
    public List<DetectedFaceResponse> DetectedFaces { get; set; } = new();
    public int UnmatchedFaceCount { get; set; }
    public string Message { get; set; } = string.Empty;
}

public class FaceMatchResult
{
    public long AttendanceId { get; set; }
    public long TargetMemberId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public float Similarity { get; set; }
    public int DetectedFaceIndex { get; set; }
    /// <summary>
    /// BoundingBox ratio (0-1) của khuôn mặt trong ảnh tập thể.
    /// FE dùng: x = left * imgW, y = top * imgH, w = width * imgW, h = height * imgH
    /// </summary>
    public BoundingBoxResponse BoundingBox { get; set; } = new();
}

public class DetectedFaceResponse
{
    public int FaceIndex { get; set; }
    public BoundingBoxResponse BoundingBox { get; set; } = new();
    public bool IsMatched { get; set; }
}

public class BoundingBoxResponse
{
    public float Left { get; set; }
    public float Top { get; set; }
    public float Width { get; set; }
    public float Height { get; set; }
}
