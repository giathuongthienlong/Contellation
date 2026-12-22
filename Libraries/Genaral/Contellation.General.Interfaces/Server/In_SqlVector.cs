namespace Contellation.General.Interfaces.Server
{
    internal interface In_SqlVector
    {
        int Length { get; }

        byte ElementType { get; }

        byte ElementSize { get; }

        byte[] VectorPayload { get; }

        int Size { get; }
    }
}
