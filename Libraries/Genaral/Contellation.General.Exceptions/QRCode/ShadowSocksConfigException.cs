namespace Contellation.General.Exceptions.QRCode
{
    public class ShadowSocksConfigException : Exception
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="ShadowSocksConfigException"/> class.
        /// </summary>
        public ShadowSocksConfigException() { }

        /// <summary>
        /// Initializes a new instance of the <see cref="ShadowSocksConfigException"/> class with a specified error message.
        /// </summary>
        /// <param name="message">The message that describes the error.</param>
        public ShadowSocksConfigException(string message) : base(message) { }

        /// <summary>
        /// Initializes a new instance of the <see cref="ShadowSocksConfigException"/> class with a specified error message and a reference to the inner exception that is the cause of this exception.
        /// </summary>
        /// <param name="message">The message that describes the error.</param>
        /// <param name="inner">The exception that is the cause of the current exception.</param>
        public ShadowSocksConfigException(string message, Exception inner) : base(message, inner) { }
    }
}
