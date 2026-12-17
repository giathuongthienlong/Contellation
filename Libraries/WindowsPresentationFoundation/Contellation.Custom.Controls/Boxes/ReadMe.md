# Boxes — ô nhập liệu

```xml
xmlns:ui="http://schemas.contellation.com/wpf"   <!-- hoặc clr-namespace:Contellation.Custom.Controls;assembly=Contellation.Custom -->
xmlns:icons="http://schemas.contellation.com/icons"
```

| Control | Hướng dẫn |
|---|---|
| `TextBox` | [Text/Readme.md](Text/Readme.md) |
| `PasswordBox` | [Password/Readme.md](Password/Readme.md) |
| `NumberBox` | [Number/Readme.md](Number/Readme.md) |
| `ComboBox`, `CheckComboBox`, `GridComboBox` | [Combo/ReadMe.md](Combo/ReadMe.md) |
| `CheckBox` | [Check/ReadMe.md](Check/ReadMe.md) |
| `AutoSuggestBox` | mục 1 |
| `PinBox` | mục 2 |
| `RichTextBox` | mục 3 |

## 1. AutoSuggestBox — ô tìm kiếm có gợi ý

```xml
<ui:AutoSuggestBox PlaceholderText="Tìm khách hàng..." Icon="fa:MagnifyingGlass"
                   OriginalItemsSource="{Binding AllCustomerNames}"
                   QuerySubmitted="OnQuerySubmitted" SuggestionChosen="OnSuggestionChosen" />
```

| Thành viên | Ý nghĩa |
|---|---|
| `OriginalItemsSource` | Nguồn đầy đủ. Control tự lọc theo `Text` (chứa, không phân biệt hoa thường). Muốn tự lọc thì gán `ItemsSource` trong `TextChanged`. |
| `Text`, `PlaceholderText`, `Icon` | Nội dung, gợi ý, icon. |
| `IsSuggestionListOpen`, `MaxSuggestionListHeight` | Danh sách gợi ý. |
| `UpdateTextOnSelect` | Chọn gợi ý thì đổi `Text`. |
| `TextChanged` (`Text`, `Reason`), `QuerySubmitted` (`QueryText`), `SuggestionChosen` (`SelectedItem`) | Sự kiện. |

Style: `DefaultUiAutoSuggestBoxStyle`, phần tử gợi ý `DefaultAutoSuggestBoxItemContainerStyle`.

## 2. PinBox — nhập mã PIN/OTP từng ô

```xml
<ui:PinBox Length="6" ItemWidth="40" ItemHeight="44" ItemMargin="4" Completed="OnPinCompleted" />
```

```csharp
private void OnPinCompleted(object sender, RoutedEventArgs e) => Verify(((PinBox)sender).Password);
```

- **Thuộc tính:** `Length` (số ô, phải > 0), `ItemWidth`, `ItemHeight`, `ItemMargin`, `Password` (đọc/ghi bằng code).
- **Sự kiện:** `Completed`, khi mọi ô đã có ký tự.
- **Style:** `DefaultPinBoxStyle`, gốc là `PinBoxBaseStyle`. Ô con nhận `Foreground` và `CaretBrush` theo chủ đề.
- **Thay đổi:**
  - Trước đây không được biên dịch hay merge. Nay đã có trong `.projitems` và `Generic/Contellation.xaml`, kèm `DefaultStyleKey`.
  - `OnPreviewKeyDown` gọi nhầm `base.OnPreviewKeyUp`. Đã sửa.
  - Trước đây nạp lại control thì mất xử lý `Loaded`. Đã sửa.
  - Đổi `ItemWidth`/`ItemHeight`/`ItemMargin` lúc chạy nay cập nhật ngay.

## 3. RichTextBox

```xml
<ui:RichTextBox MinHeight="120" IsTextSelectionEnabled="True" />
```

- **Thuộc tính:** `IsTextSelectionEnabled`.
- **Style:** `DefaultUiRichTextBoxStyle` cho `ui:RichTextBox`, `DefaultRichTextBoxStyle` cho `RichTextBox` gốc.
- **Thay đổi:** trước đây chữ màu trắng cố định (không đọc được trên nền sáng). Nay theo `C_TextPrimaryBrush` và `C_SurfaceBackgroundBrush`.
