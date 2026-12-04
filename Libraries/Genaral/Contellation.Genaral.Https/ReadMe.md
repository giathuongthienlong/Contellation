# Https

Thư mục này là phần gọi HTTP của `Contellation.Genaral.Https`. Nó dùng để gọi API của dự án và API bên ngoài, trên Windows (WinForms/WPF), web (ASP.NET, Blazor) và mobile (MAUI) — trừ hạn chế ở mục [Lưu ý](#lưu-ý) về Blazor WASM.

| Thành phần | File | Vai trò |
|---|---|---|
| Interface | `../../Contellation.General.Interfaces/Https/In_HttpConnect.cs` | `In_HttpConnect`: các hàm gọi API. Rê chuột vào hàm (qua kiểu interface) sẽ thấy mô tả và ví dụ tiếng Việt. |
| Cài đặt | `HttpConnect.cs` | Lớp public `HttpConnect`, cài `In_HttpConnect` và `IDisposable`. Gửi JSON (hoặc chuỗi thô với QUERY) bằng `HttpClient`. |

Enum phương thức nằm ở `Contellation.Genaral.Enums/Https/E_Api.cs`. Tham số công khai đều có tiền tố `_`; khi truyền theo tên phải viết đúng, ví dụ `_bearerToken:`, `_cancellationToken:`, `_timeout:`.

## Tính năng

- Gọi GET, POST, PUT, PATCH, DELETE và QUERY (draft IETF, có body).
- Tạo trực tiếp (`new HttpConnect(...)`) hoặc qua `IHttpClientFactory` (`AddHttpClient<In_HttpConnect, HttpConnect>`).
- Token Bearer và header gắn vào từng request, không ghi `DefaultRequestHeaders` lúc gọi.
- Mọi mã 2xx được coi là thành công; 204 hoặc body rỗng trả về `default`. Mã khác 2xx ném `HttpRequestException` (có `StatusCode` và nội dung phản hồi).
- `CancellationToken` trên mọi hàm; thời gian chờ mặc định 30 giây khi tự tạo client.
- JSON mặc định camelCase, không phân biệt hoa thường; có thể truyền `JsonSerializerOptions`.
- BaseAddress để dùng URL tương đối với API của bạn; URL tuyệt đối vẫn dùng được.

## Hướng dẫn sử dụng

### 1. Tạo đối tượng `HttpConnect`

```csharp
using Contellation.Genaral.Https;
using Contellation.General.Interfaces.Https;
```

**WinForms / WPF / MAUI** — tự tạo client (handler dùng chung, thời gian chờ mặc định 30 giây). Constructor chuỗi tự thêm `/` ở cuối BaseAddress nếu thiếu. Dùng `using` để đóng client khi xong:

```csharp
using var api = new HttpConnect("https://api.example.com/");

// Đặt timeout và tùy chọn JSON (cả ba tham số đều tùy chọn sau base address)
using var api2 = new HttpConnect(
    "https://api.example.com/",
    _timeout: TimeSpan.FromSeconds(10),
    _jsonOptions: jsonOptions);

// Hoặc truyền Uri
using var api3 = new HttpConnect(new Uri("https://api.example.com/"));
```

**ASP.NET / Blazor (phía server)** — để `IHttpClientFactory` bơm `HttpClient`. Thời gian chờ và BaseAddress đặt lúc đăng ký; `Dispose` của `HttpConnect` sẽ không đóng client này:

```csharp
services.AddHttpClient<In_HttpConnect, HttpConnect>(c =>
{
    c.BaseAddress = new Uri("https://api.example.com/");
    c.Timeout = TimeSpan.FromSeconds(30);
});
```

Sau đó tiêm `In_HttpConnect` vào nơi dùng. Không cần (và không nên) `Dispose` đối tượng do DI tạo ra.

Cũng có thể tự bơm một `HttpClient` sẵn có (lớp `HttpConnect` không sở hữu client này, `Dispose` không đóng nó):

```csharp
var api = new HttpConnect(existingClient);
// hoặc kèm JSON tùy chỉnh:
var api2 = new HttpConnect(existingClient, jsonOptions);
```

### 2. GET / POST / PUT / PATCH / DELETE

```csharp
var db = api; // In_HttpConnect, ví dụ vừa tạo ở trên
string token = "...";

// GET
En_DA? item = await api.GetAsync<En_DA>("da/1", _bearerToken: token);

// POST, PUT, PATCH: body là TRequest, kết quả là TResponse (có thể khác kiểu)
var created = await api.PostAsync<En_DA, En_DA>("da", entity, _bearerToken: token);
var saved = await api.PutAsync<En_DA, En_DA>("da/1", entity);
var patched = await api.PatchAsync<En_DA, En_DA>("da/1", changes);

// DELETE: 204 hoặc body rỗng thì kết quả là default (null với kiểu tham chiếu)
En_DA? deleted = await api.DeleteAsync<En_DA>("da/1", _bearerToken: token);
```

Hoặc gọi chung qua `SendAsync` với `E_Api`:

```csharp
using Contellation.Genaral.Enums.Https;

var updated = await api.SendAsync<En_DA, En_DA>(E_Api.Patch, "da/1", entity, _bearerToken: token);
var one = await api.SendAsync<object, En_DA>(E_Api.Get, "da/1");
```

`E_Api.Head`, `Connect`, `Options`, `Trace` (và giá trị khác ngoài Get / Post / Put / Patch / Delete / Query) sẽ ném `ArgumentOutOfRangeException`.

### 3. QUERY (JSON hoặc chuỗi thô)

QUERY (draft IETF *The HTTP QUERY Method*) là phương thức an toàn, idempotent, có body — giống GET nhưng đưa điều kiện vào nội dung request thay vì URL. Máy chủ phải hỗ trợ QUERY. Một số proxy, CDN hoặc trình duyệt (CORS preflight trên Blazor WASM) có thể chặn phương thức này.

```csharp
// Body JSON
var filter = new { Status = 1, Keyword = "DA" };
var result = await api.QueryAsync<object, List<En_DA>>("da/search", filter, _bearerToken: token);

// Cũng gọi được qua SendAsync
result = await api.SendAsync<object, List<En_DA>>(E_Api.Query, "da/search", filter);

// Body chuỗi thô (ngôn ngữ truy vấn văn bản). Mặc định content-type là text/plain; charset=utf-8
var raw = await api.QueryAsync<List<En_DA>>(
    "da/search",
    "status = 1",
    _contentType: "text/plain; charset=utf-8");
```

### 4. Token, header, hủy và thời gian chờ

Token và header chỉ gắn vào request đang gửi, không ghi vào client dùng chung:

```csharp
var headers = new[]
{
    new KeyValuePair<string, string>("X-Request-Id", "abc")
};
En_DA? item = await api.GetAsync<En_DA>(
    "da/1",
    _bearerToken: token,
    _headers: headers);
```

Hủy request bằng `CancellationToken`. Khi tự tạo client, thời gian chờ mặc định là 30 giây (đặt được qua `_timeout`):

```csharp
using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
En_DA? item = await api.GetAsync<En_DA>("da/1", _cancellationToken: cts.Token);

using var shortTimeout = new HttpConnect("https://api.example.com/", _timeout: TimeSpan.FromSeconds(10));
```

Hết thời gian chờ hoặc bị hủy sẽ ném `OperationCanceledException` (hoặc lớp con `TaskCanceledException`).

### 5. Xử lý lỗi

```csharp
try
{
    En_DA? item = await api.GetAsync<En_DA>("da/1");
}
catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
{
    // ex.Message có dạng: HTTP 404 (NotFound): <nội dung phản hồi>
}
catch (HttpRequestException ex)
{
    // 4xx / 5xx khác; ex.StatusCode có mã HTTP
}
catch (OperationCanceledException)
{
    // bị hủy hoặc hết thời gian chờ
}
```

`201 Created` vẫn được coi là thành công và đọc JSON bình thường. `204 No Content`, `205 Reset Content`, hoặc body rỗng trả về `default` (không ném lỗi).

### 6. JSON và URL

Mặc định: ghi camelCase, đọc không phân biệt hoa thường. Muốn đổi thì truyền `_jsonOptions`:

```csharp
var jsonOptions = new JsonSerializerOptions
{
    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    PropertyNameCaseInsensitive = true
};
using var api = new HttpConnect("https://api.example.com/", _jsonOptions: jsonOptions);
```

URL tương đối được ghép với BaseAddress. Constructor chuỗi tự thêm `/` cuối, nên `"https://api.example.com"` + `"da/1"` thành `https://api.example.com/da/1`. URL tuyệt đối vẫn dùng được dù đã đặt BaseAddress:

```csharp
using var api = new HttpConnect("https://api.example.com");
En_DA? a = await api.GetAsync<En_DA>("da/1");
En_DA? b = await api.GetAsync<En_DA>("https://other.example.com/da/1");
```

Nếu chưa đặt BaseAddress thì phải truyền URL tuyệt đối; URL tương đối sẽ gây lỗi khi gửi.

## Danh sách hàm

### Tạo `HttpConnect` (`using Contellation.Genaral.Https;`)

| Hàm | Tác dụng |
|---|---|
| `HttpConnect(_client)` | Dùng `HttpClient` có sẵn (factory / tự quản lý). `Dispose` không đóng client này. |
| `HttpConnect(_client, _jsonOptions)` | Như trên, kèm tùy chọn JSON. |
| `HttpConnect(_baseAddress = null, _timeout = null, _jsonOptions = null)` | Tự tạo client (`Uri`). Timeout mặc định 30 giây. `Dispose` đóng client này. |
| `HttpConnect(_baseAddress, _timeout = null, _jsonOptions = null)` | Như trên, BaseAddress dạng chuỗi (tự thêm `/` cuối). |
| `Dispose()` | Chỉ đóng `HttpClient` do lớp tự tạo. |

### `In_HttpConnect` (lấy qua `new HttpConnect(...)` hoặc DI)

| Hàm | Tác dụng |
|---|---|
| `GetAsync<TResponse>(_url, _bearerToken, _headers, _cancellationToken)` | GET, đọc JSON thành `TResponse`. |
| `DeleteAsync<TResponse>(_url, _bearerToken, _headers, _cancellationToken)` | DELETE, đọc JSON nếu có body. |
| `PostAsync<TRequest, TResponse>(_url, _body, _bearerToken, _headers, _cancellationToken)` | POST body JSON. |
| `PutAsync<TRequest, TResponse>(_url, _body, _bearerToken, _headers, _cancellationToken)` | PUT body JSON. |
| `PatchAsync<TRequest, TResponse>(_url, _body, _bearerToken, _headers, _cancellationToken)` | PATCH body JSON. |
| `QueryAsync<TRequest, TResponse>(_url, _body, _bearerToken, _headers, _cancellationToken)` | QUERY, body JSON. |
| `QueryAsync<TResponse>(_url, _body, _contentType, _bearerToken, _headers, _cancellationToken)` | QUERY, body chuỗi thô (mặc định `text/plain; charset=utf-8`). |
| `SendAsync<TRequest, TResponse>(_method, _url, _body, _bearerToken, _headers, _cancellationToken)` | Gọi với `E_Api` (Get / Post / Put / Patch / Delete / Query). GET / DELETE bỏ qua `_body`. |

## Lưu ý

- Trên trình duyệt (`OperatingSystem.IsBrowser()`, ví dụ Blazor WASM) client tự tạo dùng `new HttpClient()`, không dùng `SocketsHttpHandler`. Các nền tảng khác dùng một handler dùng chung (`PooledConnectionLifetime` = 2 phút) để làm mới DNS; `Dispose` không đóng handler này.
- `HttpConnect` đang nằm chung assembly `Contellation.Genaral` với `System.Data.SqlClient` (phần SQL Server). Blazor WASM không dùng được SqlClient, nên chưa dùng được lớp này trên WASM cho đến khi tách project HTTP ra riêng.
- `E_Api` vẫn còn `Head`, `Connect`, `Options`, `Trace`, `Query`. Chỉ Get, Post, Put, Patch, Delete và Query được gửi; giá trị còn lại ném `ArgumentOutOfRangeException`.
- Đây là thay đổi phá tương thích so với bản cũ: `AsyncActionApi<T>` và `HttpClient Client { get; set; }` đã bỏ. Request/response không còn cùng một `T`. Lỗi HTTP ném exception thay vì trả `default`.
- Giá trị được gửi dạng JSON (hoặc chuỗi thô với overload QUERY), không ghép vào URL. Hãy dùng HTTPS và không đưa mật khẩu vào mã nguồn hay repo công khai.
