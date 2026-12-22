// Thay đổi: Chuẩn hoá tên tham số sang camelCase theo CODING_CONVENTIONS.md (trước đây dùng tiền tố _).
namespace Contellation.General.Converters
{
    /// <summary>
    /// Chuyển tên / giá trị thuộc tính của một đối tượng thành mảng chuỗi.
    /// </summary>
    public static class ClassToArray
    {
        /// <summary>
        /// Lấy tên các thuộc tính công khai của <paramref name="obj"/> thành mảng chuỗi.
        /// </summary>
        /// <typeparam name="T">Kiểu của đối tượng.</typeparam>
        /// <param name="obj">Đối tượng cần đọc tên thuộc tính.</param>
        /// <returns>Mảng tên thuộc tính.</returns>
        public static string[] ConvertNameClassToStringArray<T>(this T obj)
        {
            if (obj is null)
                throw new ArgumentNullException(nameof(obj), "Đối tượng không được null.");

            return typeof(T).GetProperties().Select(prop => prop.Name).ToArray();
        }

        /// <summary>
        /// Lấy giá trị các thuộc tính công khai của <paramref name="obj"/> thành mảng chuỗi.
        /// </summary>
        /// <typeparam name="T">Kiểu của đối tượng.</typeparam>
        /// <param name="obj">Đối tượng cần đọc giá trị thuộc tính.</param>
        /// <returns>Mảng giá trị dạng chuỗi (null thành chuỗi rỗng).</returns>
        public static string[] ConvertValueClassToStringArray<T>(this T obj)
        {
            if (obj is null)
                throw new ArgumentNullException(nameof(obj), "Đối tượng không được null.");

            return typeof(T).GetProperties()
                .Select(prop => prop.GetValue(obj)?.ToString() ?? string.Empty)
                .ToArray();
        }
    }
}
