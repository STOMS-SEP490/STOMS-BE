namespace STOMS.Service.Common;

/// <summary>
/// Gửi email thất bại (SMTP/API). Client nên nhận 503 và có thể thử lại sau.
/// </summary>
public sealed class EmailDeliveryFailedException : Exception
{
    public EmailDeliveryFailedException(string message) : base(message) { }
}
