namespace STOMS.Service.Common;

/// <summary>
/// Helper cho RequestStatus: kiểm tra hợp lệ và chuẩn hóa chuỗi.
/// </summary>
public static class RequestStatusHelper
{
    /// <summary>Kiểm tra chuỗi có phải trạng thái hợp lệ không (không phân biệt hoa thường).</summary>
    public static bool IsValid(string? status)
    {
        return !string.IsNullOrWhiteSpace(status)
            && Enum.TryParse(typeof(RequestStatus), status.Trim(), true, out _);
    }

    /// <summary>Chuẩn hóa chuỗi (trim). Giá trị lưu DB/API dùng PascalCase từ enum.</summary>
    public static string Normalize(string? status)
    {
        return status?.Trim() ?? string.Empty;
    }
}
