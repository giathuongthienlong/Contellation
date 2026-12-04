using Contellation.General.Interfaces.Config;
using System.Globalization;
using System.Reflection;
using System.Threading;
using System.Xml;
using System.Xml.Linq;

namespace Contellation.Genaral.Heplers
{
    public class XML : In_XML
    {
        private const string SettingElementName = "Setting";
        private const string DefaultNameFile = "properties.cfg";

        private bool _explicitFilePath;
        private bool _fileNameOverridden;
        private bool _propertiesDirectoryOverridden;

        #region Propety Config

        private string _NameFile = DefaultNameFile;
        public string NameFile
        {
            get { return _NameFile; }
            set { _NameFile = value ?? string.Empty; }
        }

        private string _RootName = "Configuration";
        public string RootName
        {
            get { return _RootName; }
            set { _RootName = value; }
        }

        private string _ApplicationName = string.Empty;
        public string ApplicationName
        {
            get { return _ApplicationName; }
            set { _ApplicationName = value ?? string.Empty; }
        }

        private string _ApplicationOwner = string.Empty;
        public string ApplicationOwner
        {
            get { return _ApplicationOwner; }
            set { _ApplicationOwner = value ?? string.Empty; }
        }

        private string _ApplicationVersionName = string.Empty;
        public string ApplicationVersionName
        {
            get { return _ApplicationVersionName; }
            set { _ApplicationVersionName = value ?? string.Empty; }
        }

        private string _ApplicationVersionNumber = string.Empty;
        public string ApplicationVersionNumber
        {
            get { return _ApplicationVersionNumber; }
            set { _ApplicationVersionNumber = value ?? string.Empty; }
        }

        private string _PropertiesDirectory = string.Empty;
        /// <summary>
        /// Thư mục chứa file mặc định. Được tính từ ApplicationData và
        /// <see cref="ApplicationOwner"/>, <see cref="ApplicationName"/>, <see cref="ApplicationVersionName"/>
        /// (bỏ qua đoạn rỗng), trừ khi đã gán tường minh.
        /// </summary>
        public string PropertiesDirectory
        {
            get
            {
                if (_propertiesDirectoryOverridden)
                {
                    return _PropertiesDirectory;
                }

                return ComputeDefaultDirectory();
            }
            set
            {
                _PropertiesDirectory = value ?? string.Empty;
                _propertiesDirectoryOverridden = true;
            }
        }

        private string _FileName = string.Empty;
        /// <summary>
        /// Đường dẫn file đang dùng. Với constructor mặc định, được tính từ
        /// <see cref="PropertiesDirectory"/> và <see cref="NameFile"/>; đổi các thuộc tính đường dẫn
        /// sẽ đổi nơi đọc/ghi. Với <see cref="XML(string)"/> hoặc khi đã gán tường minh, giá trị giữ nguyên.
        /// </summary>
        public string FileName
        {
            get
            {
                if (_explicitFilePath || _fileNameOverridden)
                {
                    return _FileName;
                }

                var dir = PropertiesDirectory;
                var name = string.IsNullOrWhiteSpace(NameFile) ? DefaultNameFile : NameFile;
                return string.IsNullOrEmpty(dir) ? Path.GetFullPath(name) : Path.Combine(dir, name);
            }
            set
            {
                _FileName = value ?? string.Empty;
                _fileNameOverridden = true;
            }
        }

        /// <summary>
        /// Mở file cấu hình mặc định trong thư mục ApplicationData,
        /// theo <see cref="ApplicationOwner"/> / <see cref="ApplicationName"/> / <see cref="ApplicationVersionName"/>.
        /// Các thuộc tính này được điền từ assembly khởi động (company, product, version) nếu có.
        /// Gán lại các thuộc tính đó sau khi tạo đối tượng sẽ đổi đường dẫn đọc/ghi.
        /// </summary>
        public XML()
        {
            ApplyAssemblyDefaults();
        }

        /// <summary>
        /// Mở file XML tại đường dẫn chỉ định.
        /// Đường dẫn tương đối được tính từ thư mục chạy ứng dụng (<see cref="AppContext.BaseDirectory"/>).
        /// Đường dẫn này không đổi khi gán <see cref="ApplicationOwner"/>, <see cref="ApplicationName"/> hay <see cref="ApplicationVersionName"/>.
        /// </summary>
        /// <param name="_filePath"> Đường dẫn file cấu hình. </param>
        public XML(string _filePath)
        {
            if (string.IsNullOrWhiteSpace(_filePath))
            {
                throw new ArgumentException("Đường dẫn file cấu hình không được rỗng.", nameof(_filePath));
            }

            ApplyAssemblyDefaults();
            _explicitFilePath = true;
            _FileName = ResolvePath(_filePath);
            var dir = Path.GetDirectoryName(_FileName);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }
        }

        #endregion

        #region (/*======================[ LẤY ELEMENT ]======================*/)

