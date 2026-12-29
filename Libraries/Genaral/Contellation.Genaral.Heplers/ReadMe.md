# Contellation.Genaral.Heplers

## Tổng quan

Shared Project chứa các hàm tiện ích dùng chung, namespace `Contellation.Genaral.Heplers`:

- `Config/XML.cs`: đọc/ghi file cấu hình XML, xem [Config/ReadMe.md](Config/ReadMe.md).
- `Mapping/ObjectMapper.cs`: chuyển một đối tượng hoặc tập dữ liệu sang kiểu `T`.
- `Mapping/In_ObjectMapper.cs` và `Mapping/ObjectMapperService.cs`: interface và dịch vụ ánh xạ dùng với DI.

Dùng `ObjectMapper` khi cần chuyển DTO, anonymous object, dictionary, dữ liệu truy vấn hoặc JSON sang một class khác. Toàn bộ bộ ánh xạ chỉ dùng thư viện chuẩn của .NET.

## Tính năng chính

- Nhận POCO, anonymous object, `IDictionary` / `IDictionary<string, object>`, `DataRow`, `DataRowView`, `IDataRecord` / `IDataReader`, `JsonElement`, `JsonDocument` và chuỗi JSON.
- Khớp tên thuộc tính không phân biệt hoa/thường; chỉ ghi vào thuộc tính public có setter public, bỏ qua indexer.
- `[MapFrom("TenCot")]` chỉ định tên trường nguồn ưu tiên; `[MapIgnore]` bỏ qua thuộc tính.
- Chuyển kiểu theo `CultureInfo.InvariantCulture`: kiểu số, `bool`, nullable, enum, `Guid`, ngày giờ; hỗ trợ đối tượng lồng nhau, danh sách, mảng và dictionary.
- Lưu cache thông tin reflection theo từng kiểu và phát hiện tham chiếu vòng.
- Nếu đối tượng nguồn đã thuộc kiểu đích, hàm trả về chính đối tượng đó.
- Trả về kết quả theo kiểu interface qua overload `<TInterface, TClass>`, cho một đối tượng hoặc cả danh sách; có bản `TryMapObjectToClass` không ném ngoại lệ.
- `In_ObjectMapper` cung cấp đầy đủ các thao tác của `ObjectMapper`; `ObjectMapperService` chuyển tiếp toàn bộ sang lớp tĩnh.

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

### Ánh xạ sang interface

Interface không thể khởi tạo trực tiếp, vì vậy cần chỉ định thêm class cụ thể cài đặt interface đó:

```csharp
using Contellation.Genaral.Heplers;

public interface In_Login
{
    string Username { get; set; }
    string Password { get; set; }
}

public class En_Login : In_Login
{
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}
```

```csharp
var request = new { Username = "nv001", Password = "mat-khau-mau" };

In_Login login = ObjectMapper.MapObjectToClass<In_Login, En_Login>(request);

List<In_Login> logins = ObjectMapper.MapObjectsToList<In_Login, En_Login>(new[] { request });
List<In_Login> loginsFromTable = ObjectMapper.MapObjectsToList<In_Login, En_Login>(dataTable);

if (ObjectMapper.TryMapObjectToClass<In_Login, En_Login>(request, out In_Login? maybeLogin, out string? mappingError))
{
    Console.WriteLine(maybeLogin?.Username);
}
else
{
    Console.WriteLine(mappingError);
}
```

### Sử dụng qua DI

```csharp
using Contellation.Genaral.Heplers;
using Microsoft.Extensions.DependencyInjection;

services.AddSingleton<In_ObjectMapper, ObjectMapperService>();
```

```csharp
public class LoginHandler
{
    private readonly In_ObjectMapper _mapper;

    // Nhận interface qua constructor để dễ thay thế bằng bản giả lập khi kiểm thử.
    public LoginHandler(In_ObjectMapper mapper)
    {
        _mapper = mapper;
    }

    public In_Login Convert(object request)
        => _mapper.MapObjectToClass<In_Login, En_Login>(request);
}

// Khi ứng dụng không dùng DI, dùng thể hiện dùng chung
In_ObjectMapper defaultMapper = ObjectMapperService.Default;
```

### Sửa lỗi CS1503

Lỗi `CS1503: cannot convert from 'DTO.Authentication.En_LoginResponse' to 'DTO.Interfaces.Authentication.In_Login'` xảy ra khi ánh xạ sang một class **không cài đặt** interface mà tham số của hàm yêu cầu. `En_LoginResponse` là dữ liệu trả về sau khi đăng nhập và không cài đặt `In_Login`, nên không thể truyền vào `LoginAsync`.

Hãy chuyển sang class dữ liệu đầu vào có cài đặt `In_Login` (ví dụ `En_Login : In_Login`; thay bằng tên class thực tế của bạn):

```csharp
// Lỗi CS1503: En_LoginResponse không cài đặt In_Login
// await _authService.LoginAsync(ObjectMapper.MapObjectToClass<En_LoginResponse>(request), ip, userAgent);

// Đúng: En_Login cài đặt In_Login
await _authService.LoginAsync(ObjectMapper.MapObjectToClass<In_Login, En_Login>(request), ip, userAgent);
```

## Lưu ý

- Nguồn `null` hoặc `DBNull` ở lời gọi ngoài cùng gây lỗi `ArgumentNullException`. Trường con có giá trị `null` hoặc `DBNull` nhận giá trị mặc định của kiểu đích.
- Trường không tồn tại ở nguồn sẽ giữ nguyên giá trị khởi tạo của đối tượng đích.
- Nếu chuyển đổi thất bại, hàm ném `ObjectMappingException` kèm tên thuộc tính, kiểu nguồn và kiểu đích.
- Với một dòng của `IDataReader`, `MapObjectToClass` chỉ đọc dòng hiện tại. `MapObjectsToList` đọc tiếp đến hết reader. Cả hai đều không đóng hoặc giải phóng reader.
- Nếu nguồn đã là kiểu đích, kết quả là cùng một thể hiện, không phải bản sao.
- Nếu `MapObjectToClass(object? source, Type targetType)` nhận kiểu đích là interface hoặc lớp trừu tượng mà không thể chuyển đổi, hàm ném `ObjectMappingException` và gợi ý dùng `MapObjectToClass<TInterface, TClass>(source)`. Các trường hợp đang hoạt động trước đây vẫn giữ nguyên: nguồn đã thuộc kiểu đích thì trả về chính nguồn; các interface tập hợp và dictionary mà bộ ánh xạ hỗ trợ vẫn được chuyển đổi bình thường.
- Các hàm `public` cũ của `ObjectMapper` giữ nguyên chữ ký.
- Hồ sơ `Mobile` mặc định tắt Helpers; cần bật `UseContellationHelpers` để sử dụng bộ ánh xạ trên hồ sơ này.
- Các chức năng cấu hình XML hiện có không thay đổi.
