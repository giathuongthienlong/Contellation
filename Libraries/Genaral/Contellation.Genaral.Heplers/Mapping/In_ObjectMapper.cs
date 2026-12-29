// Thêm mới: Hợp đồng ánh xạ dạng thể hiện để tiêm phụ thuộc (DI), giả lập khi kiểm thử và thay thế cài đặt.
// Đặt cùng Shared Project Helpers để gói này vẫn tự hoạt động khi các gói khác bị tắt.
using System.Collections;
using System.Data;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;

namespace Contellation.Genaral.Heplers
{
    /// <summary>
    /// Cung cấp đầy đủ các thao tác của <see cref="ObjectMapper"/> dưới dạng phương thức thể hiện,
    /// dùng được với DI và kiểm thử đơn vị.
    /// </summary>
    /// <example>
    /// <code>
    /// services.AddSingleton&lt;In_ObjectMapper, ObjectMapperService&gt;();
    /// </code>
    /// </example>
    public interface In_ObjectMapper
    {
        /// <summary>Chuyển đối tượng nguồn sang kiểu <typeparamref name="T"/>.</summary>
        /// <typeparam name="T">Kiểu đích có constructor không tham số.</typeparam>
        /// <param name="source">POCO, anonymous object, dictionary, DataRow, IDataRecord, JsonElement hoặc chuỗi JSON.</param>
        /// <returns>Đối tượng kiểu <typeparamref name="T"/>; nếu nguồn đã là <typeparamref name="T"/> thì trả về chính nguồn.</returns>
        T MapObjectToClass<T>(object? source) where T : new();

        /// <summary>Chuyển đối tượng nguồn sang kiểu đích xác định trong lúc chạy.</summary>
        /// <param name="source">Dữ liệu nguồn.</param>
        /// <param name="targetType">Kiểu đích.</param>
        /// <returns>Đối tượng thuộc <paramref name="targetType"/>.</returns>
        object MapObjectToClass(object? source, Type targetType);

        /// <summary>Chuyển một tập dữ liệu sang danh sách <typeparamref name="T"/>.</summary>
        /// <typeparam name="T">Kiểu của từng phần tử đích.</typeparam>
        /// <param name="source">Tập dữ liệu; có thể là mảng JSON dưới dạng JsonElement.</param>
        /// <returns>Danh sách các đối tượng đã chuyển.</returns>
        List<T> MapObjectsToList<T>(IEnumerable? source) where T : new();

        /// <summary>Chuyển toàn bộ dòng của <see cref="DataTable"/> sang danh sách <typeparamref name="T"/>.</summary>
        /// <param name="source">Bảng dữ liệu nguồn.</param>
        /// <returns>Danh sách kết quả.</returns>
        List<T> MapObjectsToList<T>(DataTable source) where T : new();

        /// <summary>Đọc lần lượt <see cref="IDataReader"/> đến hết và chuyển sang danh sách; không đóng reader của bên gọi.</summary>
        /// <param name="source">Reader dữ liệu.</param>
        /// <returns>Danh sách kết quả.</returns>
        List<T> MapObjectsToList<T>(IDataReader source) where T : new();

        /// <summary>Đọc lần lượt <see cref="System.Data.Common.DbDataReader"/> đến hết và chuyển sang danh sách; không đóng reader của bên gọi.</summary>
        /// <param name="source">Reader cơ sở dữ liệu cụ thể.</param>
        /// <returns>Danh sách kết quả.</returns>
        List<T> MapObjectsToList<T>(System.Data.Common.DbDataReader source) where T : new();

        /// <summary>Chuyển mảng JSON dạng chuỗi hoặc JsonElement sang danh sách <typeparamref name="T"/>.</summary>
        /// <param name="source">Chuỗi chứa mảng JSON.</param>
        /// <returns>Danh sách kết quả.</returns>
        List<T> MapObjectsToList<T>(string source) where T : new();

        /// <summary>Chuyển mảng JSON sang danh sách <typeparamref name="T"/>.</summary>
        /// <param name="source">JsonElement chứa mảng.</param>
        /// <returns>Danh sách kết quả.</returns>
        List<T> MapObjectsToList<T>(JsonElement source) where T : new();