        public List<XElement> GetElements(string _elementName)
        {
            using var _ = EnterFile();
            var root = GetRoot();
            return root?.Elements(_elementName).ToList() ?? new List<XElement>();
        }

        public XElement GetElement(string _elementName, string _attributeName, string _attributeValue)
        {
            using var _ = EnterFile();
            return GetElements(_elementName)
                   .FirstOrDefault(e => e.Attribute(_attributeName)?.Value == _attributeValue)!;
        }

        public List<XElement> GetChildElements(string _parentName, string _parentAttrName,
            string _parentAttrValue, string _childName)
        {
            using var _ = EnterFile();
            var parent = GetElement(_parentName, _parentAttrName, _parentAttrValue);
            return parent?.Elements(_childName).ToList() ?? new List<XElement>();
        }

        public string GetAttribute(XElement _element, string _attributeName)
        {
            return _element?.Attribute(_attributeName)?.Value!;
        }

        #endregion

        #region (/*======================[ THÊM / CẬP NHẬT / XÓA (XElement) ]======================*/)

        public void AddElement(string _elementName,
            Dictionary<string, string> _attributes,
            string? _parentElementName = "",
            string? _parentAttrName = "",
            string? _parentAttrValue = "",
            string? _checkAttrName = "",
            string? _checkAttrValue = "")
        {
            using var _ = EnterFile();
            var root = GetRoot() ?? CreateRoot();
            XElement targetParent = root;

            if (!string.IsNullOrEmpty(_parentElementName) &&
                !string.IsNullOrEmpty(_parentAttrName) &&
                !string.IsNullOrEmpty(_parentAttrValue))
            {
                targetParent = root.Elements(_parentElementName)
                    .FirstOrDefault(e => e.Attribute(_parentAttrName)?.Value == _parentAttrValue)!;

                if (targetParent == null)
                {
                    Console.WriteLine($"Không tìm thấy parent: {_parentElementName} [{_parentAttrName}={_parentAttrValue}]");
                    return;
                }
            }

            if (!string.IsNullOrEmpty(_checkAttrName) && !string.IsNullOrEmpty(_checkAttrValue))
            {
                bool exists = targetParent.Elements(_elementName)
                    .Any(e => e.Attribute(_checkAttrName)?.Value == _checkAttrValue);
                if (exists)
                {
                    Console.WriteLine($"Đã tồn tại {_elementName} với {_checkAttrName}=\"{_checkAttrValue}\" → bỏ qua.");
                    return;
                }
            }

            var newElement = new XElement(_elementName);
            if (_attributes != null)
            {
                foreach (var attr in _attributes) { newElement.SetAttributeValue(attr.Key, attr.Value); }
            }

            targetParent.Add(newElement);
            Save(root);
        }

        public bool UpdateAttribute(
            string _elementName,
            string _keyAttrName,
            string _keyAttrValue,
            string _attrName,
            string _newValue,
            string? _parentElementName = "",
            string? _parentAttrName = "",
            string? _parentAttrValue = "")
        {
            using var _ = EnterFile();
            var root = GetRoot();
            if (root == null) return false;

            var targetElement = FindElement(root, _elementName, _keyAttrName, _keyAttrValue,
                                            _parentElementName, _parentAttrName, _parentAttrValue);

            if (targetElement == null) return false;

            targetElement.SetAttributeValue(_attrName, _newValue);
            Save(root);
            return true;
        }

        public bool DeleteElement(
            string _elementName,
            string _keyAttrName,
            string _keyAttrValue,
            string? _parentElementName = "",
            string? _parentAttrName = "",
            string? _parentAttrValue = "")
        {
            using var _ = EnterFile();
            var root = GetRoot();
            if (root == null) return false;

            var targetElement = FindElement(root, _elementName, _keyAttrName, _keyAttrValue,
                                            _parentElementName, _parentAttrName, _parentAttrValue);

            if (targetElement == null) return false;

            targetElement.Remove();
            Save(root);
            return true;
        }

        #endregion

        #region ====================== LÀM VIỆC VỚI CLASS + INTERFACE (hỗ trợ Nested) ======================

        public List<T> GetAllAs<T>(string? _elementName = "") where T : class, new()
        {
            using var _ = EnterFile();
            _elementName = ElementNameOrType<T>(_elementName);
            return GetElements(_elementName).Select(e => MapToObject<T>(e)).ToList();
        }

        public List<TInterface> GetAllAs<TInterface, TConcrete>(string? _elementName = "")
            where TConcrete : class, TInterface, new()
        {
            using var _ = EnterFile();
            _elementName = ElementNameOrType<TConcrete>(_elementName);

            return GetElements(_elementName)
                   .Select(e => (TInterface)(object)MapToObject<TConcrete>(e)).ToList();
        }

