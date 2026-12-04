using System.Xml.Linq;

namespace Contellation.General.Interfaces.Config
{
    public interface In_XML
    {
        /// <summary>
        /// Tên File
        /// </summary>
        string NameFile { get; set; }

        /// <summary>
        /// Elemet gốc của file config
        /// </summary>
        string RootName { get; set; }

        /// <summary>
        /// Tên Ứng dụng
        /// </summary>
        string ApplicationName { get; set; }

        /// <summary>
        /// 
        /// </summary>
        string ApplicationOwner { get; set; }

        /// <summary>
        /// Tên Phiên Bản của app
        /// </summary>
        string ApplicationVersionName { get; set; }

        /// <summary>
        /// Phiên bản của APP
        /// </summary>
        string ApplicationVersionNumber { get; set; }

        /// <summary>
        /// Thư mục lưu trữ
        /// </summary>
        string PropertiesDirectory { get; set; }

        /// <summary>
        /// Tên File
        /// </summary>
        string FileName { get; set; }

        /// <summary>
        /// Lấy tất cả các Element theo tên
        /// </summary>
        /// <param name="_elementName"> Tên của Element </param>
        /// <returns></returns>
        List<XElement> GetElements(
            string _elementName
            );

        /// <summary>
        /// Lấy một Element theo tên và giá trị attribute
        /// </summary>
        /// <param name="_elementName"> Tên của Element </param>
        /// <param name="_attributeName"> Tên attribute </param>
        /// <param name="_attributeValue"> Giá trị attribute </param>
        /// <returns></returns>
        XElement GetElement(
            string _elementName, 
            string _attributeName, 
            string _attributeValue
            );

        /// <summary>
        /// Lấy tất cả các Element con của một Element cha theo tên,
        /// </summary>
        /// <param name="_parentName"> Tên của parent _element </param>
        /// <param name="_parentAttrName"> Tên attribute của parent _element </param>
        /// <param name="_parentAttrValue"> Giá trị attribute của parent _element </param>
        /// <param name="_childName"> Tên của child _element </param>
        /// <returns></returns>
        List<XElement> GetChildElements(
            string _parentName, 
            string _parentAttrName,
            string _parentAttrValue, 
            string _childName
            );

        /// <summary>
        /// 
        /// </summary>
        /// <param name="_element"></param>
        /// <param name="_attributeName"></param>
        /// <returns></returns>
        string GetAttribute(
            XElement _element, 
            string _attributeName
            );

        /// <summary>
        /// Thêm một Element mới vào file config, 
        /// có thể chỉ định parent _element và attribute của parent nếu cần
        /// </summary>
        /// <param name="_elementName"> Tên của Element cần thêm </param>
        /// <param name="_attributes"> Các attribute của Element </param>
        /// <param name="_parentElementName"> Tên của parent _element (nếu có) </param>
        /// <param name="_parentAttrName"> Tên attribute của parent _element (nếu có) </param>
        /// <param name="_parentAttrValue"> Giá trị attribute của parent _element (nếu có) </param>
        /// <param name="_checkAttrName"> Tên attribute để kiểm tra (nếu có) </param>
        /// <param name="_checkAttrValue"> Giá trị attribute để kiểm tra (nếu có) </param>
        void AddElement(
            string _elementName, 
            Dictionary<string, string> _attributes,
            string? _parentElementName = "", 
            string? _parentAttrName = "",
            string? _parentAttrValue = "", 
            string? _checkAttrName = "", 
            string? _checkAttrValue = ""
            );

        /// <summary>
        /// Cập nhật giá trị của một attribute trong một Element theo tên, 
        /// _key attribute và giá trị của nó, 
        /// có thể chỉ định parent _element và attribute của parent nếu cần
        /// </summary>
        /// <param name="_elementName"> Tên của Element cần cập nhật </param>
        /// <param name="_keyAttrName"> Tên attribute khóa </param>
        /// <param name="_keyAttrValue"> Giá trị attribute khóa </param>
        /// <param name="_attrName"> Tên attribute cần cập nhật </param>
        /// <param name="_newValue"> Giá trị mới </param>
        /// <param name="_parentElementName"> Tên của parent _element (nếu có) </param>
        /// <param name="_parentAttrName"> Tên attribute của parent _element (nếu có) </param>
        /// <param name="_parentAttrValue"> Giá trị attribute của parent _element (nếu có) </param>
        /// <returns></returns>
        public bool UpdateAttribute(
            string _elementName, 
            string _keyAttrName, 
            string _keyAttrValue,
            string _attrName, 
            string _newValue, 
            string? _parentElementName = "",
            string? _parentAttrName = "", 
            string? _parentAttrValue = ""
            );

