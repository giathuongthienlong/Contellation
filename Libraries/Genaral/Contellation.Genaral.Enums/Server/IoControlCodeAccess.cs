namespace Contellation.Genaral.Enums.Server
{
    [Flags]
    internal enum IoControlCodeAccess
    {
        FILE_ANY_ACCESS = 0x00,
        FILE_READ_DATA = 0x01,
        FILE_WRITE_DATA = 0x02
    }
}
