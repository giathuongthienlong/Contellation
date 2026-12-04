namespace Contellation.Genaral.Enums.QRCoder
{
    /// <summary>
    /// Defines the type of address (home or work).
    /// </summary>
    public enum AddressType
    {
        /// <summary>
        /// Home address.
        /// </summary>
        Home,

        /// <summary>
        /// Work address.
        /// </summary>
        Work,

        /// <summary>
        /// Home address marked as preferred (default for backwards compatibility).
        /// </summary>
        HomePreferred,

        /// <summary>
        /// Work address marked as preferred.
        /// </summary>
        WorkPreferred
    }
}