        /// <summary>
        /// Xóa một Element theo tên, 
        /// _key attribute và giá trị của nó, 
        /// có thể chỉ định parent _element và attribute của parent nếu cần
        /// </summary>
        /// <param name="_elementName"> Tên của Element cần xóa </param>
        /// <param name="_keyAttrName"> Tên attribute khóa </param>
        /// <param name="_keyAttrValue"> Giá trị attribute khóa </param>
        /// <param name="_parentElementName"> Tên của parent _element (nếu có) </param>
        /// <param name="_parentAttrName"> Tên attribute của parent _element (nếu có) </param>
        /// <param name="_parentAttrValue"> Giá trị attribute của parent _element (nếu có) </param>
        /// <returns></returns>
        public bool DeleteElement(
            string _elementName, 
            string _keyAttrName, 
            string _keyAttrValue,
            string? _parentElementName = "", 
            string? _parentAttrName = "", 
            string? _parentAttrValue = ""
            );

        /* ======================[ LÀM VIỆC VỚI CLASS + INTERFACE(hỗ trợ Nested) ]====================== */

        /// <summary>
        /// 
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="_elementName"></param>
        /// <returns></returns>
        List<T> GetAllAs<T>(
            string? _elementName = ""
            ) where T : class, new();

        /// <summary>
        /// Lấy tất cả theo Interface (cần chỉ định class cụ thể)
        /// </summary>
        /// <example>
        /// Ví dụ: GetAllAs&lt;In_AccessConnect, AccessConnect&gt;(nameof(In_AccessConnect))
        /// </example>
        public List<TInterface> GetAllAs<TInterface, TConcrete>(
            string? _elementName = ""
            ) where TConcrete : class, TInterface, new();

        /// <summary>
        /// Lấy theo Class cụ thể
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="_elementName"></param>
        /// <param name="_keyAttrName"></param>
        /// <param name="_keyAttrValue"></param>
        /// <returns></returns>
        public T GetAs<T>(
            string _elementName, 
            string _keyAttrName, 
            string _keyAttrValue
            ) where T : class, new();

        /// <summary>
        /// Lấy theo Interface
        /// </summary>
        /// <typeparam name="TInterface"></typeparam>
        /// <typeparam name="TConcrete"></typeparam>
        /// <param name="_elementName"></param>
        /// <param name="_keyAttrName"></param>
        /// <param name="_keyAttrValue"></param>
        /// <returns></returns>
        public TInterface GetAs<TInterface, TConcrete>(
            string _elementName,
            string _keyAttrName, 
            string _keyAttrValue
            ) where TConcrete : class, TInterface, new();

        /// <summary>
        /// Thêm theo Class cụ thể
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="_item"></param>
        /// <param name="_elementName"></param>
        public void AddAs<T>(
            T _item, 
            string? _elementName = ""
            ) where T : class;

        /// <summary>
        /// Cập nhật theo Class cụ thể.
        /// Thuộc tính <c>null</c> giữ nguyên XML hiện tại; chỉ giá trị khác <c>null</c> được ghi đè.
        /// Danh sách rỗng xóa phần tử danh sách tương ứng. Chuỗi rỗng ghi đè attribute thành rỗng.
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="_item"></param>
        /// <param name="_keyProperty"></param>
        /// <param name="_elementName"></param>
        /// <returns></returns>
        public bool UpdateAs<T>(
            T _item, 
            string _keyProperty = "Id", 
            string? _elementName = ""
            ) where T : class;

