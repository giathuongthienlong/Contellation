using Contellation.Genaral.Enums.Server;

namespace Contellation.Genaral.Structs.Servers
{
    internal unsafe struct ObjectAttributes
    {
        public uint Length;

        public IntPtr RootDirectory;

        public UnicodeString* ObjectName;

        public ObjectAttributeFlags Attributes;

        public void* SecurityDescriptor;

        public SecurityQualityOfService* SecurityQoS;

        public ObjectAttributes(
            UnicodeString* objectName,
            ObjectAttributeFlags attributes,
            IntPtr rootDirectory,
            SecurityQualityOfService* securityQos)
        {
            Length = (uint)sizeof(ObjectAttributes);
            RootDirectory = rootDirectory;
            ObjectName = objectName;
            Attributes = attributes;
            SecurityDescriptor = null;
            SecurityQoS = securityQos;
        }
    }
}
