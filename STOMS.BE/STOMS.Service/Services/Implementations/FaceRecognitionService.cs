using Amazon.Rekognition.Model;
using STOMS.Repository.UnitOfWork;
using STOMS.Service.BussinessModel;
using STOMS.Service.Common;
using STOMS.Service.Services.Helpers;
using STOMS.Service.Services.Interfaces;

namespace STOMS.Service.Services.Implementations;

public class FaceRecognitionService : IFaceRecognitionService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly AwsRekognitionHelper _rekognition;

    public FaceRecognitionService(IUnitOfWork unitOfWork, AwsRekognitionHelper rekognition)
    {
        _unitOfWork = unitOfWork;
        _rekognition = rekognition;
    }

    public async Task<FaceRecognizeResultBM> RecognizeGroupPhotoAsync(
        long sessionId,
        long memberId,
        Stream imageStream,
        string contentType)
    {
        // --- Bước 1: Validate ---
        var session = await _unitOfWork.SessionRepository.GetByIdAsync(sessionId)
            ?? throw new NotFoundException("Buổi không tồn tại.");

        var today = VietnamTimeHelper.Now().Date;
        if (today > session.EndAt.Date)
            throw new ArgumentException("Không thể nhận diện khuôn mặt vì buổi này đã qua ngày kết thúc.");

        var member = await _unitOfWork.MemberRepository.GetByIdAsync(memberId)
            ?? throw new NotFoundException("Thành viên không tồn tại.");

        // --- Bước 2: Candidate list ---
        var attendances = await _unitOfWork.AttendanceRepository
            .GetCandidatesForFaceRecognitionAsync(sessionId, memberId);

        if (attendances.Count == 0)
        {
            return new FaceRecognizeResultBM
            {
                SessionId = sessionId,
                Message = "Không có thành viên nào trong danh sách điểm danh của bạn."
            };
        }

        var candidates = attendances
            .Where(a => a.Member != null)
            .Select(a => new AttendanceCandidateBM
            {
                AttendanceId = a.AttendanceId,
                TargetMemberId = a.MemberId,
                FullName = a.Member.FullName ?? string.Empty,
                AvatarUrl = a.Member.AvatarUrl
            })
            .ToList();

        // --- Bước 3: Đọc ảnh ---
        byte[] imageBytes;
        using (var ms = new MemoryStream())
        {
            await imageStream.CopyToAsync(ms);
            imageBytes = ms.ToArray();
        }

        // --- Bước 4: Detect faces — giữ nguyên BoundingBox ratio từ Rekognition ---
        var boundingBoxes = await _rekognition.DetectFacesAsync(imageBytes);

        if (boundingBoxes.Count == 0)
        {
            return new FaceRecognizeResultBM
            {
                SessionId = sessionId,
                TotalFacesDetected = 0,
                DetectedFaces = new(),
                UnmatchedFaceCount = 0,
                Message = "Không phát hiện khuôn mặt nào trong ảnh."
            };
        }

        // --- Bước 5: Crop + Compare ---
        var allMatches = new List<(int FaceIndex, long AttendanceId, long TargetMemberId, string FullName, float Similarity)>();

        for (int faceIdx = 0; faceIdx < boundingBoxes.Count; faceIdx++)
        {
            var croppedBytes = AwsRekognitionHelper.CropFace(imageBytes, boundingBoxes[faceIdx]);

            foreach (var candidate in candidates)
            {
                if (string.IsNullOrWhiteSpace(candidate.AvatarUrl))
                    continue;

                var similarity = await _rekognition.CompareFaceAsync(croppedBytes, candidate.AvatarUrl);
                if (similarity.HasValue)
                    allMatches.Add((faceIdx, candidate.AttendanceId, candidate.TargetMemberId, candidate.FullName, similarity.Value));
            }
        }

        // --- Bước 6: Greedy assign ---
        var sortedMatches = allMatches.OrderByDescending(m => m.Similarity).ToList();
        var usedFaces = new HashSet<int>();
        var usedMembers = new HashSet<long>();
        var matchedResults = new List<FaceMatchBM>();

        foreach (var match in sortedMatches)
        {
            if (usedFaces.Contains(match.FaceIndex)) continue;
            if (usedMembers.Contains(match.TargetMemberId)) continue;

            usedFaces.Add(match.FaceIndex);
            usedMembers.Add(match.TargetMemberId);

            var box = boundingBoxes[match.FaceIndex];
            matchedResults.Add(new FaceMatchBM
            {
                AttendanceId = match.AttendanceId,
                TargetMemberId = match.TargetMemberId,
                FullName = match.FullName,
                Similarity = MathF.Round(match.Similarity, 1),
                DetectedFaceIndex = match.FaceIndex,
                BoundingBox = ToBoundingBoxBM(box)
            });
        }

        // --- Build DetectedFaces: tất cả face kèm boundingBox + isMatched ---
        var detectedFaces = boundingBoxes
            .Select((box, idx) => new DetectedFaceBM
            {
                FaceIndex = idx,
                BoundingBox = ToBoundingBoxBM(box),
                IsMatched = usedFaces.Contains(idx)
            })
            .ToList();

        return new FaceRecognizeResultBM
        {
            SessionId = sessionId,
            TotalFacesDetected = boundingBoxes.Count,
            MatchedAttendanceIds = matchedResults.Select(r => r.AttendanceId).ToList(),
            MatchedResults = matchedResults,
            DetectedFaces = detectedFaces,
            UnmatchedFaceCount = boundingBoxes.Count - usedFaces.Count,
            Message = "Face recognition completed."
        };
    }

    private static BoundingBoxBM ToBoundingBoxBM(BoundingBox box) => new()
    {
        Left = box.Left,
        Top = box.Top,
        Width = box.Width,
        Height = box.Height
    };

    public async Task<string?> ValidateAvatarFaceAsync(byte[] imageBytes)
    {
        return await _rekognition.ValidateAvatarFaceAsync(imageBytes);
    }
}
