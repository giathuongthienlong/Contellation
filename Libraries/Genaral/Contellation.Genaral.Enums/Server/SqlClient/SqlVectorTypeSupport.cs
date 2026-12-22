namespace Contellation.Genaral.Enums.Server
{
    public enum SqlVectorTypeSupport
    {
        Off = 0,  // Vector columns are returned as varchar(max) containing a JSON array.

        V1 = 1,   // Vectors with a float32 base type are exchanged in their binary form.

        V2 = 2,   // Adds float16 to the base types exchanged in their binary form.
    }
}
