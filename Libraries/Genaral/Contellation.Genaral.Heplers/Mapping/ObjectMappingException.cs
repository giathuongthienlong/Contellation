// Thêm mới: Ngoại lệ riêng để bên gọi phân biệt lỗi ánh xạ với các lỗi khác.
namespace Contellation.Genaral.Heplers
{
    /// <summary>Ngoại lệ khi chuyển đổi đối tượng thất bại; thông báo nêu rõ thuộc tính và kiểu nguồn, kiểu đích.</summary>
    public sealed class ObjectMappingException : InvalidCastException
    {
        /// <summary>Khởi tạo ngoại lệ ánh xạ.</summary>
        /// <param name="message">Thông báo lỗi.</param>
        /// <param name="innerException">Lỗi gốc.</param>
        public ObjectMappingException(string message, Exception innerException) : base(message, innerException)
        {
        }
    }
}
