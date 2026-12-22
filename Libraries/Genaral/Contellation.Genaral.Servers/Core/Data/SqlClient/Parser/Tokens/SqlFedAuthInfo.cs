#nullable enable

namespace Core.Data.SqlClient.Parser.Tokens
{
    internal sealed class SqlFedAuthInfo
    {
        internal SqlFedAuthInfo(string spn, string stsurl)
        {
            Spn = spn;
            StsUrl = stsurl;
        }

        internal string Spn { get; }

        internal string StsUrl { get; }

        public override string ToString()
        {
            return $"SPN: {Spn}, STSURL: {StsUrl}";
        }
    }
}
