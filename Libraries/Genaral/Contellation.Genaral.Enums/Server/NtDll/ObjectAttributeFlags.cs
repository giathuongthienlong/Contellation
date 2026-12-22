namespace Contellation.Genaral.Enums.Server
{
    [Flags]
    internal enum ObjectAttributeFlags : uint
    {
        OBJ_INHERIT = 0x00000002,

        OBJ_PERMANENT = 0x00000010,

        OBJ_EXCLUSIVE = 0x00000020,

        OBJ_CASE_INSENSITIVE = 0x00000040,

        OBJ_OPENIF = 0x00000080,

        OBJ_OPENLINK = 0x00000100,

    }
}
