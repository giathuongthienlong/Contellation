using System;
using System.Collections.Generic;
using System.Text;

namespace Contellation.General.Exceptions.QRCode
{
    public class SwissQrCodeReferenceException : Exception
    {
        public SwissQrCodeReferenceException() { }

        public SwissQrCodeReferenceException(string message) : base(message) { }

        public SwissQrCodeReferenceException(string message, Exception inner) : base(message, inner) { }
    }
}
