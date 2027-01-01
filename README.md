# Contellation

Nền tảng dùng chung để xây dựng các hệ thống nghiệp vụ trên nhiều nền tảng: desktop (WPF), di động/đa nền tảng (.NET MAUI), web (Blazor) và API (ASP.NET Core Web API).

Repo hiện đang tập trung vào **thư viện dùng chung** và một ứng dụng WPF khung. Mọi sản phẩm nghiệp vụ sẽ chạy trên đủ bốn nền tảng dưới đây; bản thân các sản phẩm **chưa triển khai** — xem mục [Tầm nhìn](#tầm-nhìn-sản-phẩm-và-nền-tảng).

## Mục lục

- [Tầm nhìn: sản phẩm và nền tảng](#tầm-nhìn-sản-phẩm-và-nền-tảng)
- [Kiến trúc](#kiến-trúc)
- [Cấu trúc repo](#cấu-trúc-repo)
- [Các thư viện và project](#các-thư-viện-và-project)
- [Yêu cầu](#yêu-cầu)
- [Cách build](#cách-build)
- [Quy trình nhánh](#quy-trình-nhánh)
- [Lộ trình](#lộ-trình)
- [Giấy phép](#giấy-phép)

## Tầm nhìn: sản phẩm và nền tảng

Repo sẽ xây dựng các hệ thống nghiệp vụ sau (tên viết tắt được giải thích ngắn):

| Viết tắt | Tên đầy đủ | Ý nghĩa |
|---|---|---|
| **HRM** | Human Resource Management | Quản lý nhân sự |
| **CRM** | Customer Relationship Management | Quản lý quan hệ khách hàng |
| **WMS** | Warehouse Management System | Quản lý kho |
| **TMS** | Transportation Management System | Quản lý vận tải |
| **CMS** | Content Management System | Quản lý nội dung |
| **Container Management System** | Container Management System | Quản lý container (ví dụ theo dõi container, bãi và trạng thái). Không viết tắt thành CMS — tên đó đã dùng cho Content Management System. |

Mỗi sản phẩm ở bảng trên sẽ chạy trên **đủ bốn nền tảng**. Phần web của mọi sản phẩm dùng **Blazor**.

| Nền tảng | Công nghệ | Trong repo hiện nay |
|---|---|---|
| Desktop | WPF (Windows) | Có thư viện control và ứng dụng khung |
| Mobile / đa nền tảng | .NET MAUI | Có thư viện control (khung đầu tiên), **chưa có ứng dụng** |
| Web | Blazor (mọi sản phẩm) | **Chưa có project** |
| API | ASP.NET Core Web API | Có project mẫu, **chưa có nghiệp vụ** |

Trạng thái từng sản phẩm × nền tảng — tất cả vẫn là kế hoạch (**chưa triển khai**):

| Sản phẩm | Desktop (WPF) | Mobile (MAUI) | Web (Blazor) | API |
|---|---|---|---|---|
| HRM | chưa triển khai | chưa triển khai | chưa triển khai | chưa triển khai |
| CRM | chưa triển khai | chưa triển khai | chưa triển khai | chưa triển khai |
| WMS | chưa triển khai | chưa triển khai | chưa triển khai | chưa triển khai |
| TMS | chưa triển khai | chưa triển khai | chưa triển khai | chưa triển khai |
| CMS | chưa triển khai | chưa triển khai | chưa triển khai | chưa triển khai |
| Container Management System | chưa triển khai | chưa triển khai | chưa triển khai | chưa triển khai |

Hai kiểu hosting Blazor khác nhau về cách dùng thư viện hiện có:

- **Blazor Server** có thể tham chiếu trực tiếp các thư viện hiện tại (`Contellation.Genaral`, Cores, ...), vì mã chạy trên máy chủ.
- **Blazor WebAssembly** chạy trong trình duyệt, không dùng được `System.Data.SqlClient`. `HttpConnect` hiện nằm chung assembly với SqlClient, nên WASM chưa dùng được phần HTTP cho đến khi tách [`Contellation.Genaral.Https`](Libraries/Genaral/Contellation.Genaral.Https/) ra project riêng — việc này đã ghi trong [ReadMe Genaral](Libraries/Genaral/Contellation.Genaral/ReadMe.md) (mục đang làm / còn hạn chế) và **chưa làm**.

Những gì **đã có** là lớp nền: thư viện Genaral (HTTP, SQL Server, QR, cấu hình XML), thư viện control WPF/MAUI, lớp Cores (DTO/DAL/BLL) còn ở dạng khung, ứng dụng WPF đăng nhập/cửa sổ chính, và một API mẫu WeatherForecast. Chưa có project Blazor.

## Kiến trúc

Phụ thuộc hiện có trong solution (mũi tên nét đứt là hướng dự kiến, **chưa** có trong project):

```mermaid
flowchart TB
  subgraph apps["Ứng dụng — mọi sản phẩm<br/>(HRM, CRM, WMS, TMS, CMS, Container Management System)"]
    AppWPF["Desktop — WPF"]
    AppMAUI["Mobile — MAUI"]
    AppBlazor["Web — Blazor"]
    API["API — ASP.NET Core"]
  end

  subgraph wpf["Lớp hệ thống WPF"]
    Systems["Systems<br/>View / ViewModel"]
  end

  subgraph cores["Lớp dữ liệu / nghiệp vụ"]
    BLL["BLL"]
    DAL["DAL"]
    DTO["DTO"]
    BLL --> DAL --> DTO
  end

  subgraph libs["Thư viện"]
    Genaral["Contellation.Genaral"]
    Custom["Contellation.Custom<br/>control WPF"]
    MauiLib["Contellation.Custom.Maui<br/>control MAUI"]
    Core["Contellation.Custom.Core<br/>lõi không phụ thuộc UI"]
  end

  AppWPF --> Systems
  Systems --> BLL
  Systems --> Custom
  Custom --> Core
  MauiLib --> Core
  DTO --> Genaral

  AppMAUI -.-> MauiLib
  AppMAUI -.-> BLL
  AppBlazor -.->|"Blazor Server"| BLL
  AppBlazor -.->|"Blazor Server"| Genaral
  AppBlazor -.->|"Blazor WebAssembly<br/>(sau khi tách HTTP)"| API
  API -.-> BLL
  API -.-> Genaral
```

Các sản phẩm dùng chung bốn lớp ứng dụng (WPF, MAUI, Blazor, API) và cùng dựa trên Cores / Genaral / thư viện control. Mũi tên nét đứt là hướng dự kiến.

- Trong repo hiện có ứng dụng WPF khung `Contellation`, tham chiếu `Systems`. `Systems` tham chiếu `BLL` và `Contellation.Custom`.
- `DTO` là project duy nhất trong Cores tham chiếu `Contellation.Genaral`.
- `Contellation.Custom` (WPF) và `Contellation.Custom.Maui` cùng tham chiếu `Contellation.Custom.Core`.
- `Contellation.API` hiện **không** tham chiếu Cores hay Genaral (vẫn là mẫu WeatherForecast + Swagger).
- Ứng dụng MAUI và các ứng dụng web Blazor **chưa có** trong repo. Blazor Server có thể dùng thư viện hiện tại; Blazor WebAssembly cần tách `Contellation.Genaral.Https` khỏi assembly đang kéo `System.Data.SqlClient` (xem ghi chú ở mục tầm nhìn).

## Cấu trúc repo

Tên thư mục và file giữ nguyên như trong mã nguồn (kể cả chính tả `Genaral`, `Heplers`).

```
Contellation/
├── Contellation.slnx              # solution đầy đủ (gồm MAUI)
├── Contellation.WPF.slnf          # solution filter: không gồm project MAUI
├── LICENSE
├── README.md                      # tài liệu này
├── Cores/                         # lớp dữ liệu / nghiệp vụ (khung)
│   ├── DTO/
│   ├── DAL/
│   └── BLL/
├── Libraries/
│   ├── Genaral/                   # thư viện dùng chung (HTTP, SQL, QR, Config, ...)
│   ├── Core/                      # Contellation.Custom.Core (không phụ thuộc UI)
│   ├── Icons/                     # Contellation.Icons (Core + WPF + MAUI): thư viện biểu tượng hợp nhất
│   ├── WindowsPresentationFoundation/   # control WPF (Contellation.Custom)
│   └── MAUI/                      # control MAUI (Contellation.Custom.Maui)
└── Systems/
    ├── APIs/Contellation.API/     # API mẫu ASP.NET Core
    └── Desktops/WindowsPresentationFoundation/
        ├── Systems/               # View / dịch vụ WPF, tham chiếu BLL + Custom
        └── Contellation/          # ứng dụng WPF (WinExe)
```

## Các thư viện và project

Không có thư viện nào được đánh dấu **ổn định**: các phần dưới đây vẫn đang phát triển hoặc mới ở dạng khung. Cột "Tài liệu" chỉ dẫn tới file ReadMe **thật sự có** trên nhánh này.

### Contellation.Genaral — đang phát triển

Thư viện dùng chung, target `net6.0`. Các shared project được gom vào assembly [`Libraries/Genaral/Contellation.Genaral/`](Libraries/Genaral/Contellation.Genaral/). Tài liệu tổng: [`ReadMe.md`](Libraries/Genaral/Contellation.Genaral/ReadMe.md).

Đã có: HTTP, SQL Server, mã QR, cấu hình XML, và đăng ký DI qua `GeneralService.ConfigureServices`. Còn hạn chế đã ghi trong ReadMe riêng (ví dụ kiểm tra mảng rỗng của chuỗi kết nối, HTTP chưa tách khỏi `System.Data.SqlClient`).

| Shared project | Vai trò | Tài liệu |
|---|---|---|
| [`Contellation.General.Interfaces`](Libraries/Genaral/Contellation.General.Interfaces/) | Interface tiền tố `In_`: `In_XML`, `In_HttpConnect`, `In_Connect`, `In_SqlExecute`, `In_QRCode` | (chưa có ReadMe riêng) |
| [`Contellation.General.Extensions`](Libraries/Genaral/Contellation.General.Extensions/) | `OnChanged` (`INotifyPropertyChanged`) và extension phục vụ QRCoder | (chưa có ReadMe riêng) |
| [`Contellation.General.Converters`](Libraries/Genaral/Contellation.General.Converters/) | Chuyển thuộc tính lớp thành mảng chuỗi; chuyển danh sách đối tượng ↔ `DataTable` | (chưa có ReadMe riêng) |
| [`Contellation.Genaral.Heplers`](Libraries/Genaral/Contellation.Genaral.Heplers/) (Config XML) | Đọc/ghi file cấu hình XML (`XML` / `In_XML`), gồm khóa/giá trị có kiểu | [`Config/ReadMe.md`](Libraries/Genaral/Contellation.Genaral.Heplers/Config/ReadMe.md) |
| [`Contellation.Genaral.Enums`](Libraries/Genaral/Contellation.Genaral.Enums/) | Enum dùng chung: `E_Api` (HTTP) và enum của QRCoder | (chưa có ReadMe riêng) |
| [`Contellation.Genaral.Https`](Libraries/Genaral/Contellation.Genaral.Https/) | `HttpConnect` / `In_HttpConnect`: GET, POST, PUT, PATCH, DELETE, QUERY, JSON, bearer token | [`ReadMe.md`](Libraries/Genaral/Contellation.Genaral.Https/ReadMe.md) |
| [`Contellation.Genaral.Servers`](Libraries/Genaral/Contellation.Genaral.Servers/) (SQL Server) | `Connect` dựng chuỗi kết nối; `SqlExecute` chạy lệnh; `QuerySQLServer` dựng câu SQL | [`SQLServer/ReadMe.md`](Libraries/Genaral/Contellation.Genaral.Servers/SQLServer/ReadMe.md) |
| [`Contellation.Genaral.QRCoder`](Libraries/Genaral/Contellation.Genaral.QRCoder/) | Tạo mã QR (PNG, Base64, data URI, SVG, không cần GDI+) | [`ReadMe.md`](Libraries/Genaral/Contellation.Genaral.QRCoder/ReadMe.md) |
| [`Contellation.Genaral.Structs`](Libraries/Genaral/Contellation.Genaral.Structs/) | Struct nội bộ của bộ sinh mã QR | (chưa có ReadMe riêng) |
| [`Contellation.General.Exceptions`](Libraries/Genaral/Contellation.General.Exceptions/) | Exception của các payload QR (Swiss QR, Girocode, ShadowSocks, ...) | (chưa có ReadMe riêng) |

### Contellation.Custom.Core — đang phát triển

[`Libraries/Core/Contellation.Custom.Core/`](Libraries/Core/Contellation.Custom.Core/) — lõi **không phụ thuộc UI**, target `netstandard2.0`. Chứa enum (`ApplicationTheme`, `ControlAppearance`, ...), `INumberFormatter` / `INumberParser`, `NumberValueHelper`, `ThemeKeys` / `ThemePalette`. Được WPF và MAUI cùng tham chiếu.

Tài liệu: [`ReadMe.md`](Libraries/Core/Contellation.Custom.Core/ReadMe.md).

### Contellation.Custom (WPF) — đang phát triển

[`Libraries/WindowsPresentationFoundation/Contellation.Custom/`](Libraries/WindowsPresentationFoundation/Contellation.Custom/) — assembly control WPF, target `net6.0-windows`, tham chiếu Core. Mã control nằm trong các shared project (Controls, Converters, Enums, Events, Extensions, Handlers, Helpers, Interactivities, Interfaces, Interops, Structs).

Tài liệu tổng (kiến trúc Core/WPF/MAUI, cách merge dictionary, bảng khoá chủ đề, danh sách control): [`Contellation.Custom.Controls/ReadMe.md`](Libraries/WindowsPresentationFoundation/Contellation.Custom.Controls/ReadMe.md).

### Contellation.Icons — thư viện biểu tượng hợp nhất

[`Libraries/Icons/`](Libraries/Icons/) — một thư viện biểu tượng cho WPF và MAUI: Font Awesome Free (Solid, Regular, Brands), Material Design Icons và Fluent System Icons, cùng cú pháp `Kind="fa:Star"` / `mdi:Account` / `fluent:Home24`. Gồm `Contellation.Icons.Core` (`netstandard2.0`, không phụ thuộc UI), `Contellation.Icons.Wpf` (control `Icon`, `{icons:Icon}`) và `Contellation.Icons.Maui` (`UseContellationIcons()`). `Contellation.Custom` (WPF) tham chiếu sẵn `Contellation.Icons.Wpf`.

Tài liệu: [`ReadMe.md`](Libraries/Icons/ReadMe.md) · giấy phép font: [`ThirdPartyLicenses`](Libraries/Icons/ThirdPartyLicenses/ReadMe.md) (không có Font Awesome Pro).

### Systems và ứng dụng WPF Contellation — đang phát triển (khung)

- [`Systems`](Systems/Desktops/WindowsPresentationFoundation/Systems/) (`net6.0-windows`): lớp View/ViewModel của desktop. Gồm cửa sổ chính, màn hình đăng nhập, hộp thoại, theme merge `Contellation.Custom`. Shared project đi kèm: [Interfaces](Systems/Desktops/WindowsPresentationFoundation/Systems.Interfaces/), [ViewModels](Systems/Desktops/WindowsPresentationFoundation/Systems.ViewModels/), [ResourceDictionaries](Systems/Desktops/WindowsPresentationFoundation/Systems.ResourceDictionaries/).
- [`Contellation`](Systems/Desktops/WindowsPresentationFoundation/Contellation/) (`WinExe`, `net6.0-windows`): ứng dụng WPF, tham chiếu `Systems`. Đây là host để chạy giao diện, **chưa** chứa nghiệp vụ của các sản phẩm (HRM, CRM, WMS, TMS, CMS, Container Management System).

Các project này chưa có ReadMe riêng.

### Contellation.Custom.Maui — khung đầu tiên

[`Libraries/MAUI/Contellation.Custom.Maui/`](Libraries/MAUI/Contellation.Custom.Maui/) — lớp control MAUI, tham chiếu Core. TFM: `net10.0-android`; thêm Windows khi build trên Windows; thêm iOS/Mac Catalyst khi build trên macOS. Control hiện có: Button, TextBox, PasswordBox, NumberBox, cùng theme và `UseContellationControls()`.

Tài liệu: [`ReadMe.md`](Libraries/MAUI/Contellation.Custom.Maui/ReadMe.md). **Chưa có ứng dụng MAUI** trong repo; chưa chạy trên thiết bị.

### Cores (DTO, DAL, BLL) — khung / đang phát triển

[`Cores/`](Cores/) — ba project `net6.0`, chuỗi tham chiếu `BLL` → `DAL` → `DTO` → `Contellation.Genaral`. Đã có một số thực thể và repository ban đầu (ví dụ `ShipLine`, thông tin kết nối, `MinvoiceTax`). Chưa phải lớp nghiệp vụ hoàn chỉnh của các sản phẩm ở mục tầm nhìn.

[`Cores/DTO/Readme.md`](Cores/DTO/Readme.md) chỉ là ghi chú rất ngắn. `Cores/BLL/Readme.rd` và `Cores/DAL/Readme.rd` hiện trống.

### Contellation.API — mẫu, chưa triển khai nghiệp vụ

[`Systems/APIs/Contellation.API/`](Systems/APIs/Contellation.API/) — project ASP.NET Core Web API, target `net6.0`, có Swagger và Dockerfile. Hiện là mẫu mặc định (`WeatherForecastController`), **không** tham chiếu Cores hay Genaral.

### Những gì không có trong repo

- Không có project web / Blazor (mọi sản phẩm, chưa triển khai).
- Không có ứng dụng MAUI (chỉ có thư viện control; mọi sản phẩm sẽ có ứng dụng MAUI, chưa triển khai).
- Không còn UWP hay Xamarin.Forms (các mục này từng xuất hiện trong README cũ nhưng không có trong mã nguồn hiện tại).

## Yêu cầu

| Phần | Target framework trong project | Cần để build |
|---|---|---|
| Genaral, Cores, API | `net6.0` | .NET SDK 8 hoặc 10 (SDK vẫn build được `net6.0`) |
| WPF (`Contellation.Custom`, `Systems`, `Contellation`) | `net6.0-windows` | Như trên; trên Windows không cần `EnableWindowsTargeting` |
| `Contellation.Custom.Core` | `netstandard2.0` | Đi cùng WPF hoặc MAUI |
| MAUI (`Contellation.Custom.Maui`) | `net10.0-android` (+ Windows trên Windows, + iOS/Mac Catalyst trên macOS) | **.NET SDK 10** và workload **.NET MAUI**; Android SDK API 36 |

Máy **không có** workload MAUI: mở [`Contellation.WPF.slnf`](Contellation.WPF.slnf) (solution không gồm project MAUI), hoặc bỏ chọn Build của `Contellation.Custom.Maui` trong Configuration Manager.

Chi tiết lỗi MAUI đã gặp và cách cài: mục 7 trong [ReadMe thư viện control](Libraries/WindowsPresentationFoundation/Contellation.Custom.Controls/ReadMe.md#7-build-solution-trong-visual-studio-windows) và [ReadMe MAUI](Libraries/MAUI/Contellation.Custom.Maui/ReadMe.md).

## Cách build

Trên Windows, trong Visual Studio: mở [`Contellation.slnx`](Contellation.slnx) (đủ MAUI) hoặc [`Contellation.WPF.slnf`](Contellation.WPF.slnf) (chỉ WPF/Core), rồi Build.

Dòng lệnh (ví dụ):

```bash
# Chỉ phần WPF / Core / Genaral / API (không cần workload MAUI)
dotnet build Contellation.WPF.slnf

# Cả solution, gồm MAUI (cần SDK 10 và workload MAUI)
dotnet build Contellation.slnx
```

Trên hệ điều hành không phải Windows, thêm `-p:EnableWindowsTargeting=true` khi build project WPF. Project MAUI trên Linux chỉ build được `net10.0-android`.

### Build và cài Contellation.Mobile lên điện thoại Android

Trên Windows, `dotnet build Systems/Mobiles/Contellation.Mobile/Contellation.Mobile.csproj` không có `-f` sẽ build cả Android và Windows, mỗi nền tảng có thư mục đầu ra riêng. Khi chỉ cần Android, luôn thêm `-f net10.0-android`.

Bật **Gỡ lỗi USB** trên điện thoại, cắm cáp và cho phép máy tính kết nối. Chạy tại thư mục gốc của repo:

```powershell
adb devices
dotnet build Systems/Mobiles/Contellation.Mobile/Contellation.Mobile.csproj -f net10.0-android -t:Run
```

Nếu có nhiều thiết bị, thêm `-p:Device=<serial>` với serial lấy từ `adb devices`. Chỉ cài mà không mở ứng dụng thì dùng `-t:Install`.

Tạo APK độc lập đã ký bằng khóa debug để cài thủ công:

```powershell
dotnet build Systems/Mobiles/Contellation.Mobile/Contellation.Mobile.csproj -f net10.0-android -c Debug -p:AndroidPackageFormat=apk -p:EmbedAssembliesIntoApk=true
(Resolve-Path "Systems/Mobiles/Contellation.Mobile/bin/Debug/net10.0-android/com.contellation.hrm.mobile-Signed.apk").Path
adb -d install -r "Systems/Mobiles/Contellation.Mobile/bin/Debug/net10.0-android/com.contellation.hrm.mobile-Signed.apk"
```

Trên điện thoại thật, địa chỉ API `10.0.2.2` của Android Emulator không dùng được; nhập địa chỉ máy chủ mà điện thoại truy cập được ở màn hình đăng nhập.

## Quy trình nhánh

- Làm việc trên **nhánh riêng**, không đẩy thẳng lên `main`.
- Khi xong, gộp vào `main` bằng pull request.
- `main` là nhánh mặc định. Các nhánh đang dùng: `refactor/Genaral` (thư viện Genaral), `refactor/customControls` (thư viện control WPF/MAUI/Core) — nhánh sau đang được kiểm tra.
- Không force-push lên các nhánh dùng chung.

## Lộ trình

Các mục dưới đây là hướng đi, **chưa làm** trừ khi đã ghi ở trên là đang có:

1. Tiếp tục hoàn thiện thư viện nền (Genaral, control WPF, Core, khung MAUI) — công việc hiện tại trên các nhánh `refactor/*`.
2. Thay mẫu `Contellation.API` bằng API nghiệp vụ, tham chiếu Cores/Genaral khi sẵn sàng.
3. Phát triển ứng dụng desktop WPF từ khung hiện có cho **mọi sản phẩm** (HRM, CRM, WMS, TMS, CMS, Container Management System).
4. Thêm ứng dụng MAUI cho mọi sản phẩm và kiểm tra trên thiết bị; bổ sung control còn thiếu.
5. Thêm ứng dụng web Blazor cho mọi sản phẩm (chưa có project). Blazor Server có thể bắt đầu với thư viện hiện tại; nếu dùng Blazor WebAssembly thì cần tách `Contellation.Genaral.Https` trước.
6. Các việc kỹ thuật đã ghi trong ReadMe thư viện: sửa hạn chế đã biết của Genaral, đổi tên thư mục sai chính tả, hoàn thiện theme Dark cho một số control WPF, v.v.

## Giấy phép

[MIT License](LICENSE) © 2026 giathuongthienlong.
