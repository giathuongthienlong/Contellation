namespace Contellation.General.Exceptions.QRCode
{
    /// <summary>
    /// Exception class for Monero transaction errors.
    /// </summary>
    public class MoneroTransactionException : Exception
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="MoneroTransactionException"/> class.
        /// </summary>
        public MoneroTransactionException() { }

        /// <summary>
        /// Initializes a new instance of the <see cref="MoneroTransactionException"/> class with a specified error message.
        /// </summary>
        /// <param name="message">The message that describes the error.</param>
        public MoneroTransactionException(string message) : base(message) { }

        /// <summary>
        /// Initializes a new instance of the <see cref="MoneroTransactionException"/> class with a specified error message and a reference to the inner exception that is the cause of this exception.
        /// </summary>
        /// <param name="message">The message that describes the error.</param>
        /// <param name="inner">The exception that is the cause of the current exception.</param>
        public MoneroTransactionException(string message, Exception inner) : base(message, inner) { }
    }
}
