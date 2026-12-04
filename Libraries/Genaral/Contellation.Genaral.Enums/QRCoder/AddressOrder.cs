namespace Contellation.Genaral.Enums.QRCoder
{
    /// <summary>
    /// Define the address format.
    /// Default: European format, ([Street] [House Number] and [Postal Code] [City])
    /// Reversed: North American and others format ([House Number] [Street] and [City] [Postal Code])
    /// </summary>
    public enum AddressOrder
    {
        /// <summary>
        /// Default address order format (European format).
        /// </summary>
        Default,

        /// <summary>
        /// Reversed address order format (North American and others format).
        /// </summary>
        Reversed
    }
}
