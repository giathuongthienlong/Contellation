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
Controls/TextBox/TextBox.cs          ui:TextBox  (Text, Placeholder, ClearButtonEnabled, IsReadOnly, MaxLength, Keyboard, Mask, PromptChar)
Controls/PasswordBox/PasswordBox.cs  ui:PasswordBox (Password, IsPasswordRevealed, RevealButtonEnabled, PasswordChar)
Controls/NumberBox/NumberBox.cs      ui:NumberBox (Value, Minimum, Maximum, DecimalPlaces, SmallChange, LargeChange, SpinButtonPlacementMode Inline/Compact, ...)
Controls/CheckBox/CheckBox.cs        ui:CheckBox (IsChecked, Text, Command)
Controls/ToggleSwitch/ToggleSwitch.cs ui:ToggleSwitch (kế thừa Switch; màu theo chủ đề)
Controls/ComboBox/ComboBox.cs        ui:ComboBox (ItemsSource, SelectedItem, SelectedIndex, DisplayMemberPath, Placeholder)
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
        <ui:NumberBox Value="{Binding Quantity}" Minimum="0" Maximum="100" DecimalPlaces="0" SpinButtonPlacementMode="Compact" />
        <ui:TextBox Placeholder="Số điện thoại" Mask="(000) 000-0000" PromptChar="_" Text="{Binding Phone}" />
        <ui:PasswordBox Password="{Binding Pin}" PasswordChar="●" />
        <ui:CheckBox Text="Ghi nhớ đăng nhập" IsChecked="{Binding RememberMe}" />
        <ui:ToggleSwitch IsToggled="{Binding IsDark}" />
        <ui:ComboBox ItemsSource="{Binding Roles}" SelectedItem="{Binding Role}" DisplayMemberPath="Name" Placeholder="Chọn vai trò" />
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

## Mask, PasswordChar, NumberBox Compact (mới)

- **`TextBox.Mask`** dùng `MaskedTextProvider` giống WPF (`"0"` = chữ số bắt buộc, `"9"` = chữ số tuỳ chọn, `"L"` = chữ cái, ...; xem tài liệu .NET).
  - Mỗi lần `Text` đổi, chữ được lọc rồi định dạng lại; ký tự không hợp lệ bị bỏ qua. Ô trống giữ `Text` rỗng để còn thấy `Placeholder`.
  - `UnmaskedText` trả phần người dùng nhập, không có ký tự cố định.
  - Ký tự cố định ở **đầu** mặt nạ (ví dụ `"+84 "`) bỏ qua theo vị trí; ký tự cố định ở giữa/cuối bị bỏ qua nếu người dùng gõ trùng.
  - Con trỏ được đặt lại theo số ký tự hợp lệ đứng trước con trỏ (tương đối, cần thử trên thiết bị).
  - Đã kiểm tra thuật toán định dạng bằng chương trình console tạm; chưa chạy trên thiết bị.
- **`PasswordBox.PasswordChar`**:
  - `'\0'` (mặc định) dùng ký tự che của nền tảng (`Entry.IsPassword`).
  - Đặt một ký tự thì control tự che; `Text` lúc đó là chuỗi đã che, còn `Password` luôn là mật khẩu thật.
  - Phần chữ vừa sửa được suy ra từ vị trí con trỏ nên **cần thử trên thiết bị thật** (dán hoặc chọn cả đoạn rồi gõ đè).
- **`NumberBox.SpinButtonPlacementMode`**: `Inline` = nút −/+ ngang, `Compact` = cặp ▲/▼ nhỏ xếp dọc, `Hidden` = ẩn.
- **`ComboBox`** dựng trên `Picker`: `UseContellationControls()` đăng ký thêm một mapping handler để bỏ gạch chân gốc trên Android; Windows/iOS/Mac Catalyst chưa xử lý (chưa build được ở đây).

## HighContrast

`ApplicationTheme.HighContrast` có bộ màu riêng (`ThemePalette.HighContrast`; nền đen, chữ trắng, nhấn vàng).
`ThemeManager.Apply(ApplicationTheme.HighContrast)` áp bộ này và đặt `UserAppTheme` = Dark; `Toggle()` chỉ đổi Light ↔ Dark (từ HighContrast về Light).
