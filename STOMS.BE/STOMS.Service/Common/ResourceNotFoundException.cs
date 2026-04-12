namespace STOMS.Service.Common
{
    /// <summary>
    /// Tham chiếu tới tài nguyên không tồn tại — API nên trả 404 NotFound thay vì 400.
    /// </summary>
    public sealed class ResourceNotFoundException : Exception
    {
        public ResourceNotFoundException(string message)
            : base(message)
        {
        }
    }
}
