# Contellation.Custom.Maui

Lớp control MAUI của Contellation. Tham chiếu `Contellation.Custom.Core`, dùng cùng tên control, tên thuộc tính và khoá chủ đề với WPF.
Tài liệu tổng ở
[`Libraries/WindowsPresentationFoundation/Contellation.Custom.Controls/ReadMe.md`](../../WindowsPresentationFoundation/Contellation.Custom.Controls/ReadMe.md), mục 3 và 4.

- **TFM** (theo mẫu `dotnet new mauilib` .NET 8):
  - `net8.0-android;net8.0-ios;net8.0-maccatalyst`;
  - thêm `net8.0-windows10.0.19041.0` khi build trên Windows.
- Cần workload MAUI: `dotnet workload install maui`, hoặc trên Linux là `maui-android`.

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
  - Build `net8.0-android` trên Linux (SDK 8.0.428, workload maui-android, Android SDK 34) với 0 lỗi, 0 cảnh báo.
  - Test tạm trên net8.0, không commit: làm tròn/giới hạn/định dạng (vi-VN), binding hai chiều của `Value` và `Password`, đổi Light/Dark cập nhật màu `Button`, trạng thái disabled.
- **Chưa kiểm tra:**
  - Chạy trên thiết bị hay giả lập.
  - Build iOS/MacCatalyst (cần macOS) và Windows (cần Windows).
  - Giao diện thực tế: biểu tượng ✕ 👁 − + là ký tự Unicode, hiển thị tuỳ font của nền tảng.
