namespace BLL.Exceptions
{
    public sealed class HrmBusinessException : Exception
    {
        public int StatusCode { get; }
        public string ErrorCode { get; }
        public IReadOnlyList<string>? Errors { get; }

        public HrmBusinessException(string message, int statusCode = 400, string errorCode = "BUSINESS_ERROR", IReadOnlyList<string>? errors = null)
            : base(message)
        {
            StatusCode = statusCode;
            ErrorCode = errorCode;
            Errors = errors;
        }
    }
}
