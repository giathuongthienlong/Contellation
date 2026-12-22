using Contellation.Genaral.Enums.Server;
using Contellation.Genaral.Structs.Servers;
using System.Runtime.InteropServices;

namespace Interop.Windows.NtDll
{
    internal sealed class NtDll
    {
        private const string DllName = "ntdll.dll";

        [DllImport(DllName, ExactSpelling = true)]
        public static extern uint RtlNtStatusToDosError(int Status);

        internal static unsafe (int status, IntPtr handle) CreateFile(
            string path,
            byte[] eaName,
            byte[] eaValue,

            DesiredAccess desiredAccess,
            FileAttributes fileAttributes,
            FileShare shareAccess,
            CreateDisposition createDisposition,
            CreateOptions createOptions

#if NETFRAMEWORK
            ,ImpersonationLevel impersonationLevel,
            bool isDynamicTracking,
            bool isEffectiveOnly
#endif
        )
        {
            int eaHeaderSize = sizeof(FileFullEaInformation);
            int eaBufferSize = eaHeaderSize + eaName.Length + eaValue.Length;
            Span<byte> eaBuffer = stackalloc byte[eaBufferSize];

            fixed (char* pPath = path)
            fixed (byte* pEaBuffer = eaBuffer)
            {
                UnicodeString ucPath = new UnicodeString(pPath, path.Length);

#if NETFRAMEWORK
                SecurityQualityOfService qos = new SecurityQualityOfService(
                    impersonationLevel,
                    isDynamicTracking,
                    isEffectiveOnly);
                SecurityQualityOfService* pQos = &qos;
#else
                SecurityQualityOfService* pQos = null;
#endif

                ObjectAttributes attributes = new ObjectAttributes(
                    objectName: &ucPath,
                    attributes: ObjectAttributeFlags.OBJ_CASE_INSENSITIVE,
                    rootDirectory: IntPtr.Zero,
                    securityQos: pQos);

                FileFullEaInformation* pEaObj = (FileFullEaInformation*)pEaBuffer;
                pEaObj->NextEntryOffset = 0;
                pEaObj->Flags = 0;
                pEaObj->EaNameLength = (byte)(eaName.Length - 1); 
                pEaObj->EaValueLength = (ushort)eaValue.Length;

                // Step 2) Write the contents
                eaName.AsSpan().CopyTo(eaBuffer.Slice(eaHeaderSize));
                eaValue.AsSpan().CopyTo(eaBuffer.Slice(eaHeaderSize + eaName.Length));

                int status = NtCreateFile(
                    out IntPtr handle,
                    desiredAccess,
                    ref attributes,
                    IoStatusBlock: out _,
                    AllocationSize: null,
                    fileAttributes,
                    shareAccess,
                    createDisposition,
                    createOptions,
                    pEaBuffer,
                    (uint)eaBufferSize);
                return (status, handle);
            }
        }

        [DllImport(DllName, CharSet = CharSet.Unicode, ExactSpelling = true)]
        private static extern unsafe int NtCreateFile(
            out IntPtr FileHandle,
            DesiredAccess DesiredAccess,
            ref ObjectAttributes ObjectAttributes,
            out IoStatusBlock IoStatusBlock,
            long* AllocationSize,
            FileAttributes FileAttributes,
            FileShare ShareAccess,
            CreateDisposition CreateDisposition,
            CreateOptions CreateOptions,
            void* EaBuffer,
            uint EaLength);
    }
}
