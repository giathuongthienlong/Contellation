# Windows — cửa sổ, hộp thoại, MessageBox

```xml
xmlns:ui="http://schemas.contellation.com/wpf"   <!-- hoặc clr-namespace:Contellation.Custom.Controls;assembly=Contellation.Custom -->
xmlns:icons="http://schemas.contellation.com/icons"
```

| Control | Hướng dẫn |
|---|---|
| `Window` (TitleBar tuỳ chỉnh, backdrop, khay hệ thống) | [../Bars/TitleBars/ReadMe.md](../Bars/TitleBars/ReadMe.md), [../TrayIcon/ReadMe.md](../TrayIcon/ReadMe.md) |
| `Dialog`, `DialogContainer` | mục 1 |
| `MessageBox` | mục 2 |

## 1. Dialog — hộp thoại phủ trong cửa sổ

```csharp
var dialog = Dialog.Show(new EditCustomerView());           // phủ lên cửa sổ đang active
var dialog2 = Dialog.Show<SettingsView>("Settings");         // vào vùng đã đăng ký token
dialog.Close();                                              // hoặc Dialog.Close("Settings")
```

```xml
<!-- Vùng riêng cho dialog (không phủ cả cửa sổ) -->
<ui:DialogContainer ui:Dialog.Token="Settings">
    <Grid> ... </Grid>
</ui:DialogContainer>
```

- **Thuộc tính:**
  - `Dialog.Token` (gắn): đăng ký vùng chứa;
  - `Dialog.MaskCanClose` (gắn): bấm ra ngoài thì đóng;
  - `MaskBrush`: màu nền phủ;
  - `IsClosed` (chỉ đọc).
- **Style:** `DefaultDialogStyle` (gốc `DialogBaseStyle`).
- **Thay đổi:** `Show(content, token)` với token chưa đăng ký nay hiện trên cửa sổ đang active. Trước đây lỗi null.

## 2. MessageBox

```csharp
var box = new Contellation.Custom.Controls.MessageBox
{
    Title = "Xác nhận",
    Content = "Bạn có chắc muốn xoá?",
    PrimaryButtonText = "Xoá",
    PrimaryButtonAppearance = ControlAppearance.Danger,
    CloseButtonText = "Huỷ",
};
var result = await box.ShowDialogAsync();      // MessageBoxResult.Primary / Secondary / None
```

- **Thuộc tính:**
  - `PrimaryButtonText`, `SecondaryButtonText`, `CloseButtonText`;
  - `*ButtonAppearance`, `IsPrimaryButtonEnabled`, `IsSecondaryButtonEnabled`, `ShowTitle`.
- **Style:** `DefaultUiMessageBoxStyle` (khoá mới).
- **Thay đổi:** MessageBox nay căn giữa theo cửa sổ chủ (`Owner`) hoặc cửa sổ đang active. Trước đây luôn căn giữa màn hình chính, nên trên máy nhiều màn hình nó hiện xa ứng dụng.

## 3. Window

- **Style:**
  - `DefaultUiWindowStyle` (khoá mới, gốc `DefaultCustomWindowStyle`) cho `ui:Window`;
  - `DefaultWindowStyle` cho `Window` gốc.
- **Thuộc tính chính:**
  - `ShowTitleBar`, `TitleBar`, `AreaBarHeight`;
  - `WindowBackdropType`, `WindowCornerPreference`;
  - `CloseBehavior` (`Close` / `Minimize` / `HideToTray`), `ShutdownOnClose`, `MinimizeToTray`, `AlwaysShowTrayIcon`, `TrayIcon`;
  - sự kiện `HiddenToTray`.
