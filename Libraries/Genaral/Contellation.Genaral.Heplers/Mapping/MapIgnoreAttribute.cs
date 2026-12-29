// Thêm mới: Thuộc tính bỏ qua trường không muốn đọc hoặc ghi khi ánh xạ.
namespace Contellation.Genaral.Heplers
{
    /// <summary>Bỏ qua thuộc tính khi dùng <see cref="ObjectMapper"/>, cả ở đối tượng nguồn lẫn đối tượng đích.</summary>
    [AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
    public sealed class MapIgnoreAttribute : Attribute
    {
    }
}
