namespace Contellation.Genaral.Structs.Servers
{

    internal readonly struct ResolvedServerSpn(string primary, string? secondary = null)
    {
        public string Primary => primary;

        public string? Secondary => secondary;
    }
}
