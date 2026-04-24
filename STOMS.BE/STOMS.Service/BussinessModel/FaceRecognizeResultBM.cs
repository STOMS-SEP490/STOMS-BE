namespace STOMS.Service.BussinessModel;

public class FaceRecognizeResultBM
{
    public long SessionId { get; set; }
    public int TotalFacesDetected { get; set; }
    public List<long> MatchedAttendanceIds { get; set; } = new();
    public List<FaceMatchBM> MatchedResults { get; set; } = new();
    /// <summary>Tất cả khuôn mặt detect được, kể cả unmatched. Index tương ứng với DetectedFaceIndex.</summary>
    public List<DetectedFaceBM> DetectedFaces { get; set; } = new();
    public int UnmatchedFaceCount { get; set; }
    public string Message { get; set; } = string.Empty;
}

public class FaceMatchBM
{
    public long AttendanceId { get; set; }
    public long TargetMemberId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public float Similarity { get; set; }
    public int DetectedFaceIndex { get; set; }
    /// <summary>BoundingBox ratio (0-1) của khuôn mặt trong ảnh tập thể.</summary>
    public BoundingBoxBM BoundingBox { get; set; } = new();
}

/// <summary>Một khuôn mặt detect được trong ảnh tập thể.</summary>
public class DetectedFaceBM
{
    public int FaceIndex { get; set; }
    public BoundingBoxBM BoundingBox { get; set; } = new();
    /// <summary>true nếu face này đã được match với một member.</summary>
    public bool IsMatched { get; set; }
}

/// <summary>BoundingBox ratio (0-1) từ AWS Rekognition. FE nhân với imageWidth/imageHeight để ra pixel.</summary>
public class BoundingBoxBM
{
    public float Left { get; set; }
    public float Top { get; set; }
    public float Width { get; set; }
    public float Height { get; set; }
}

/// <summary>Internal: candidate attendance record để so sánh khuôn mặt.</summary>
public class AttendanceCandidateBM
{
    public long AttendanceId { get; set; }
    public long TargetMemberId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? AvatarUrl { get; set; }
}
