namespace STOMS.Service.Common;

/// <summary>
/// Lỗi xác thực (đăng nhập, refresh token, v.v.) — map HTTP 401 Unauthorized.
/// </summary>
public sealed class UnauthorizedAuthenticationException : Exception
{
    public UnauthorizedAuthenticationException(string message) : base(message) { }
}
