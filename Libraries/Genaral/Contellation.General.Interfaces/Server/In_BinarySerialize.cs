namespace Contellation.General.Interfaces.Server
{
    public interface In_BinarySerialize
    {
        void Read(BinaryReader r);
        
        void Write(BinaryWriter w);
    }
}
