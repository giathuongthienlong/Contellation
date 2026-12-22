using Contellation.Genaral.Enums.Server;

namespace Contellation.General.Exceptions.Server
{
    public abstract class SqlAuthenticationProviderException : Exception
    {
        private const string Unknown = "Unknown";

        protected SqlAuthenticationProviderException(
            string message,
            Exception? causedBy = null)
        : base(message, causedBy)
        {
            Method = SqlAuthenticationMethod.NotSpecified;
            FailureCode = Unknown;
            ShouldRetry = false;
            RetryPeriod = 0;
        }

        protected SqlAuthenticationProviderException(
            SqlAuthenticationMethod method,
            string failureCode,
            bool shouldRetry,
            int retryPeriod,
            string message,
            Exception? causedBy = null)
        : base(message, causedBy)
        {
            Method = method;
            FailureCode = failureCode;
            ShouldRetry = shouldRetry;
            RetryPeriod = (shouldRetry && retryPeriod > 0) ? retryPeriod : 0;
        }

        public SqlAuthenticationMethod Method { get; }

        public string FailureCode { get; }

        public bool ShouldRetry { get; }

        public int RetryPeriod { get; }

        public override string ToString()
        {
            return base.ToString() +
                $" Method={Method} FailureCode={FailureCode}" +
                $" ShouldRetry={ShouldRetry} RetryPeriod={RetryPeriod}";
        }
    }
}
