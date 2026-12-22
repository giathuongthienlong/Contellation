namespace Contellation.General.Interfaces.Server
{
    internal interface In_SqlConfigurableRetryCommandSection : In_SqlConfigurableRetryConnectionSection
    {
        string AuthorizedSqlCondition { get; set; }
    }
}
