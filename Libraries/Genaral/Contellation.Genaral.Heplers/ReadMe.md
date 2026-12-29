# Contellation.Genaral.Heplers

## Tổng quan

Shared Project chứa các hàm tiện ích dùng chung, namespace `Contellation.Genaral.Heplers`:

- `Config/XML.cs`: đọc/ghi file cấu hình XML, xem [Config/ReadMe.md](Config/ReadMe.md).
- `Mapping/ObjectMapper.cs`: chuyển một đối tượng hoặc tập dữ liệu sang kiểu `T`.

Dùng `ObjectMapper` khi cần chuyển DTO, anonymous object, dictionary, dữ liệu truy vấn hoặc JSON sang một class khác. Toàn bộ bộ ánh xạ chỉ dùng thư viện chuẩn của .NET.

## Tính năng chính

- Nhận POCO, anonymous object, `IDictionary` / `IDictionary<string, object>`, `DataRow`, `DataRowView`, `IDataRecord` / `IDataReader`, `JsonElement`, `JsonDocument` và chuỗi JSON.
- Khớp tên thuộc tính không phân biệt hoa/thường; chỉ ghi vào thuộc tính public có setter public, bỏ qua indexer.
- `[MapFrom("TenCot")]` chỉ định tên trường nguồn ưu tiên; `[MapIgnore]` bỏ qua thuộc tính.
- Chuyển kiểu theo `CultureInfo.InvariantCulture`: kiểu số, `bool`, nullable, enum, `Guid`, ngày giờ; hỗ trợ đối tượng lồng nhau, danh sách, mảng và dictionary.
- Lưu cache thông tin reflection theo từng kiểu và phát hiện tham chiếu vòng.
- Nếu đối tượng nguồn đã thuộc kiểu đích, hàm trả về chính đối tượng đó.

## Cài đặt / Nhúng Shared Project

Tham chiếu thư viện `Contellation.Genaral` hoặc nhúng `Contellation.Genaral.Heplers.projitems`. Bật cờ sau trong project:

```xml
<UseContellationHelpers>true</UseContellationHelpers>
```

Không cần thêm gói NuGet hay phụ thuộc sang Shared Project khác.

## Ví dụ sử dụng

```csharp
using Contellation.Genaral.Heplers;

public class Employee
{
    public int Id { get; set; }

    [MapFrom("FullName")]
    public string Name { get; set; } = string.Empty;

    public int? Age { get; set; }
}

// Từ anonymous object hoặc một đối tượng bất kỳ
Employee employee = ObjectMapper.MapObjectToClass<Employee>(
    new { Id = "15", FullName = "Nguyễn Văn An" });

// Từ dictionary
var data = new Dictionary<string, object?>
{
    ["Id"] = 16,
    ["FullName"] = "Trần Thị Bình",
    ["Age"] = DBNull.Value
};
Employee fromDictionary = ObjectMapper.MapObjectToClass<Employee>(data);

// Từ DataRow và JSON
Employee fromRow = ObjectMapper.MapObjectToClass<Employee>(dataTable.Rows[0]);
Employee fromJson = ObjectMapper.MapObjectToClass<Employee>(
    "{\"id\":17,\"FullName\":\"Lê Minh\"}");

// Xác định kiểu đích lúc chạy
object dynamicTarget = ObjectMapper.MapObjectToClass(data, typeof(Employee));

// Chuyển cả tập dữ liệu
List<Employee> employees = ObjectMapper.MapObjectsToList<Employee>(dataTable);
List<Employee> fromReader = ObjectMapper.MapObjectsToList<Employee>(reader);

// Không ném ngoại lệ khi chuyển đổi thất bại
if (!ObjectMapper.TryMapObjectToClass<Employee>(data, out Employee? result, out string? error))
{
    Console.WriteLine(error);
}
```

## Lưu ý

- Nguồn `null` hoặc `DBNull` ở lời gọi ngoài cùng gây lỗi `ArgumentNullException`. Trường con có giá trị `null` hoặc `DBNull` nhận giá trị mặc định của kiểu đích.
- Trường không tồn tại ở nguồn sẽ giữ nguyên giá trị khởi tạo của đối tượng đích.
- Nếu chuyển đổi thất bại, hàm ném `ObjectMappingException` kèm tên thuộc tính, kiểu nguồn và kiểu đích.
- Với một dòng của `IDataReader`, `MapObjectToClass` chỉ đọc dòng hiện tại. `MapObjectsToList` đọc tiếp đến hết reader. Cả hai đều không đóng hoặc giải phóng reader.
- Nếu nguồn đã là kiểu đích, kết quả là cùng một thể hiện, không phải bản sao.
- Các chức năng cấu hình XML hiện có không thay đổi.
