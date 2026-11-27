using System.Runtime.Serialization;

namespace Contellation.Genaral.Enums.Https
{
    public enum E_Api
    {
        /// <summary>
        /// Lấy thông tin từ server theo đường dẫn Url đã cung cấp
        /// </summary>
        [EnumMember(Value = "GET")] Get,

        /// <summary>
        /// Giống với GET nhưng response trả về không có body, chỉ có header
        /// </summary>
        [EnumMember(Value = "HEAD")] Head,

        /// <summary>
        /// Gửi thông tin tới server thông qua các parameters HTTP
        /// </summary>
        [EnumMember(Value = "POST")] Post,

        /// <summary>
        /// Ghi đè toàn bộ đối tượng trên server
        /// </summary>
        [EnumMember(Value = "PUT")] Put,

        /// <summary>
        /// Ghi đè các thông tin được thay đổi của đối tượng
        /// </summary>
        [EnumMember(Value = "PATCH")] Patch,

        /// <summary>
        /// xóa resource trên server
        /// </summary>
        [EnumMember(Value = "DELETE")] Delete,

        /// <summary>
        /// Thiết lập một kết nối đến server theo Url
        /// </summary>
        [EnumMember(Value = "CONNECT")] Connect,

        /// <summary>
        /// Mô tả các tùy chọn giao tiếp cho resource
        /// </summary>
        [EnumMember(Value = "OPTIONS")] Options,

        /// <summary>
        /// Thực hiện một bài test loop-back theo đường dẫn đến resource
        /// </summary>
        [EnumMember(Value = "TRACE")] Trace,


        /// <summary>
        /// 
        /// </summary>
        [EnumMember(Value = "QUERY")] Query
    }
}
