# Contellation.Custom.Maui

Lớp control MAUI của Contellation. Tham chiếu `Contellation.Custom.Core`, dùng cùng tên control, tên thuộc tính và khoá chủ đề với WPF.
Tài liệu tổng ở
[`Libraries/WindowsPresentationFoundation/Contellation.Custom.Controls/ReadMe.md`](../../WindowsPresentationFoundation/Contellation.Custom.Controls/ReadMe.md), mục 3 và 4.

- **TFM** (theo mẫu `dotnet new mauilib` của .NET 10):
  - `net10.0-android`;
  - thêm `net10.0-windows10.0.19041.0` khi build trên Windows;
  - thêm `net10.0-ios;net10.0-maccatalyst` **chỉ khi build trên macOS**.
- **Vì sao .NET 10, không phải .NET 8/9:** tính đến 12/2026, .NET MAUI 8 (hết hỗ trợ 14/05/2025) và .NET MAUI 9 (hết hỗ trợ 12/05/2026) đều đã hết hỗ trợ.
  SDK .NET 10 báo **lỗi** NETSDK1202 cho `net8.0-android/ios/maccatalyst`. .NET MAUI 10 được hỗ trợ đến 11/05/2027.
- **Vì sao iOS/Mac Catalyst chỉ trên macOS:** mẫu chuẩn của .NET 10 thêm iOS/Mac Catalyst trên cả Windows.
  Trên Windows không có workload iOS nên `TargetPlatformVersion` = 1.0, dẫn tới lỗi
  "SupportedOSPlatformVersion 15.0 cannot be higher than TargetPlatformVersion 1.0".
- **Phiên bản `Microsoft.Maui.Controls`:** dùng `$(MauiVersion)` do workload đặt.
  Nếu rỗng (workload chưa cài) thì dùng bản ghim dự phòng `10.0.110`, để tránh lỗi NU1015 "do not have a version specified".

## Yêu cầu cài đặt

- **.NET SDK 10** (Visual Studio 2026, hoặc VS 2022 17.14 trở lên có SDK 10).
- **Workload .NET MAUI**:
  - trong Visual Studio Installer chọn ".NET Multi-platform App UI development";
  - hoặc chạy `dotnet workload install maui` (trên Linux: `maui-android`).
- **Android SDK** có platform API 36 (workload .NET 10 MAUI dùng API 36).
- Nếu máy **không có** workload MAUI:
  - mở `Contellation.WPF.slnf` (solution filter chỉ gồm các project WPF/Core), hoặc
  - bỏ chọn Build cho `Contellation.Custom.Maui` trong Build > Configuration Manager.
  - Như vậy phần WPF vẫn build được. Xem mục 7 của ReadMe tổng.

## Cấu trúc

```
Controls/Button/Button.cs            ui:Button   (Appearance, CornerRadius)
Controls/TextBox/TextBox.cs          ui:TextBox  (Text, Placeholder, ClearButtonEnabled, IsReadOnly, MaxLength, Keyboard)
Controls/PasswordBox/PasswordBox.cs  ui:PasswordBox (Password, IsPasswordRevealed, RevealButtonEnabled)
Controls/NumberBox/NumberBox.cs      ui:NumberBox (Value, Minimum, Maximum, DecimalPlaces, SmallChange, LargeChange, ...)
Themes/ContellationTheme.cs          ContellationTheme / LightTheme / DarkTheme (ResourceDictionary)
Themes/ThemeManager.cs               Apply / Toggle / CurrentTheme / ThemeChanged
Hosting/AppHostBuilderExtensions.cs  builder.UseContellationControls(...)
```

## Dùng nhanh

```csharp
// MauiProgram.cs
builder.UseMauiApp<App>().UseContellationControls(ApplicationTheme.Light);
```

```xml
<ContentPage xmlns:ui="clr-namespace:Contellation.Custom.Maui.Controls;assembly=Contellation.Custom.Maui">
    <VerticalStackLayout Spacing="12" Padding="16">
        <ui:TextBox Placeholder="Nhập họ và tên..." Text="{Binding FullName}" />
        <ui:PasswordBox Password="{Binding Password}" />
        <ui:NumberBox Value="{Binding Quantity}" Minimum="0" Maximum="100" DecimalPlaces="0" />
        <ui:Button Text="Đăng Nhập" Appearance="Primary" Command="{Binding LoginCommand}" />
    </VerticalStackLayout>
</ContentPage>
```

```csharp
Contellation.Custom.Maui.Themes.ThemeManager.Toggle();   // Light <-> Dark
```

## Đã kiểm tra / chưa kiểm tra

- **Đã kiểm tra:**
  - Build `net10.0-android` trên Linux (SDK 10.0.404, workload maui-android 10.0.110, Android SDK 36) với 0 lỗi, 0 cảnh báo; cả solution `Contellation.slnx` cũng build được.
  - Test tạm trên net8.0, không commit: làm tròn/giới hạn/định dạng (vi-VN), binding hai chiều của `Value` và `Password`, đổi Light/Dark cập nhật màu `Button`, trạng thái disabled.
- **Chưa kiểm tra:**
  - Chạy trên thiết bị hay giả lập.
  - Build iOS/MacCatalyst (cần macOS) và Windows (cần Windows).
  - Giao diện thực tế: biểu tượng ✕ 👁 − + là ký tự Unicode, hiển thị tuỳ font của nền tảng.
