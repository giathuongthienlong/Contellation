namespace Contellation.Custom.Interfaces
{
    interface In_TickTimer
    {
        event EventHandler Tick;
        void Start();
        void Stop();
        TimeSpan Interval { get; set; }
    }
}
