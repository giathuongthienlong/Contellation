// Thêm mới: Thuộc tính cho phép ánh xạ cột/trường nguồn có tên khác với thuộc tính đích.
namespace Contellation.Genaral.Heplers
{
    /// <summary>Chỉ định tên trường nguồn ưu tiên khi dùng <see cref="ObjectMapper"/>.</summary>
    [AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
    public sealed class MapFromAttribute : Attribute
    {
        /// <summary>Khởi tạo thuộc tính với tên trường nguồn.</summary>
        /// <param name="sourceName">Tên cột hoặc trường nguồn.</param>
        public MapFromAttribute(string sourceName)
        {
            if (string.IsNullOrWhiteSpace(sourceName))
                throw new ArgumentException("Tên trường nguồn không được để trống.", nameof(sourceName));
            SourceName = sourceName;
        }

        /// <summary>Tên cột hoặc trường nguồn.</summary>
        public string SourceName { get; }
    }
}
