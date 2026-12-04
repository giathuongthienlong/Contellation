namespace Contellation.General.Exceptions.QRCode
{
    public class GirocodeException : Exception
    {
        public GirocodeException() { }

        public GirocodeException(string message) : base(message) { }

        public GirocodeException(string message, Exception inner) : base(message, inner) { }
    }
}
