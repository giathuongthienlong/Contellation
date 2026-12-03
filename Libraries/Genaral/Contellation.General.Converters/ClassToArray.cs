namespace Contellation.General.Converters
{
    public static class ClassToArray
    {
        /// <summary>
        /// Lấy tên các thuộc tính của một lớp và chuyển đổi chúng thành một mảng chuỗi.
        /// </summary>
        /// <typeparam name="T"> Kiểu của đối tượng</typeparam>
        /// <param name="_obj"> Đối tượng cần lấy tên thuộc tính</param>
        /// <returns> Mảng chuỗi chứa tên các thuộc tính</returns>
        /// <exception cref="ArgumentNullException"></exception>
        public static string[] ConvertNameClassToStringArray<T>(this T _obj)
        {
            if (_obj == null)
            {
                throw new ArgumentNullException(nameof(_obj), "The object cannot be null.");
            }


            return typeof(T).GetProperties().Select(prop => prop.Name).ToArray();
        }

        /// <summary>
        /// Lấy giá trị của các thuộc tính của một lớp và chuyển đổi chúng thành một mảng chuỗi.
        /// </summary>
        /// <typeparam name="T"> Kiểu của đối tượng</typeparam>
        /// <param name="_obj"> Đối tượng cần lấy tên thuộc tính</param>
        /// <returns> Mảng chuỗi chứa tên các thuộc tính</returns>
        /// <exception cref="ArgumentNullException"></exception>
        public static string[] ConvertValueClassToStringArray<T>(this T _obj)
        {
            if (_obj == null)
            {
                throw new ArgumentNullException(nameof(_obj), "The object cannot be null.");
            }
            return typeof(T).GetProperties()
                .Select(prop => prop.GetValue(_obj)?.ToString() ?? string.Empty).ToArray();
        }
    }
}
