using System;
using System.Collections.Generic;
using System.Text;

namespace Contellation.Genaral.Enums.Server.SqlClient
{
    internal enum SignatureVerificationResult
    {
        /// <summary>
        /// No cached entry exists for the requested CMK metadata. 
        /// The caller must verify the signature with the key store provider.
        /// </summary>
        NotFound,

        /// <summary>
        /// A cached entry exists and indicates that signature verification previously failed.
        /// </summary>
        False,

        /// <summary>
        /// A cached entry exists and indicates that signature verification previously succeeded.
        /// </summary>
        True,
    }
}
