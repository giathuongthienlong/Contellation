namespace DTO.Interfaces.Connects
{
    /// <summary>
    /// Kết nối với 
    /// </summary>
    public interface In_ServerAccess : In_BaseAccess
    {
        /// <summary>
        /// Mã định danh
        /// </summary>
        string Id { get; set; }

        /// <summary>
        /// Tên server kết nối
        /// </summary>
        string ServerName { get; set; }


        string Database { get; set; }

        /// <summary>
        /// Loại kết nối 
        /// </summary>
        int TypeConnect { get; set; }

        /// <summary>
        /// Loại Server kết nối 
        /// </summary>
        int TypeServer { get; set; }

    }
}
