namespace Contellation.General.Exceptions.QRCode
{
#pragma warning restore CA1707 // Underscore in identifier

    public class BezahlCodeException : Exception
    {
        public BezahlCodeException() { }

        public BezahlCodeException(string message) : base(message) { }

        public BezahlCodeException(string message, Exception inner) : base(message, inner) { }
    }
}
