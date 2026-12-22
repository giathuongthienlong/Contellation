using Contellation.Genaral.Enums.Server;
using System.Runtime.InteropServices;

namespace Contellation.Genaral.Structs.Servers
{
    [StructLayout(LayoutKind.Sequential)]
    internal unsafe struct SecurityQualityOfService
    {
        public SecurityQualityOfService(
            ImpersonationLevel impersonationLevel,
            bool isDynamicTracking,
            bool isEffectiveOnly)
        {
            Length = (uint)sizeof(SecurityQualityOfService);
            ImpersonationLevel = impersonationLevel;
            IsDynamicTracking = isDynamicTracking;
            IsEffectiveOnly = isEffectiveOnly;
        }

        public uint Length { get; }

        public ImpersonationLevel ImpersonationLevel { get; set; }

        public bool IsDynamicTracking { get; set; }

        public bool IsEffectiveOnly { get; set; }
    }
}
