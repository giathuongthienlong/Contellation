using System.Globalization;

namespace Core.Data.Common
{
    internal static class ActivityCorrelator
    {
        internal sealed class ActivityId
        {
            internal readonly Guid Id;
            internal readonly uint Sequence;

            internal ActivityId(Guid? currentActivityId, uint sequence = 1)
            {
                Id = currentActivityId ?? Guid.NewGuid();
                Sequence = sequence;
            }

            public override string ToString()
                => string.Format(CultureInfo.InvariantCulture, "{0}:{1}", Id, Sequence);
        }

        [ThreadStatic]
        private static ActivityId t_tlsActivity;

        internal static ActivityId Current => t_tlsActivity ??= new ActivityId(null);

        internal static ActivityId Next() => t_tlsActivity = new ActivityId(t_tlsActivity?.Id, (t_tlsActivity?.Sequence ?? 0) + 1);
    }
}