        /// <summary>
        /// Xóa theo Class cụ thể
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="_item"></param>
        /// <param name="_keyProperty"></param>
        /// <param name="_elementName"></param>
        /// <returns></returns>
        public bool DeleteAs<T>(
            T _item, 
            string _keyProperty = "Id", 
            string? _elementName = ""
        ) where T : class;

        /* ======================[ CÀI ĐẶT DẠNG KHÓA / GIÁ TRỊ ]====================== */

        /// <summary>
        /// Đọc giá trị cài đặt theo khóa (<c>&lt;Setting Key="..." Value="..." /&gt;</c>).
        /// File hoặc khóa chưa có thì trả về <c>null</c>. Khóa có <c>Value</c> rỗng thì trả về chuỗi rỗng.
        /// </summary>
        /// <param name="_key"> Khóa cài đặt. </param>
        string? GetValue(string _key);

        /// <summary>
        /// Đọc giá trị cài đặt theo khóa.
        /// Không có khóa, hoặc <c>Value</c> rỗng / chỉ khoảng trắng, thì trả về <paramref name="_defaultValue"/>.
        /// </summary>
        /// <param name="_key"> Khóa cài đặt. </param>
        /// <param name="_defaultValue"> Giá trị mặc định. </param>
        string GetValue(string _key, string _defaultValue);

        /// <summary>
        /// Thử đọc giá trị cài đặt theo khóa.
        /// </summary>
        /// <param name="_key"> Khóa cài đặt. </param>
        /// <param name="_value"> Giá trị đọc được, hoặc <c>null</c> nếu không có khóa hoặc <c>Value</c> rỗng / chỉ khoảng trắng. </param>
        /// <returns> <c>true</c> nếu tìm thấy khóa và giá trị không rỗng. </returns>
        bool TryGetValue(string _key, out string? _value);

        /// <summary>
        /// Đọc giá trị cài đặt và chuyển sang kiểu <typeparamref name="T"/>.
        /// Không có khóa, <c>Value</c> rỗng / chỉ khoảng trắng, hoặc không chuyển được thì trả về <c>default</c>.
        /// </summary>
        /// <typeparam name="T"> Kiểu đơn giản: số, bool, chuỗi, enum, Guid, DateTime, ... </typeparam>
        /// <param name="_key"> Khóa cài đặt. </param>
        T? GetValue<T>(string _key);

        /// <summary>
        /// Đọc giá trị cài đặt và chuyển sang kiểu <typeparamref name="T"/>.
        /// Không có khóa, <c>Value</c> rỗng / chỉ khoảng trắng, không chuyển được, hoặc kết quả là <c>null</c>
        /// thì trả về <paramref name="_defaultValue"/>.
        /// </summary>
        T GetValue<T>(string _key, T _defaultValue);

        /// <summary>
        /// Thử đọc giá trị cài đặt và chuyển sang kiểu <typeparamref name="T"/>.
        /// </summary>
        /// <returns> <c>true</c> nếu có khóa, giá trị không rỗng, và chuyển kiểu thành công. </returns>
        bool TryGetValue<T>(string _key, out T? _value);

        /// <summary>
        /// Ghi giá trị cài đặt theo khóa. Khóa đã có thì cập nhật, chưa có thì thêm.
        /// File chưa có thì được tạo. Giá trị được ghi ngay xuống đĩa.
        /// </summary>
        /// <param name="_key"> Khóa cài đặt. </param>
        /// <param name="_value"> Giá trị. <c>null</c> được lưu thành chuỗi rỗng. </param>
        void SetValue(string _key, string? _value);

        /// <summary>
        /// Ghi giá trị cài đặt theo khóa, chuyển <typeparamref name="T"/> sang chuỗi theo văn hóa bất biến.
        /// </summary>
        void SetValue<T>(string _key, T _value);

        /// <summary>
        /// Xóa cài đặt theo khóa.
        /// </summary>
        /// <returns> <c>true</c> nếu đã xóa. </returns>
        bool DeleteValue(string _key);

        /// <summary>
        /// Kiểm tra file cấu hình có tồn tại và đọc được hay không.
        /// Mỗi lần đọc đều lấy nội dung mới nhất trên đĩa; mỗi lần ghi đều lưu ngay.
        /// </summary>
        bool Reload();
    }
}
