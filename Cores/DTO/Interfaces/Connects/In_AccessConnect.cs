namespace DTO.Interfaces.Connects
{
    public interface In_AccessConnect
    {
        /// <summary>
        /// Định danh kết nối
        /// </summary>
        string IdApp { get; set; }

        /// <summary>
        /// Tên ứng dụng
        /// </summary>
        string AppName { get; set; }

        /// <summary>
        /// Mặc định kết nối
        /// </summary>
        bool DefaultConnect { get; set; }

        /// <summary>
        /// Các trường hợp đặt biệt
        /// </summary>
        string Special { get; set; }

        In_ServerAccess ServerAccess { get; set; }
    }
}
