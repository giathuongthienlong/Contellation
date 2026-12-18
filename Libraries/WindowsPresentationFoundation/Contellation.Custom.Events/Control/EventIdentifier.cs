using Contellation.Custom.Extensions;

namespace Contellation.Custom.Events.Control
{
    internal class EventIdentifier
    {
        public long Current { get; internal set; } = 0;

        public long GetNext()
        {
            UpdateIdentifier();
            return Current;
        }

        public bool IsEqual(long storedId) => Current == storedId;

        private void UpdateIdentifier() => Current = DateTime.Now.GetMicroTimestamp();
    }
}
