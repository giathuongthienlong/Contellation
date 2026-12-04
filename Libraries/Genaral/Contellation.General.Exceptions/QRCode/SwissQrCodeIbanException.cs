namespace Contellation.General.Exceptions.QRCode
{
    public class SwissQrCodeIbanException : Exception
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="SwissQrCodeIbanException"/> class.
        /// </summary>
        public SwissQrCodeIbanException() { }

        /// <summary>
        /// Initializes a new instance of the <see cref="SwissQrCodeIbanException"/> class with a specified error message.
        /// </summary>
        /// <param name="message">The message that describes the error.</param>
        public SwissQrCodeIbanException(string message) : base(message) { }

        /// <summary>
        /// Initializes a new instance of the <see cref="SwissQrCodeIbanException"/> class with a specified error message and a reference to the inner exception that is the cause of this exception.
        /// </summary>
        /// <param name="message">The error message that explains the reason for the exception.</param>
        /// <param name="inner">The exception that is the cause of the current exception.</param>
        public SwissQrCodeIbanException(string message, Exception inner) : base(message, inner) { }
    }
}
