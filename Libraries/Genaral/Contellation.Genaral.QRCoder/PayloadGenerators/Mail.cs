using Contellation.Genaral.Enums.QRCoder;

namespace Contellation.Genaral.QRCoder
{
    /// <summary>
    /// Generates an email payload that can be used to create a QR code for sending an email.
    /// </summary>
    public class Mail : Payload
    {
        private readonly string? _mailReceiver, _subject, _message;
        private readonly MailEncoding _encoding;

        /// <summary>
        /// Creates an email payload with subject and message/text.
        /// </summary>
        /// <param name="mailReceiver">Receiver's email address.</param>
        /// <param name="subject">Subject line of the email.</param>
        /// <param name="message">Message content of the email.</param>
        /// <param name="encoding">Payload encoding type. Choose dependent on your QR Code scanner app.</param>
        public Mail(string? mailReceiver = null, string? subject = null, string? message = null, MailEncoding encoding = MailEncoding.MAILTO)
        {
            _mailReceiver = mailReceiver;
            _subject = subject;
            _message = message;
            _encoding = encoding;
        }

        /// <summary>
        /// Returns the email payload as a string.
        /// </summary>
        /// <returns>The email payload as a string.</returns>
        public override string ToString()
        {
            switch (_encoding)
            {
                case MailEncoding.MAILTO:
                    var parts = new List<string>();
                    if (!string.IsNullOrEmpty(_subject)) { parts.Add("subject=" + Uri.EscapeDataString(_subject)); }
                    if (!string.IsNullOrEmpty(_message)) { parts.Add("body=" + Uri.EscapeDataString(_message)); }
                    var queryString = parts.Count > 0 ? $"?{string.Join("&", parts.ToArray())}" : "";
                    return $"mailto:{_mailReceiver}{queryString}";
                case MailEncoding.MATMSG:
                    return $"MATMSG:TO:{_mailReceiver};SUB:{PayloadGenerator.EscapeInput(_subject ?? "")};BODY:{PayloadGenerator.EscapeInput(_message ?? "")};;";
                case MailEncoding.SMTP:
                    return $"SMTP:{_mailReceiver}:{PayloadGenerator.EscapeInput(_subject ?? "", true)}:{PayloadGenerator.EscapeInput(_message ?? "", true)}";
                default:
                    return string.Empty;
            }
        }
    }
}
