namespace Contellation.Genaral.Enums.QRCoder
{
    /// <summary>
    /// Specifies the compression mode used for the raw data.
    /// </summary>
    public enum Compression
    {
        /// <summary>
        /// No compression.
        /// </summary>
        Uncompressed,
        /// <summary>
        /// Deflate compression.
        /// </summary>
        Deflate,
        /// <summary>
        /// GZip compression.
        /// </summary>
        GZip
    }
}
