#pragma warning disable CA1707 // Underscore in identifier
namespace Contellation.Genaral.Enums.QRCoder
{
    /// <summary>
    /// Operation modes of the BezahlCode
    /// </summary>
    public enum AuthorityType
    {
        /// <summary>
        /// Single payment (Überweisung)
        /// </summary>
        [Obsolete("Use singlepaymentsepa instead for SEPA-compliant payments")]
        singlepayment,
        /// <summary>
        /// Single SEPA payment (SEPA-Überweisung)
        /// </summary>
        singlepaymentsepa,
        /// <summary>
        /// Single debit (Lastschrift)
        /// </summary>
        [Obsolete("Use singledirectdebitsepa instead for SEPA-compliant payments")]
        singledirectdebit,
        /// <summary>
        /// Single SEPA debit (SEPA-Lastschrift)
        /// </summary>
        singledirectdebitsepa,
        /// <summary>
        /// Periodic payment (Dauerauftrag)
        /// </summary>
        [Obsolete("Use periodicsinglepaymentsepa instead for SEPA-compliant payments")]
        periodicsinglepayment,
        /// <summary>
        /// Periodic SEPA payment (SEPA-Dauerauftrag)
        /// </summary>
        periodicsinglepaymentsepa,
        /// <summary>
        /// Contact data
        /// </summary>
        contact,
        /// <summary>
        /// Contact data V2
        /// </summary>
        contact_v2
    }
}