        public T GetAs<T>(string _elementName, string _keyAttrName, string _keyAttrValue) where T : class, new()
        {
            using var _ = EnterFile();
            _elementName = ElementNameOrType<T>(_elementName);
            var element = GetElement(_elementName, _keyAttrName, _keyAttrValue);
            return element == null ? null! : MapToObject<T>(element);
        }

        public TInterface GetAs<TInterface, TConcrete>(string _elementName,
            string _keyAttrName, string _keyAttrValue) where TConcrete : class, TInterface, new()
        {
            using var _ = EnterFile();
            _elementName = ElementNameOrType<TConcrete>(_elementName);
            var element = GetElement(_elementName, _keyAttrName, _keyAttrValue);
            if (element == null) { return default!; }

            return (TInterface)(object)MapToObject<TConcrete>(element);
        }

        public void AddAs<T>(T _item, string? _elementName = "") where T : class
        {
            using var _ = EnterFile();
            _elementName = ElementNameOrType<T>(_elementName);
            var root = GetRoot() ?? CreateRoot();

            var idProp = typeof(T).GetProperty("Id");
            if (idProp != null)
            {
                string idValue = idProp.GetValue(_item)?.ToString()!;
                if (!string.IsNullOrEmpty(idValue) &&
                    root.Elements(_elementName).Any(e => e.Attribute("Id")?.Value == idValue))
                {
                    Console.WriteLine($"Đã tồn tại {_elementName} với Id = {idValue}");
                    return;
                }
            }

            root.Add(CreateElementFromObject(_item, _elementName));
            Save(root);
        }

        /// <summary>
        /// Cập nhật phần tử đã có. Thuộc tính <c>null</c> (kiểu đơn, đối tượng con hoặc danh sách) giữ nguyên XML hiện tại.
        /// Chỉ các giá trị khác <c>null</c> được ghi đè. Danh sách rỗng xóa phần tử danh sách tương ứng.
        /// Chuỗi rỗng ghi đè attribute thành rỗng (cách xóa giá trị đơn).
        /// </summary>
        public bool UpdateAs<T>(T _item, string _keyProperty = "Id", string? _elementName = "") where T : class
        {
            using var _ = EnterFile();
            _elementName = ElementNameOrType<T>(_elementName);
            var keyValue = typeof(T).GetProperty(_keyProperty)?.GetValue(_item)?.ToString();
            if (string.IsNullOrEmpty(keyValue)) { return false; }

            var root = GetRoot();
            if (root == null) { return false; }

            var oldElement = root.Elements(_elementName)
                .FirstOrDefault(e => e.Attribute(_keyProperty)?.Value == keyValue);
            if (oldElement == null) { return false; }

            MergeObjectIntoElement(_item, oldElement);
            Save(root);
            return true;
        }

        public bool DeleteAs<T>(T _item, string _keyProperty = "Id", string? _elementName = "") where T : class
        {
            using var _ = EnterFile();
            _elementName = ElementNameOrType<T>(_elementName);
            var keyValue = typeof(T).GetProperty(_keyProperty)?.GetValue(_item)?.ToString();
            if (string.IsNullOrEmpty(keyValue)) { return false; }

            return DeleteElement(_elementName, _keyProperty, keyValue);
        }

        #endregion

        #region ====================== MAP OBJECT ↔ XML ======================

        /// <summary>
        /// Ánh xạ một XElement sang một đối tượng thuộc kiểu T bằng cách thiết lập các thuộc tính của đối tượng đó một cách đệ quy, 
        /// dựa trên các thuộc tính và các phần tử con của XElement đó.
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="_element"></param>
        /// <returns></returns>
        private static T MapToObject<T>(XElement _element) where T : class, new()
        {
            T obj = new T();
            MapToObjectRecursive(_element, obj);
            return obj;
        }

        /// <summary>
        /// Đệ quy ánh xạ các thuộc tính của một XElement sang các thuộc tính tương ứng của một đối tượng, 
        /// bao gồm cả các thuộc tính phức tạp và danh sách.
        /// </summary>
        /// <param name="_element"></param>
        /// <param name="_obj"></param>
        private static void MapToObjectRecursive(XElement _element, object _obj)
        {
            var props = _obj.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance);

