namespace Contellation.Genaral.Enums.Server.SqlClient
{
    internal enum EnclaveType
    {
        None = 0,
        /// <summary>
        /// Virtualization Based Security
        /// </summary>
        Vbs = 1,
        /// <summary>
        /// Intel SGX based security
        /// </summary>
        Sgx = 2
    }
}
