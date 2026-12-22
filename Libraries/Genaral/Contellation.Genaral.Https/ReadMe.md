# Contellation.Genaral.Https

## Tổng quan

Shared Project gọi HTTP/JSON bằng `HttpClient` của .NET BCL. Dùng được trên Windows (WinForms/WPF), web (ASP.NET, Blazor) và mobile (MAUI) — trừ hạn chế Blazor WebAssembly về một số API hệ thống.

| Thành phần | File | Vai trò |
|---|---|---|
| Interface | `../Contellation.General.Interfaces/Https/In_HttpConnect.cs` | `In_HttpConnect` |
| Cài đặt | `HttpConnect.cs` | Lớp public `HttpConnect` (`IDisposable`) |
| Enum | `../Contellation.Genaral.Enums/Https/E_Api.cs` | Phương thức HTTP |

## Tính năng chính

- GET, POST, PUT, PATCH, DELETE và QUERY (có body).
- Tạo trực tiếp hoặc qua `IHttpClientFactory` (`AddHttpClient<In_HttpConnect, HttpConnect>`).
- Bearer token và header gắn theo từng request.
- Mọi mã 2xx là thành công; 204 / body rỗng trả `default`.

## Cài đặt / Nhúng Shared Project

Bật sẵn khi `ContellationPlatformProfile=All` / `Mobile` / `Desktop` / `Web`.

```xml
<UseContellationHttps>true</UseContellationHttps>
```

## Ví dụ sử dụng

```csharp
In_HttpConnect api = new HttpConnect("https://api.example.com/");
var item = await api.GetAsync<MyDto>("items/1", bearerToken: token);
```

## Lưu ý

- Một số tham số API cũ còn tiền tố `_` trong chữ ký để tương thích named-argument; API mới viết camelCase theo [CODING_CONVENTIONS.md](../CODING_CONVENTIONS.md).
