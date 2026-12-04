using Contellation.Genaral.Enums.QRCoder;

namespace Contellation.Genaral.QRCoder
{
    public abstract class Payload
    {
        /// <summary>
        /// Gets the version of the QR code payload.
        /// </summary>
        public virtual int Version => -1;

        /// <summary>
        /// Gets the error correction level of the QR code payload.
        /// </summary>
        public virtual ECCLevel EccLevel => ECCLevel.Default;

        /// <summary>
        /// Gets the ECI mode of the QR code payload.
        /// </summary>
        public virtual EciMode EciMode => EciMode.Default;

        /// <summary>
        /// Returns a string representation of the QR code payload.
        /// </summary>
        /// <returns>A string representation of the QR code payload.</returns>
        public abstract override string ToString();
    }
}
