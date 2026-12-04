namespace Contellation.General.Exceptions.QRCode
{
    public class RussiaPaymentOrderException : Exception
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="RussiaPaymentOrderException"/> class with a specified error message.
        /// </summary>
        /// <param name="message">The message that describes the error.</param>
        public RussiaPaymentOrderException(string message) : base(message) { }
    }
}
