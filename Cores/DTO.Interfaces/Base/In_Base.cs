namespace DTO.Interfaces
{
    public interface In_Base
    {
        /// <summary>
        /// Thời gian tạo
        /// </summary>
        public DateTime? CreateTime { get; set; }

        /// <summary>
        /// Trạng thái của xóa
        /// </summary>
        public bool IsDelete { get; set; }
    }
}
