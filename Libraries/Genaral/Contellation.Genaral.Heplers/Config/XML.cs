using Contellation.General.Interfaces.Config;
using System.Configuration;
using System.Reflection;
using System.Xml.Linq;

namespace Contellation.Genaral.Heplers.Config
{
    public class XML : In_XML
    {
        Configuration config = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);

        public string GetConfig(string _key)
        {
            return ConfigurationManager.AppSettings[_key] ?? string.Empty;// trả về chuỗi rỗng nếu không tìm thấy
        }

        public void SetConfig(string _key, string _value)
        {
            //Nếu _key đã tồn tại thì cập nhật giá trị, nếu không thì thêm mới
            if (config.AppSettings.Settings[_key] != null)
            {
                config.AppSettings.Settings[_key].Value = _value;
            }
            else
            {
                config.AppSettings.Settings.Add(_key, _value);
            }

            // Save the changes in App.config file - lưu các thay đổi vào file cấu hình
            config.Save(ConfigurationSaveMode.Modified);

            // Refresh the appSettings section to reflect the changes - làm mới phần appSettings để phản ánh các thay đổi
            ConfigurationManager.RefreshSection("appSettings");
        }

        #region Propety Config

        private string _NameFile = "properties.cfg";
        public string NameFile 
        { 
            get { return _NameFile; }
            set { _NameFile = value; }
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
            set { _ApplicationName = value; }
        }

        private string _ApplicationOwner = string.Empty;
        public string ApplicationOwner
        {
            get { return _ApplicationName; }
            set { _ApplicationName = value; }
        }

        private string _ApplicationVersionName = string.Empty;
        public string ApplicationVersionName
        {
            get { return _ApplicationVersionName; }
            set { _ApplicationVersionName = value; }
        }

        private string _ApplicationVersionNumber = string.Empty;
        public string ApplicationVersionNumber
        {
            get { return _ApplicationVersionNumber; }
            set { _ApplicationVersionNumber = value; }
        }

        private string _PropertiesDirectory = string.Empty;
        public string PropertiesDirectory
        {
            get { return _PropertiesDirectory; }
            set { _PropertiesDirectory = value; }
        }

        private string _FileName = string.Empty;
        public string FileName
        {
            get { return _FileName; }
            set { _FileName = value; }
        }

        public XML()
        {
            System.Reflection.Assembly assembly = System.Reflection.Assembly.GetExecutingAssembly();

            System.Diagnostics.FileVersionInfo fvi = System.Diagnostics.FileVersionInfo.GetVersionInfo(assembly.Location);
            ApplicationVersionNumber = fvi.FileVersion ?? string.Empty;

            PropertiesDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                ApplicationOwner, ApplicationName, ApplicationVersionName);

            FileName = Path.Combine(PropertiesDirectory, NameFile);
            Directory.CreateDirectory(PropertiesDirectory);
        }

        #endregion

        #region (/*======================[ LẤY ELEMENT ]======================*/)

        public List<XElement> GetElements(string _elementName)
        {
            var root = GetRoot();
            return root?.Elements(_elementName).ToList() ?? new List<XElement>();
        }

        public XElement GetElement(string _elementName, string _attributeName, string _attributeValue)
        {
            return GetElements(_elementName)
                   .FirstOrDefault(e => e.Attribute(_attributeName)?.Value == _attributeValue)!;
        }

        public List<XElement> GetChildElements(string _parentName, string _parentAttrName, 
            string _parentAttrValue, string _childName)
        {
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
            foreach (var attr in _attributes) { newElement.SetAttributeValue(attr.Key, attr.Value); }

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
            _elementName ??= typeof(T).Name;
            return GetElements(_elementName).Select(e => MapToObject<T>(e)).ToList();
        }

        public List<TInterface> GetAllAs<TInterface, TConcrete>(string? _elementName = "")
            where TConcrete : class, TInterface, new()
        {
            _elementName ??= typeof(TConcrete).Name;

            return GetElements(_elementName)
                   .Select(e => (TInterface)(object)MapToObject<TConcrete>(e)).ToList();
        }

        public T GetAs<T>(string _elementName, string _keyAttrName, string _keyAttrValue) where T : class, new()
        {
            _elementName ??= typeof(T).Name;
            var element = GetElement(_elementName, _keyAttrName, _keyAttrValue);
            return element == null ? null! : MapToObject<T>(element);
        }

        public TInterface GetAs<TInterface, TConcrete>(string _elementName, 
            string _keyAttrName, string _keyAttrValue) where TConcrete : class, TInterface, new()
        {
            _elementName ??= typeof(TConcrete).Name;
            var element = GetElement(_elementName, _keyAttrName, _keyAttrValue);
            if (element == null) { return default!; }

            return (TInterface)(object)MapToObject<TConcrete>(element);
        }

        public void AddAs<T>(T _item, string? _elementName = "") where T : class
        {
            _elementName ??= typeof(T).Name;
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

        public bool UpdateAs<T>(T _item, string _keyProperty = "Id", string? _elementName = "") where T : class
        {
            _elementName ??= typeof(T).Name;
            var keyValue = typeof(T).GetProperty(_keyProperty)?.GetValue(_item)?.ToString();
            if (string.IsNullOrEmpty(keyValue)) { return false; }

            var root = GetRoot();
            if (root == null) { return false; }

            var oldElement = root.Elements(_elementName)
                .FirstOrDefault(e => e.Attribute(_keyProperty)?.Value == keyValue);
            if (oldElement == null) { return false; }

            oldElement.Remove();
            root.Add(CreateElementFromObject(_item, _elementName));
            Save(root);
            return true;
        }

        public bool DeleteAs<T>(T _item, string _keyProperty = "Id", string? _elementName = "") where T : class
        {
            _elementName ??= typeof(T).Name;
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

        #region ====================== PRIVATE HELPERS ======================

        private XElement GetRoot()
        {
            if (!File.Exists(FileName)) return null!;
            var doc = XDocument.Load(FileName);
            return doc.Element(RootName) ?? doc.Root!;
        }

        private XElement CreateRoot()
        {
            var root = new XElement(RootName);
            new XDocument(root).Save(FileName);
            return root;
        }

        private void Save(XElement _root)
        {
            if (_root == null) return;
            new XDocument(_root).Save(FileName);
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

        #endregion

    }
}
