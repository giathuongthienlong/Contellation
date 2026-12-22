namespace Core.Data.SqlClient.ConnectionPool
{
    internal sealed class NoOpAcquiredLease : RateLimitLease
    {
        public static readonly NoOpAcquiredLease Instance = new();

        private NoOpAcquiredLease()
        {
        }

        public override bool IsAcquired => true;

        public override IEnumerable<string> MetadataNames => Array.Empty<string>();

        public override bool TryGetMetadata(string metadataName, out object? metadata)
        {
            metadata = null;
            return false;
        }

        protected override void Dispose(bool disposing) { }
    }
}
