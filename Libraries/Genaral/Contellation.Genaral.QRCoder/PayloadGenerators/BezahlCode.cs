using Contellation.Genaral.Enums.QRCoder;
using Contellation.General.Exceptions.QRCode;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Contellation.Genaral.QRCoder
{
    public class BezahlCode : Payload
    {
        /*
         * BezahlCode specification: http://www.bezahlcode.de/wp-content/uploads/BezahlCode_TechDok.pdf 
         * SEPA Credit Transfer Guideline: https://www.europeanpaymentscouncil.eu/sites/default/files/kb/file/2024-03/EPC069-12%20v3.1%20Quick%20Response%20Code%20-%20Guidelines%20to%20Enable%20the%20Data%20Capture%20for%20the%20Initiation%20of%20an%20SCT.pdf
         */

        private readonly string? _iban, _bic, _account, _bnc, _sepaReference, _creditorId, _mandateId, _periodicTimeunit;
        private readonly string _name, _reason;
        private readonly decimal _amount;
        private readonly int _postingKey, _periodicTimeunitRotation;
        private readonly Currency _currency;
        private readonly AuthorityType _authority;
        private readonly DateTime _executionDate, _dateOfSignature, _periodicFirstExecutionDate, _periodicLastExecutionDate;

        /// <summary>
        /// Initializes a new instance of the <see cref="BezahlCode"/> class for contact data.
        /// </summary>
        /// <param name="authority">Type of the bank transfer</param>
        /// <param name="name">Name of the receiver (Empfänger)</param>
        /// <param name="account">Bank account (Kontonummer)</param>
        /// <param name="bnc">Bank institute (Bankleitzahl)</param>
        /// <param name="iban">IBAN</param>
        /// <param name="bic">BIC</param>
        /// <param name="reason">Reason (Verwendungszweck)</param>
        public BezahlCode(AuthorityType authority, string name, string account = "", string bnc = "", string iban = "", string bic = "", string reason = "")
            : this(authority, name, account, bnc, iban, bic, 0, string.Empty, 0, null, null, string.Empty, string.Empty, null, reason, 0, string.Empty, Currency.EUR, null, 1) { }

        /// <summary>
        /// Initializes a new instance of the <see cref="BezahlCode"/> class for non-SEPA payments.
        /// </summary>
        /// <param name="authority">Type of the bank transfer</param>
        /// <param name="name">Name of the receiver (Empfänger)</param>
        /// <param name="account">Bank account (Kontonummer)</param>
        /// <param name="bnc">Bank institute (Bankleitzahl)</param>
        /// <param name="amount">Amount (Betrag)</param>
        /// <param name="periodicTimeunit">Unit of intervall for payment ('M' = monthly, 'W' = weekly)</param>
        /// <param name="periodicTimeunitRotation">Intervall for payment. This value is combined with 'periodicTimeunit'</param>
        /// <param name="periodicFirstExecutionDate">Date of first periodic execution</param>
        /// <param name="periodicLastExecutionDate">Date of last periodic execution</param>
        /// <param name="reason">Reason (Verwendungszweck)</param>
        /// <param name="postingKey">Transfer Key (Textschlüssel, z.B. Spendenzahlung = 69)</param>
        /// <param name="currency">Currency (Währung)</param>
        /// <param name="executionDate">Execution date (Ausführungsdatum)</param>
        public BezahlCode(AuthorityType authority, string name, string account, string bnc,
            decimal amount, string periodicTimeunit = "", int periodicTimeunitRotation = 0, DateTime? periodicFirstExecutionDate = null,
            DateTime? periodicLastExecutionDate = null, string reason = "", int postingKey = 0, Currency currency = Currency.EUR, DateTime? executionDate = null)
            : this(authority, name, account, bnc, string.Empty, string.Empty, amount, periodicTimeunit, periodicTimeunitRotation,
                  periodicFirstExecutionDate, periodicLastExecutionDate, string.Empty, string.Empty, null, reason, postingKey, string.Empty, currency, executionDate, 2)
        { }

        /// <summary>
        /// Initializes a new instance of the <see cref="BezahlCode"/> class for SEPA payments.
        /// </summary>
        /// <param name="authority">Type of the bank transfer</param>
        /// <param name="name">Name of the receiver (Empfänger)</param>
        /// <param name="iban">IBAN</param>
        /// <param name="bic">BIC</param>
        /// <param name="amount">Amount (Betrag)</param>
        /// <param name="periodicTimeunit">Unit of intervall for payment ('M' = monthly, 'W' = weekly)</param>
        /// <param name="periodicTimeunitRotation">Intervall for payment. This value is combined with 'periodicTimeunit'</param>
        /// <param name="periodicFirstExecutionDate">Date of first periodic execution</param>
        /// <param name="periodicLastExecutionDate">Date of last periodic execution</param>
        /// <param name="creditorId">Creditor id (Gläubiger ID)</param>
        /// <param name="mandateId">Manadate id (Mandatsreferenz)</param>
        /// <param name="dateOfSignature">Signature date (Erteilungsdatum des Mandats)</param>
        /// <param name="reason">Reason (Verwendungszweck)</param>
        /// <param name="sepaReference">SEPA reference (SEPA-Referenz)</param>
        /// <param name="currency">Currency (Währung)</param>
        /// <param name="executionDate">Execution date (Ausführungsdatum)</param>
        public BezahlCode(AuthorityType authority, string name, string iban, string bic, decimal amount, string periodicTimeunit = "",
            int periodicTimeunitRotation = 0, DateTime? periodicFirstExecutionDate = null, DateTime? periodicLastExecutionDate = null, string creditorId = "",
            string mandateId = "", DateTime? dateOfSignature = null, string reason = "", string sepaReference = "", Currency currency = Currency.EUR, DateTime? executionDate = null)
            : this(authority, name, string.Empty, string.Empty, iban, bic, amount, periodicTimeunit, periodicTimeunitRotation,
                  periodicFirstExecutionDate, periodicLastExecutionDate, creditorId, mandateId, dateOfSignature, reason, 0, sepaReference, currency, executionDate, 3)
        { }

        /// <summary>
        /// Generic constructor. Please use specific (non-SEPA or SEPA) constructor.
        /// </summary>
        /// <param name="authority">Type of the bank transfer</param>
        /// <param name="name">Name of the receiver (Empfänger)</param>
        /// <param name="account">Bank account (Kontonummer)</param>
        /// <param name="bnc">Bank institute (Bankleitzahl)</param>
        /// <param name="iban">IBAN</param>
        /// <param name="bic">BIC</param>
        /// <param name="amount">Amount (Betrag)</param>
        /// <param name="periodicTimeunit">Unit of intervall for payment ('M' = monthly, 'W' = weekly)</param>
        /// <param name="periodicTimeunitRotation">Intervall for payment. This value is combined with 'periodicTimeunit'</param>
        /// <param name="periodicFirstExecutionDate">Date of first periodic execution</param>
        /// <param name="periodicLastExecutionDate">Date of last periodic execution</param>
        /// <param name="creditorId">Creditor id (Gläubiger ID)</param>
        /// <param name="mandateId">Manadate id (Mandatsreferenz)</param>
        /// <param name="dateOfSignature">Signature date (Erteilungsdatum des Mandats)</param>
        /// <param name="reason">Reason (Verwendungszweck)</param>
        /// <param name="postingKey">Transfer Key (Textschlüssel, z.B. Spendenzahlung = 69)</param>
        /// <param name="sepaReference">SEPA reference (SEPA-Referenz)</param>
        /// <param name="currency">Currency (Währung)</param>
        /// <param name="executionDate">Execution date (Ausführungsdatum)</param>
        /// <param name="internalMode">Only used for internal state handdling</param>
        public BezahlCode(AuthorityType authority, string name, string account, string bnc, string iban, string bic, decimal amount, string periodicTimeunit = "",
            int periodicTimeunitRotation = 0, DateTime? periodicFirstExecutionDate = null, DateTime? periodicLastExecutionDate = null, string creditorId = "", string mandateId = "",
            DateTime? dateOfSignature = null, string reason = "", int postingKey = 0, string sepaReference = "", Currency currency = Currency.EUR, DateTime? executionDate = null, int internalMode = 0)
        {
            //Loaded via "contact-constructor"
            if (internalMode == 1)
            {
                if (authority != AuthorityType.contact && authority != AuthorityType.contact_v2)
                {
                    throw new BezahlCodeException("The constructor without an amount may only ne used with authority types 'contact' and 'contact_v2'.");
                }
                if (authority == AuthorityType.contact && (string.IsNullOrEmpty(account) || string.IsNullOrEmpty(bnc)))
                {
                    throw new BezahlCodeException("When using authority type 'contact' the parameters 'account' and 'bnc' must be set.");
                }

                if (authority != AuthorityType.contact_v2)
                {
                    var oldFilled = (!string.IsNullOrEmpty(account) && !string.IsNullOrEmpty(bnc));
                    var newFilled = (!string.IsNullOrEmpty(iban) && !string.IsNullOrEmpty(bic));
                    if ((!oldFilled && !newFilled) || (oldFilled && newFilled))
                    {
                        throw new BezahlCodeException("When using authority type 'contact_v2' either the parameters 'account' and 'bnc' or the parameters 'iban' and 'bic' must be set. Leave the other parameter pair empty.");
                    }
                }
            }
            else if (internalMode == 2)
            {
#pragma warning disable CS0618
                if (authority != AuthorityType.periodicsinglepayment && authority != AuthorityType.singledirectdebit && authority != AuthorityType.singlepayment)
                {
                    throw new BezahlCodeException("The constructor with 'account' and 'bnc' may only be used with 'non SEPA' authority types. Either choose another authority type or switch constructor.");
                }
                if (authority == AuthorityType.periodicsinglepayment && (string.IsNullOrEmpty(periodicTimeunit) || periodicTimeunitRotation == 0))
                {
                    throw new BezahlCodeException("When using 'periodicsinglepayment' as authority type, the parameters 'periodicTimeunit' and 'periodicTimeunitRotation' must be set.");
                }
#pragma warning restore CS0618
            }
            else if (internalMode == 3)
            {
                if (authority != AuthorityType.periodicsinglepaymentsepa && authority != AuthorityType.singledirectdebitsepa && authority != AuthorityType.singlepaymentsepa)
                {
                    throw new BezahlCodeException("The constructor with 'iban' and 'bic' may only be used with 'SEPA' authority types. Either choose another authority type or switch constructor.");
                }
                if (authority == AuthorityType.periodicsinglepaymentsepa && (string.IsNullOrEmpty(periodicTimeunit) || periodicTimeunitRotation == 0))
                {
                    throw new BezahlCodeException("When using 'periodicsinglepaymentsepa' as authority type, the parameters 'periodicTimeunit' and 'periodicTimeunitRotation' must be set.");
                }
            }
            _authority = authority;

            var oldWayFilled = (!string.IsNullOrEmpty(account) && !string.IsNullOrEmpty(bnc));
            var newWayFilled = (!string.IsNullOrEmpty(iban) && !string.IsNullOrEmpty(bic));

            if (name.Length > 70) { throw new BezahlCodeException("(Payee-)Name must be shorter than 71 chars."); }
            _name = name;

            //Limit reason length depending on payment type
            //140 chars for SEPA payments and 27 chars for others 
            var reasonLength = authority == AuthorityType.periodicsinglepaymentsepa || authority == AuthorityType.singledirectdebitsepa || authority == AuthorityType.singlepaymentsepa || (authority == AuthorityType.contact_v2 && newWayFilled) ? 140 : 27;
            if (reason.Length > reasonLength) { throw new BezahlCodeException($"Reasons texts have to be shorter than {reasonLength + 1} chars."); }
            _reason = reason;

            //Non-SEPA payment types
#pragma warning disable CS0618
            if (authority == AuthorityType.periodicsinglepayment || authority == AuthorityType.singledirectdebit || authority == AuthorityType.singlepayment || authority == AuthorityType.contact || (authority == AuthorityType.contact_v2 && oldWayFilled))
            {
#pragma warning restore CS0618

                if (!Regex.IsMatch(account.Replace(" ", ""), @"^[0-9]{1,9}$")) { throw new BezahlCodeException("The account entered isn't valid."); }
                _account = account.Replace(" ", "").ToUpperInvariant();

                if (!Regex.IsMatch(bnc.Replace(" ", ""), @"^[0-9]{1,9}$")) { throw new BezahlCodeException("The bnc entered isn't valid."); }
                _bnc = bnc.Replace(" ", "").ToUpperInvariant();

                if (authority != AuthorityType.contact && authority != AuthorityType.contact_v2)
                {
                    if (postingKey < 0 || postingKey >= 100) { throw new BezahlCodeException("PostingKey must be within 0 and 99."); }
                    _postingKey = postingKey;
                }
            }

            //SEPA payment types
            if (authority == AuthorityType.periodicsinglepaymentsepa || authority == AuthorityType.singledirectdebitsepa || authority == AuthorityType.singlepaymentsepa || (authority == AuthorityType.contact_v2 && newWayFilled))
            {
                if (!PayloadGenerator.IsValidIban(iban)) { throw new BezahlCodeException("The IBAN entered isn't valid."); }
                _iban = iban.Replace(" ", "").ToUpperInvariant();

                if (!PayloadGenerator.IsValidBic(bic)) { throw new BezahlCodeException("The BIC entered isn't valid."); }
                _bic = bic.Replace(" ", "").ToUpperInvariant();

                if (authority != AuthorityType.contact_v2)
                {
                    if (sepaReference.Length > 35) { throw new BezahlCodeException("SEPA reference texts have to be shorter than 36 chars."); }
                    _sepaReference = sepaReference;

                    if (!string.IsNullOrEmpty(creditorId) && !Regex.IsMatch(creditorId.Replace(" ", ""), @"^[a-zA-Z]{2,2}[0-9]{2,2}([A-Za-z0-9]|[\+|\?|/|\-|:|\(|\)|\.|,|']){3,3}([A-Za-z0-9]|[\+|\?|/|\-|:|\(|\)|\.|,|']){1,28}$"))
                    {
                        throw new BezahlCodeException("The creditorId entered isn't valid.");
                    }
                    _creditorId = creditorId;

                    if (!string.IsNullOrEmpty(mandateId) && !Regex.IsMatch(mandateId.Replace(" ", ""), @"^([A-Za-z0-9]|[\+|\?|/|\-|:|\(|\)|\.|,|']){1,35}$")) { throw new BezahlCodeException("The mandateId entered isn't valid."); }
                    _mandateId = mandateId;

                    if (dateOfSignature != null) { _dateOfSignature = (DateTime)dateOfSignature; }

                }
            }

            //Checks for all payment types
            if (authority != AuthorityType.contact && authority != AuthorityType.contact_v2)
            {
                if (amount.ToString(CultureInfo.InvariantCulture).Contains('.') && amount.ToString(CultureInfo.InvariantCulture).Split('.')[1].TrimEnd('0').Length > 2)
                {
                    throw new BezahlCodeException("Amount must have less than 3 digits after decimal point.");
                }
                if (amount < 0.01m || amount > 999999999.99m) { throw new BezahlCodeException("Amount has to at least 0.01 and must be smaller or equal to 999999999.99."); }
                _amount = amount;

                _currency = currency;

                if (executionDate == null) { _executionDate = DateTime.Now; }
                else
                {
                    if (DateTime.Today.Ticks > executionDate.Value.Ticks) { throw new BezahlCodeException("Execution date must be today or in future."); }
                    _executionDate = (DateTime)executionDate;
                }
#pragma warning disable CS0618
                if (authority == AuthorityType.periodicsinglepayment || authority == AuthorityType.periodicsinglepaymentsepa)
#pragma warning restore CS0618
                {
                    if (!periodicTimeunit.Equals("M", StringComparison.OrdinalIgnoreCase) && !periodicTimeunit.Equals("W", StringComparison.OrdinalIgnoreCase))
                    {
                        throw new BezahlCodeException("The periodicTimeunit must be either 'M' (monthly) or 'W' (weekly).");
                    }
                    _periodicTimeunit = periodicTimeunit;

                    if (periodicTimeunitRotation < 1 || periodicTimeunitRotation > 52)
                    {
                        throw new BezahlCodeException("The periodicTimeunitRotation must be 1 or greater. (It means repeat the payment every 'periodicTimeunitRotation' weeks/months.");
                    }
                    _periodicTimeunitRotation = periodicTimeunitRotation;

                    if (periodicFirstExecutionDate != null) { _periodicFirstExecutionDate = (DateTime)periodicFirstExecutionDate; }
                    if (periodicLastExecutionDate != null) { _periodicLastExecutionDate = (DateTime)periodicLastExecutionDate; }
                }
            }
        }

        /// <inheritdoc/>
        public override string ToString()
        {
            var bezahlCodePayload = $"bank://{_authority}?";

            bezahlCodePayload += $"name={Uri.EscapeDataString(_name)}&";

            if (_authority != AuthorityType.contact && _authority != AuthorityType.contact_v2)
            {
                //Handle what is same for all payments
#pragma warning disable CS0618
                if (_authority == AuthorityType.periodicsinglepayment || _authority == AuthorityType.singledirectdebit || _authority == AuthorityType.singlepayment)
#pragma warning restore CS0618
                {
                    bezahlCodePayload += $"account={_account}&";
                    bezahlCodePayload += $"bnc={_bnc}&";
                    if (_postingKey > 0) { bezahlCodePayload += $"postingkey={_postingKey}&"; }
                }
                else
                {
                    bezahlCodePayload += $"iban={_iban}&";
                    bezahlCodePayload += $"bic={_bic}&";

                    if (!string.IsNullOrEmpty(_sepaReference)) { bezahlCodePayload += $"separeference={Uri.EscapeDataString(_sepaReference)}&"; }
                    if (_authority == AuthorityType.singledirectdebitsepa)
                    {
                        if (!string.IsNullOrEmpty(_creditorId)) { bezahlCodePayload += $"creditorid={Uri.EscapeDataString(_creditorId)}&"; }
                        if (!string.IsNullOrEmpty(_mandateId)) { bezahlCodePayload += $"mandateid={Uri.EscapeDataString(_mandateId)}&"; }
                        if (_dateOfSignature != DateTime.MinValue) { bezahlCodePayload += $"dateofsignature={_dateOfSignature.ToString("ddMMyyyy", CultureInfo.InvariantCulture)}&"; }
                    }
                }
                bezahlCodePayload += string.Format(CultureInfo.InvariantCulture, "amount={0:0.00}&", _amount).Replace(".", ",");

                if (!string.IsNullOrEmpty(_reason)) { bezahlCodePayload += $"reason={Uri.EscapeDataString(_reason)}&"; }

                bezahlCodePayload += $"currency={_currency}&";
                bezahlCodePayload += $"executiondate={_executionDate.ToString("ddMMyyyy", CultureInfo.InvariantCulture)}&";
#pragma warning disable CS0618
                if (_authority == AuthorityType.periodicsinglepayment || _authority == AuthorityType.periodicsinglepaymentsepa)
                {
                    bezahlCodePayload += $"periodictimeunit={_periodicTimeunit}&";
                    bezahlCodePayload += $"periodictimeunitrotation={_periodicTimeunitRotation}&";
                    if (_periodicFirstExecutionDate != DateTime.MinValue) { bezahlCodePayload += $"periodicfirstexecutiondate={_periodicFirstExecutionDate.ToString("ddMMyyyy", CultureInfo.InvariantCulture)}&"; }
                    if (_periodicLastExecutionDate != DateTime.MinValue) { bezahlCodePayload += $"periodiclastexecutiondate={_periodicLastExecutionDate.ToString("ddMMyyyy", CultureInfo.InvariantCulture)}&"; }
                }
#pragma warning restore CS0618
            }
            else
            {
                //Handle what is same for all contacts
                if (_authority == AuthorityType.contact)
                {
                    bezahlCodePayload += $"account={_account}&";
                    bezahlCodePayload += $"bnc={_bnc}&";
                }
                else if (_authority == AuthorityType.contact_v2)
                {
                    if (!string.IsNullOrEmpty(_account) && !string.IsNullOrEmpty(_bnc))
                    {
                        bezahlCodePayload += $"account={_account}&";
                        bezahlCodePayload += $"bnc={_bnc}&";
                    }
                    else
                    {
                        bezahlCodePayload += $"iban={_iban}&";
                        bezahlCodePayload += $"bic={_bic}&";
                    }
                }

                if (!string.IsNullOrEmpty(_reason)) { bezahlCodePayload += $"reason={Uri.EscapeDataString(_reason)}&"; }
            }

            return bezahlCodePayload.Trim('&');
        }
    }
}
