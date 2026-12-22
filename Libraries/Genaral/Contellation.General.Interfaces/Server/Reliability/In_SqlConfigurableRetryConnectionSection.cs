namespace Contellation.General.Interfaces.Server
{
    interface In_SqlConfigurableRetryConnectionSection
    {
        TimeSpan DeltaTime { get; set; }

        TimeSpan MaxTimeInterval { get; set; }

        TimeSpan MinTimeInterval { get; set; }

        int NumberOfTries { get; set; }

        string RetryLogicType { get; set; }

        string RetryMethod { get; set; }

        string TransientErrors { get; set; }
    }
}