        /// <summary>Thử chuyển đối tượng mà không ném ngoại lệ ra ngoài.</summary>
        /// <param name="source">Dữ liệu nguồn.</param>
        /// <param name="result">Kết quả khi thành công; ngược lại là giá trị mặc định.</param>
        /// <param name="error">Thông báo lỗi tiếng Việt khi thất bại; ngược lại là null.</param>
        /// <returns>True nếu chuyển đổi thành công.</returns>
        bool TryMapObjectToClass<T>(object? source, [MaybeNullWhen(false)] out T result, out string? error) where T : new();

        /// <summary>Chuyển đối tượng nguồn sang <typeparamref name="TClass"/> và trả về dưới dạng <typeparamref name="TInterface"/>.</summary>
        /// <typeparam name="TInterface">Interface (hoặc lớp cơ sở) muốn nhận về.</typeparam>
        /// <typeparam name="TClass">Class cụ thể cài đặt <typeparamref name="TInterface"/> và có constructor không tham số.</typeparam>
        /// <param name="source">Dữ liệu nguồn.</param>
        /// <returns>Đối tượng <typeparamref name="TClass"/> được trả về theo kiểu <typeparamref name="TInterface"/>.</returns>
        /// <example>
        /// <code>
        /// In_Login login = ObjectMapper.MapObjectToClass&lt;In_Login, En_Login&gt;(request);
        /// </code>
        /// </example>
        TInterface MapObjectToClass<TInterface, TClass>(object? source) where TClass : class, TInterface, new();

        /// <summary>Chuyển một tập dữ liệu sang danh sách <typeparamref name="TInterface"/>, mỗi phần tử là <typeparamref name="TClass"/>.</summary>
        /// <typeparam name="TInterface">Interface (hoặc lớp cơ sở) muốn nhận về.</typeparam>
        /// <typeparam name="TClass">Class cụ thể cài đặt <typeparamref name="TInterface"/> và có constructor không tham số.</typeparam>
        /// <param name="source">Tập dữ liệu; có thể là mảng JSON dưới dạng JsonElement.</param>
        /// <returns>Danh sách kết quả theo kiểu <typeparamref name="TInterface"/>.</returns>
        List<TInterface> MapObjectsToList<TInterface, TClass>(IEnumerable? source) where TClass : class, TInterface, new();

        /// <summary>Chuyển toàn bộ dòng của <see cref="DataTable"/> sang danh sách <typeparamref name="TInterface"/>.</summary>
        /// <typeparam name="TInterface">Interface (hoặc lớp cơ sở) muốn nhận về.</typeparam>
        /// <typeparam name="TClass">Class cụ thể cài đặt <typeparamref name="TInterface"/> và có constructor không tham số.</typeparam>
        /// <param name="source">Bảng dữ liệu nguồn.</param>
        /// <returns>Danh sách kết quả theo kiểu <typeparamref name="TInterface"/>.</returns>
        List<TInterface> MapObjectsToList<TInterface, TClass>(DataTable source) where TClass : class, TInterface, new();

        /// <summary>Thử chuyển đối tượng sang <typeparamref name="TClass"/> và trả về <typeparamref name="TInterface"/> mà không ném ngoại lệ ra ngoài.</summary>
        /// <typeparam name="TInterface">Interface (hoặc lớp cơ sở) muốn nhận về.</typeparam>
        /// <typeparam name="TClass">Class cụ thể cài đặt <typeparamref name="TInterface"/> và có constructor không tham số.</typeparam>
        /// <param name="source">Dữ liệu nguồn.</param>
        /// <param name="result">Kết quả khi thành công; ngược lại là null.</param>
        /// <param name="error">Thông báo lỗi tiếng Việt khi thất bại; ngược lại là null.</param>
        /// <returns>True nếu chuyển đổi thành công.</returns>
        bool TryMapObjectToClass<TInterface, TClass>(object? source, [MaybeNullWhen(false)] out TInterface? result, out string? error) where TClass : class, TInterface, new();
    }
}