            foreach (var prop in props)
            {
                if (!prop.CanWrite) { continue; }

                // 1. Kiểu đơn giản
                if (IsSimpleType(prop.PropertyType))
                {
                    var attr = _element.Attribute(prop.Name);
                    if (attr != null) { SetValue(prop, _obj, attr.Value); }
                    continue;
                }

                // 2. List / IList / ICollection
                if (IsListType(prop.PropertyType))
                {
                    Type itemType = prop.PropertyType.GetGenericArguments()[0];

                    // Luôn tạo List<T> thật để dễ Add
                    var listType = typeof(List<>).MakeGenericType(itemType);
                    var listInstance = Activator.CreateInstance(listType);
                    var list = (System.Collections.IList)listInstance!;

                    var container = _element.Element(prop.Name);
                    if (container != null)
                    {
                        foreach (var child in container.Elements())
                        {
                            if (IsSimpleType(itemType))
                            {
                                // List kiểu đơn giản (List<string>, List<int>...)
                                object itemValue = Convert.ChangeType(child.Value, itemType);
                                list.Add(itemValue);
                            }
                            else
                            {
                                // List object phức tạp
                                var item = Activator.CreateInstance(itemType);
                                MapToObjectRecursive(child, item!);
                                list.Add(item);
                            }
                        }
                    }

                    prop.SetValue(_obj, listInstance);
                    continue;
                }

                // 3. Object phức tạp
                var childElement = _element.Element(prop.Name);
                if (childElement != null)
                {
                    var childObj = Activator.CreateInstance(prop.PropertyType);
                    MapToObjectRecursive(childElement, childObj!);
                    prop.SetValue(_obj, childObj);
                }
            }
        }

        /// <summary>
        /// Tạo một XElement từ một đối tượng bằng cách ánh xạ các thuộc tính của đối tượng sang các thuộc tính của XElement,
        /// </summary>
        /// <param name="_obj"></param>
        /// <param name="_elementName"></param>
        /// <returns></returns>
        private static XElement CreateElementFromObject(object _obj, string _elementName)
        {
            var element = new XElement(_elementName);
            var props = _obj.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance);

            foreach (var prop in props)
            {
                var value = prop.GetValue(_obj);
                if (value == null) { continue; }

                // 1. Kiểu đơn giản → Attribute
                if (IsSimpleType(prop.PropertyType))
                {
                    element.SetAttributeValue(prop.Name, value.ToString());
                    continue;
                }

                // 2. List / IList
                if (IsListType(prop.PropertyType))
                {
                    var container = new XElement(prop.Name);
                    Type itemType = prop.PropertyType.GetGenericArguments()[0];

                    if (value is System.Collections.IEnumerable enumerable)
                    {
                        foreach (var item in enumerable)
                        {
                            if (item == null) { continue; }

                            if (IsSimpleType(itemType))
                            {
                                // List<string>, List<int>...
                                container.Add(new XElement(itemType.Name, item.ToString()));
                            }
                            else
                            {
                                // List object phức tạp
                                string childName = item.GetType().Name;
                                container.Add(CreateElementFromObject(item, childName));
                            }
                        }
                    }

                    element.Add(container);
                    continue;
                }

                // 3. Object phức tạp
                element.Add(CreateElementFromObject(value, prop.Name));
            }

            return element;
        }
        #endregion

        #region ====================== CÀI ĐẶT DẠNG KHÓA / GIÁ TRỊ ======================

        /// <summary>
        /// Đọc giá trị cài đặt theo khóa (<c>&lt;Setting Key="..." Value="..." /&gt;</c>).
        /// File hoặc khóa chưa có thì trả về <c>null</c>. Khóa có <c>Value</c> rỗng thì trả về chuỗi rỗng.
        /// </summary>
        /// <param name="_key"> Khóa cài đặt. </param>
        public string? GetValue(string _key)
        {
            using var _ = EnterFile();
            return FindSetting(GetRoot(), _key)?.Attribute("Value")?.Value;
        }

        /// <summary>
        /// Đọc giá trị cài đặt theo khóa.
        /// Không có khóa, hoặc <c>Value</c> rỗng / chỉ khoảng trắng, thì trả về <paramref name="_defaultValue"/>.
        /// </summary>
        /// <param name="_key"> Khóa cài đặt. </param>
        /// <param name="_defaultValue"> Giá trị mặc định. </param>
        public string GetValue(string _key, string _defaultValue)
        {
            var raw = GetValue(_key);
            return string.IsNullOrWhiteSpace(raw) ? _defaultValue : raw;
        }

        /// <summary>
        /// Thử đọc giá trị cài đặt theo khóa.
        /// </summary>
        /// <param name="_key"> Khóa cài đặt. </param>
        /// <param name="_value"> Giá trị đọc được, hoặc <c>null</c> nếu không có khóa hoặc <c>Value</c> rỗng / chỉ khoảng trắng. </param>
        /// <returns> <c>true</c> nếu tìm thấy khóa và giá trị không rỗng. </returns>
        public bool TryGetValue(string _key, out string? _value)
        {
            var raw = GetValue(_key);
            if (string.IsNullOrWhiteSpace(raw))
            {
                _value = null;
                return false;
            }

            _value = raw;
            return true;
        }

        /// <summary>
        /// Đọc giá trị cài đặt và chuyển sang kiểu <typeparamref name="T"/>.
        /// Không có khóa, <c>Value</c> rỗng / chỉ khoảng trắng, hoặc không chuyển được thì trả về <c>default</c>.
        /// </summary>
        /// <typeparam name="T"> Kiểu đơn giản: số, bool, chuỗi, enum, Guid, DateTime, ... </typeparam>
        /// <param name="_key"> Khóa cài đặt. </param>
        public T? GetValue<T>(string _key)
        {
            if (!TryGetValue<T>(_key, out var value))
            {
                return default;
            }

            return value;
        }

        /// <summary>
        /// Đọc giá trị cài đặt và chuyển sang kiểu <typeparamref name="T"/>.
        /// Không có khóa, <c>Value</c> rỗng / chỉ khoảng trắng, không chuyển được, hoặc kết quả là <c>null</c>
        /// thì trả về <paramref name="_defaultValue"/>.
        /// </summary>
        public T GetValue<T>(string _key, T _defaultValue)
        {
            if (!TryGetValue<T>(_key, out var value) || value is null)
            {
                return _defaultValue;
            }

            return value;
        }

        /// <summary>
        /// Thử đọc giá trị cài đặt và chuyển sang kiểu <typeparamref name="T"/>.
        /// Dùng văn hóa bất biến (dấu chấm thập phân) để file đọc được trên mọi máy.
        /// </summary>
        /// <returns> <c>true</c> nếu có khóa, giá trị không rỗng, và chuyển kiểu thành công. </returns>
        public bool TryGetValue<T>(string _key, out T? _value)
        {
            _value = default;
            var raw = GetValue(_key);
            if (string.IsNullOrWhiteSpace(raw))
            {
                return false;
            }

            return TryConvert(raw, out _value);
        }

        /// <summary>
        /// Ghi giá trị cài đặt theo khóa. Khóa đã có thì cập nhật, chưa có thì thêm.
        /// File chưa có thì được tạo. Giá trị được ghi ngay xuống đĩa.
        /// </summary>
        /// <param name="_key"> Khóa cài đặt. </param>
        /// <param name="_value"> Giá trị. <c>null</c> được lưu thành chuỗi rỗng. </param>
        public void SetValue(string _key, string? _value)
        {
            if (string.IsNullOrWhiteSpace(_key))
            {
                throw new ArgumentException("Khóa cài đặt không được rỗng.", nameof(_key));
            }
            using var _ = EnterFile();

            var root = GetRoot() ?? CreateRoot();
            var setting = FindSetting(root, _key);
            if (setting == null)
            {
                setting = new XElement(SettingElementName);
                setting.SetAttributeValue("Key", _key);
                root.Add(setting);
            }

            setting.SetAttributeValue("Value", _value ?? string.Empty);
            Save(root);
        }

        /// <summary>
        /// Ghi giá trị cài đặt theo khóa, chuyển <typeparamref name="T"/> sang chuỗi theo văn hóa bất biến.
        /// </summary>
        public void SetValue<T>(string _key, T _value)
        {
            SetValue(_key, FormatValue(_value));
        }

        /// <summary>
        /// Xóa cài đặt theo khóa.
        /// </summary>
        /// <returns> <c>true</c> nếu đã xóa. </returns>
        public bool DeleteValue(string _key)
        {
            if (string.IsNullOrWhiteSpace(_key))
            {
                return false;
            }

            using var _ = EnterFile();
            var root = GetRoot();
            var setting = FindSetting(root, _key);
            if (setting == null)
            {
                return false;
            }

            setting.Remove();
            Save(root);
            return true;
        }

        /// <summary>
        /// Kiểm tra file cấu hình có tồn tại và đọc được hay không.
        /// Lớp này không giữ bộ nhớ đệm: mỗi lần đọc đều lấy nội dung mới nhất trên đĩa,
        /// mỗi lần ghi đều lưu ngay. Không cần gọi lưu hay tải lại riêng.
        /// </summary>
        public bool Reload()
        {
            using var _ = EnterFile();
            return LoadDocument() != null;
        }

        #endregion

        #region ====================== PRIVATE HELPERS ======================

        private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, object> FileLocks = new();

        /// <summary>
        /// Khóa theo đường dẫn file để nhiều đối tượng <see cref="XML"/> cùng một file không ghi đè lẫn nhau.
        /// </summary>
        private object GetFileLock()
        {
            var key = string.IsNullOrWhiteSpace(FileName) ? string.Empty : Path.GetFullPath(FileName);
            return FileLocks.GetOrAdd(key, _ => new object());
        }

        /// <summary>
        /// Điền Owner / Name / Version từ assembly khởi động (hoặc assembly đang chạy) nếu thuộc tính còn rỗng.
        /// </summary>
        private void ApplyAssemblyDefaults()
        {
            var asm = Assembly.GetEntryAssembly() ?? Assembly.GetExecutingAssembly();
            if (asm == null)
            {
                return;
            }

            var company = asm.GetCustomAttribute<AssemblyCompanyAttribute>()?.Company;
            var product = asm.GetCustomAttribute<AssemblyProductAttribute>()?.Product;
            var fileVersion = ReadAssemblyFileVersion(asm);
            var versionName = ReadAssemblyVersionName(asm, fileVersion);

            if (string.IsNullOrWhiteSpace(ApplicationOwner))
            {
                ApplicationOwner = FirstNonEmpty(company, product);
            }

            if (string.IsNullOrWhiteSpace(ApplicationName))
            {
                ApplicationName = FirstNonEmpty(product, asm.GetName().Name);
            }

            if (string.IsNullOrWhiteSpace(ApplicationVersionName))
            {
                ApplicationVersionName = FirstNonEmpty(versionName, fileVersion);
            }

            if (string.IsNullOrWhiteSpace(ApplicationVersionNumber))
            {
                ApplicationVersionNumber = fileVersion;
            }
        }

        private static string FirstNonEmpty(params string?[] _values)
        {
            foreach (var value in _values)
            {
                if (!string.IsNullOrWhiteSpace(value))
                {
                    return value.Trim();
                }
            }

            return string.Empty;
        }

        private static string ReadAssemblyFileVersion(Assembly _asm)
        {
            var location = _asm.Location;
            if (!string.IsNullOrEmpty(location))
            {
                try
                {
                    var fvi = System.Diagnostics.FileVersionInfo.GetVersionInfo(location);
                    if (!string.IsNullOrWhiteSpace(fvi.FileVersion))
                    {
                        return fvi.FileVersion.Trim();
                    }
                }
                catch (ArgumentException)
                {
                }
                catch (FileNotFoundException)
                {
                }
            }

            var attr = _asm.GetCustomAttribute<AssemblyFileVersionAttribute>()?.Version;
            return string.IsNullOrWhiteSpace(attr) ? string.Empty : attr.Trim();
        }

        private static string ReadAssemblyVersionName(Assembly _asm, string _fileVersion)
        {
            var info = _asm.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
            if (!string.IsNullOrWhiteSpace(info))
            {
                var plus = info.IndexOf('+');
                var trimmed = plus >= 0 ? info.Substring(0, plus) : info;
                if (!string.IsNullOrWhiteSpace(trimmed))
                {
                    return trimmed.Trim();
                }
            }

            if (!string.IsNullOrWhiteSpace(_fileVersion))
            {
                return _fileVersion;
            }

            var version = _asm.GetName().Version;
            return version == null ? string.Empty : version.ToString();
        }

        /// <summary>
        /// ApplicationData cộng Owner / Name / VersionName, bỏ qua đoạn rỗng.
        /// </summary>
        private string ComputeDefaultDirectory()
        {
            var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            var segments = new List<string>();
            if (!string.IsNullOrEmpty(appData))
            {
                segments.Add(appData);
            }

            foreach (var part in new[] { ApplicationOwner, ApplicationName, ApplicationVersionName })
            {
                if (!string.IsNullOrWhiteSpace(part))
                {
                    segments.Add(part.Trim());
                }
            }

            return segments.Count == 0 ? "." : Path.Combine(segments.ToArray());
        }

        private string GetLegacyDefaultFileName()
        {
            var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            var name = string.IsNullOrWhiteSpace(NameFile) ? DefaultNameFile : NameFile;
            return string.IsNullOrEmpty(appData) ? Path.GetFullPath(name) : Path.Combine(appData, name);
        }

        private static bool SamePath(string _left, string _right)
        {
            var comparison = OperatingSystem.IsWindows()
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal;
            return string.Equals(Path.GetFullPath(_left), Path.GetFullPath(_right), comparison);
        }

        /// <summary>
        /// File mặc định mới chưa có nhưng file cũ (trực tiếp trong ApplicationData) còn thì đọc file cũ.
        /// Lần ghi đầu tiên sẽ lưu sang đường dẫn mới; file cũ được giữ lại.
        /// </summary>
        private string GetReadPath()
        {
            var target = FileName;
            if (string.IsNullOrWhiteSpace(target) || File.Exists(target))
            {
                return target;
            }

            if (_explicitFilePath || _fileNameOverridden || _propertiesDirectoryOverridden)
            {
                return target;
            }

            var legacy = GetLegacyDefaultFileName();
            if (File.Exists(legacy) && !SamePath(legacy, target))
            {
                return legacy;
            }

            return target;
        }

        /// <summary>
        /// Đường dẫn tuyệt đối giữ nguyên. Đường dẫn tương đối tính từ thư mục chạy ứng dụng.
        /// </summary>
        private static string ResolvePath(string _filePath)
        {
            if (Path.IsPathRooted(_filePath))
            {
                return Path.GetFullPath(_filePath);
            }

            return Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, _filePath));
        }

        /// <summary>
        /// Tên element rỗng hoặc chỉ khoảng trắng thì dùng tên kiểu <typeparamref name="T"/>.
        /// </summary>
        private static string ElementNameOrType<T>(string? _elementName)
        {
            return string.IsNullOrWhiteSpace(_elementName) ? typeof(T).Name : _elementName;
        }

        private static XmlReaderSettings CreateReaderSettings()
        {
            return new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
                IgnoreComments = false
            };
        }

        /// <summary>
        /// Đọc document. File chưa có hoặc rỗng thì trả về null (không ném lỗi).
        /// Cấm DTD và không phân giải thực thể ngoài (chống XXE).
        /// </summary>
        private XDocument? LoadDocument()
        {
            var path = GetReadPath();
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            {
                return null;
            }

            var info = new FileInfo(path);
            if (info.Length == 0)
            {
                return null;
            }

            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            using var reader = XmlReader.Create(stream, CreateReaderSettings());
            return XDocument.Load(reader);
        }

        private XElement? GetRoot()
        {
            var doc = LoadDocument();
            if (doc == null)
            {
                return null;
            }

            return doc.Element(RootName) ?? doc.Root;
        }

        private XElement CreateRoot()
        {
            var root = new XElement(RootName);
            Save(root);
            return root;
        }

        /// <summary>
        /// Ghi an toàn: ghi ra file tạm cùng thư mục rồi thay thế file đích.
        /// </summary>
        private void Save(XElement? _root)
        {
            if (_root == null || string.IsNullOrWhiteSpace(FileName))
            {
                return;
            }

            var dir = Path.GetDirectoryName(FileName);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            var tmp = FileName + "." + Guid.NewGuid().ToString("N") + ".tmp";
            RemoveWhitespaceText(_root);
            var doc = new XDocument(new XDeclaration("1.0", "utf-8", null), _root);
            var settings = new XmlWriterSettings
            {
                Encoding = new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
                Indent = true
            };

            try
            {
                using (var stream = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None))
                using (var writer = XmlWriter.Create(stream, settings))
                {
                    doc.Save(writer);
                }

                File.Move(tmp, FileName, overwrite: true);
            }
            finally
            {
                if (File.Exists(tmp))
                {
                    File.Delete(tmp);
                }
            }
        }


        /// <summary>
        /// Bỏ các nút chỉ chứa khoảng trắng để file ghi ra được thụt dòng đều.
        /// Không đụng tới nội dung chữ có ký tự khác khoảng trắng.
        /// </summary>
        private static void RemoveWhitespaceText(XElement _root)
        {
            var blanks = _root.DescendantNodes()
                .OfType<XText>()
                .Where(n => string.IsNullOrWhiteSpace(n.Value))
                .ToList();
            foreach (var blank in blanks)
            {
                blank.Remove();
            }
        }

        private static XElement FindElement(XElement _root, string _elementName, string _keyAttrName, string _keyAttrValue,
                                     string? _parentElementName, string? _parentAttrName, string? _parentAttrValue)
        {
            if (!string.IsNullOrEmpty(_parentElementName))
            {
                var parent = _root.Elements(_parentElementName)
                    .FirstOrDefault(e => e.Attribute(_parentAttrName!)?.Value == _parentAttrValue);

                return parent?.Elements(_elementName)
                    .FirstOrDefault(e => e.Attribute(_keyAttrName)?.Value == _keyAttrValue)!;
            }

            return _root.Elements(_elementName)
                       .FirstOrDefault(e => e.Attribute(_keyAttrName)?.Value == _keyAttrValue)!;
        }

        /// <summary>
        /// Hàm kiểm tra List
        /// </summary>
        /// <param name="_type"></param>
        /// <returns></returns>
        private static bool IsListType(Type _type)
        {
            if (_type == null || !_type.IsGenericType) return false;

            Type generic = _type.GetGenericTypeDefinition();
            return generic == typeof(List<>)
                || generic == typeof(IList<>)
                || generic == typeof(ICollection<>)
                || generic == typeof(IEnumerable<>);
        }

        private static bool IsSimpleType(Type _type)
        {
            if (_type == null) return false;
            Type actualType = Nullable.GetUnderlyingType(_type) ?? _type;

            return actualType.IsPrimitive
                || actualType == typeof(string)
                || actualType == typeof(decimal)
                || actualType == typeof(DateTime)
                || actualType == typeof(DateTimeOffset)
                || actualType == typeof(Guid)
                || actualType == typeof(TimeSpan)
                || actualType.IsEnum;
        }

        private static void SetValue(PropertyInfo _prop, object _obj, string _value)
        {
            if (_prop == null || _obj == null || _value == null) { return; }

            Type targetType = Nullable.GetUnderlyingType(_prop.PropertyType) ?? _prop.PropertyType;
            object convertedValue;

            if (targetType == typeof(Guid)) { convertedValue = Guid.Parse(_value); }
            else if (targetType.IsEnum) { convertedValue = Enum.Parse(targetType, _value); }
            else { convertedValue = Convert.ChangeType(_value, targetType); }

            _prop.SetValue(_obj, convertedValue);
        }

        /// <summary>
        /// Gộp đối tượng vào phần tử đã có: bỏ qua thuộc tính <c>null</c>, ghi đè giá trị khác <c>null</c>,
        /// danh sách rỗng thì xóa phần tử danh sách.
        /// </summary>
        private static void MergeObjectIntoElement(object _obj, XElement _element)
        {
            var props = _obj.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance);
            foreach (var prop in props)
            {
                if (!prop.CanRead)
                {
                    continue;
                }

                var value = prop.GetValue(_obj);

                if (IsSimpleType(prop.PropertyType))
                {
                    if (value == null)
                    {
                        continue;
                    }

                    _element.SetAttributeValue(prop.Name, value.ToString());
                    continue;
                }

                if (IsListType(prop.PropertyType))
                {
                    if (value == null)
                    {
                        continue;
                    }

                    if (IsEmptyList(value))
                    {
                        _element.Element(prop.Name)?.Remove();
                        continue;
                    }

                    var container = CreateListContainer(value, prop.Name, prop.PropertyType.GetGenericArguments()[0]);
                    _element.Element(prop.Name)?.Remove();
                    _element.Add(container);
                    continue;
                }

                if (value == null)
                {
                    continue;
                }

                var child = _element.Element(prop.Name);
                if (child == null)
                {
                    _element.Add(CreateElementFromObject(value, prop.Name));
                }
                else
                {
                    MergeObjectIntoElement(value, child);
                }
            }
        }

        private static bool IsEmptyList(object _value)
        {
            if (_value is System.Collections.ICollection collection)
            {
                return collection.Count == 0;
            }

            if (_value is System.Collections.IEnumerable enumerable)
            {
                var enumerator = enumerable.GetEnumerator();
                try
                {
                    return !enumerator.MoveNext();
                }
                finally
                {
                    (enumerator as IDisposable)?.Dispose();
                }
            }

            return false;
        }

        private static XElement CreateListContainer(object _value, string _containerName, Type _itemType)
        {
            var container = new XElement(_containerName);
            if (_value is not System.Collections.IEnumerable enumerable)
            {
                return container;
            }

            foreach (var item in enumerable)
            {
                if (item == null)
                {
                    continue;
                }

                if (IsSimpleType(_itemType))
                {
                    container.Add(new XElement(_itemType.Name, item.ToString()));
                }
                else
                {
                    container.Add(CreateElementFromObject(item, item.GetType().Name));
                }
            }

            return container;
        }

        private FileScope EnterFile()
        {
            return new FileScope(GetFileLock());
        }

        private sealed class FileScope : IDisposable
        {
            private readonly object _gate;

            public FileScope(object _gate)
            {
                this._gate = _gate;
                Monitor.Enter(this._gate);
            }

            public void Dispose()
            {
                Monitor.Exit(_gate);
            }
        }

        private static XElement? FindSetting(XElement? _root, string _key)
        {
            if (_root == null || string.IsNullOrWhiteSpace(_key))
            {
                return null;
            }

            return _root.Elements(SettingElementName)
                .FirstOrDefault(e => string.Equals(e.Attribute("Key")?.Value, _key, StringComparison.Ordinal));
        }

        private static string FormatValue<T>(T _value)
        {
            if (_value == null)
            {
                return string.Empty;
            }

            if (_value is IFormattable formattable)
            {
                return formattable.ToString(null, CultureInfo.InvariantCulture) ?? string.Empty;
            }

            return _value.ToString() ?? string.Empty;
        }

        private static bool TryConvert<T>(string _raw, out T? _value)
        {
            _value = default;
            try
            {
                var target = Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T);

                object converted;
                if (target == typeof(string))
                {
                    converted = _raw;
                }
                else if (target == typeof(Guid))
                {
                    converted = Guid.Parse(_raw);
                }
                else if (target == typeof(bool))
                {
                    if (bool.TryParse(_raw, out var b))
                    {
                        converted = b;
                    }
                    else if (_raw == "1")
                    {
                        converted = true;
                    }
                    else if (_raw == "0")
                    {
                        converted = false;
                    }
                    else
                    {
                        return false;
                    }
                }
                else if (target.IsEnum)
                {
                    converted = Enum.Parse(target, _raw, ignoreCase: true);
                }
                else if (target == typeof(TimeSpan))
                {
                    converted = TimeSpan.Parse(_raw, CultureInfo.InvariantCulture);
                }
                else if (target == typeof(DateTime))
                {
                    converted = DateTime.Parse(_raw, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
                }
                else if (target == typeof(DateTimeOffset))
                {
                    converted = DateTimeOffset.Parse(_raw, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
                }
                else
                {
                    converted = Convert.ChangeType(_raw, target, CultureInfo.InvariantCulture);
                }

                _value = (T)converted;
                return true;
            }
            catch (Exception ex) when (ex is FormatException or InvalidCastException or OverflowException or ArgumentException)
            {
                _value = default;
                return false;
            }
        }

        #endregion

    }
}
