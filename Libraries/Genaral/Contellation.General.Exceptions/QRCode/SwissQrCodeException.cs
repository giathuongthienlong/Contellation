namespace Contellation.General.Exceptions.QRCode
{
    public class SwissQrCodeException : Exception
    {
        public SwissQrCodeException() { }

        public SwissQrCodeException(string message) : base(message) { }

        public SwissQrCodeException(string message, Exception inner) : base(message, inner) { }
    }
}
