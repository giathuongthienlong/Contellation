# NumberBox — ô nhập số

**Contellation NumberBox** (`ui:NumberBox`) là ô nhập số kế thừa `ui:TextBox`: `Value` kiểu `double?` (hai chiều), giới hạn `Minimum` / `Maximum`, làm tròn theo `DecimalPlaces`, nút tăng/giảm, phím mũi tên / PageUp / PageDown và con lăn chuột.

Vì kế thừa `ui:TextBox` nên dùng **cùng cách** với TextBox: `ui:Element.Icon`, `ui:Element.IconPlacement`, `ui:Element.Placeholder`, `ui:Element.PlaceholderEnabled`, nút xóa (`ClearButtonEnabled`). Xem [TextBox](../Text/Readme.md) và [Element](../../Attachs/ReadMe.md).

## Khai báo namespace

```xml
xmlns:ui="clr-namespace:Contellation.Custom.Controls;assembly=Contellation.Custom"
```

## Cách hoạt động (nên biết)

- Chữ đang gõ **chưa** là `Value`. Chữ được đọc thành `Value` khi: nhấn **Enter**, bấm **nút tăng/giảm**, **cuộn chuột**, bấm **nút xóa**, hoặc **rời khỏi ô**.
- Lúc đó chữ được làm tròn theo `DecimalPlaces`, giới hạn trong [`Minimum`, `Maximum`], rồi hiển thị lại (ví dụ gõ `500` khi `Maximum="100"` → hiện `100`).
- `Value` luôn nằm trong [`Minimum`, `Maximum`], kể cả khi gán từ binding hoặc khi đổi `Minimum` / `Maximum` sau đó.
- Ô trống ⇒ `Value = null`.
- Khi xác nhận bằng Enter / nút / con lăn, binding `Value` được cập nhật vào nguồn ngay (không phải đợi mất focus).
- Chữ hiển thị theo văn hoá hiện tại, ví dụ `1,234.50` (en-US) hoặc `1.234,50` (vi-VN).

## Bảng thuộc tính

| Thuộc tính | Kiểu | Mặc định | Mô tả |
|---|---|---|---|
| `Value` | `double?` | `null` | Giá trị. Binding hai chiều; luôn nằm trong Min/Max. |
| `Minimum` | `double` | `double.MinValue` | Giá trị nhỏ nhất. Chỉ khi `Minimum < 0` mới gõ được dấu `-`. |
| `Maximum` | `double` | `double.MaxValue` | Giá trị lớn nhất. |
| `DecimalPlaces` | `int` | `0` | Số chữ số thập phân hiển thị/làm tròn. `0` = số nguyên (không nhận dấu thập phân). |
| `SmallChange` | `double` | `1` | Bước khi nhấn ↑/↓, bấm nút, cuộn chuột. |
| `LargeChange` | `double` | `10` | Bước khi nhấn PageUp/PageDown. |
| `SpinButtonPlacementMode` | `NumberBoxSpinButtonPlacementMode` | `Inline` | `Hidden` ẩn; `Inline` luôn hiện; `Compact` chỉ hiện khi rê chuột hoặc có focus. |
| `IsMouseWheelEnabled` | `bool` | `true` | Cuộn chuột để tăng/giảm (chỉ khi ô đang có focus). **Mới**. |
| `ValidationMode` | `NumberBoxValidationMode` | `InvalidInputOverwritten` | Chữ không phải số: khôi phục theo `Value`, hoặc `Disabled` để giữ nguyên chữ. |
| `ClearButtonEnabled` | `bool` | `true` | Nút xóa (hiện khi có focus và có chữ). Xóa cũng đặt `Value = null`. |
| `AcceptsExpression`, `NumberFormatter` | | | Chưa dùng; giữ lại để tương thích. |

## Sự kiện

| Sự kiện | Mô tả |
|---|---|
| `ValueChanged` | Phát sau khi `Value` thay đổi (routed event, `RoutedEventHandler`). Trước đây khai báo nhưng chưa bao giờ được phát. |

## Phím và chuột

| Thao tác | Kết quả |
|---|---|
| `↑` / `↓` (giữ phím được) | Tăng / giảm `SmallChange` |
| `PageUp` / `PageDown` | Tăng / giảm `LargeChange` |
| Cuộn chuột (khi có focus) | Tăng / giảm `SmallChange` |
| `Enter` | Xác nhận chữ thành `Value` |
| Gõ `.` hoặc `,` | Đổi thành dấu thập phân của văn hoá; chỉ nhận khi `DecimalPlaces > 0` và chưa có dấu thập phân |
| Dán (Ctrl+V) | Chỉ nhận khi nội dung clipboard là số |

## Ví dụ

```xml
<!-- Cơ bản: số nguyên 0..100 -->
<ui:NumberBox Value="{Binding SoLuong}" Minimum="0" Maximum="100" Width="200" />

<!-- Tiền tệ: 2 chữ số thập phân, bước 100 / 1000, có biểu tượng và chữ gợi ý -->
<ui:NumberBox Value="{Binding GiaBan}"
              DecimalPlaces="2" Minimum="0" Maximum="1000000"
              SmallChange="100" LargeChange="1000"
              ui:Element.Icon="fa:DongSign"
              ui:Element.Placeholder="Nhập số tiền..."
              ui:Element.PlaceholderEnabled="True" />

<!-- Nút tăng/giảm gọn: chỉ hiện khi rê chuột hoặc có focus -->
<ui:NumberBox Value="{Binding Tuoi}" Minimum="0" Maximum="150"
              SpinButtonPlacementMode="Compact" />

<!-- Không cho cuộn chuột đổi giá trị, ẩn nút xóa -->
<ui:NumberBox Value="{Binding DiemSo}" IsMouseWheelEnabled="False" ClearButtonEnabled="False" />
```

Trong code:

```csharp
numberBox.ValueChanged += (s, e) => Debug.WriteLine(numberBox.Value);
numberBox.Increment();   // + SmallChange
numberBox.ValidateInput(); // đọc chữ đang gõ thành Value (public)
```

## Lưu ý

- Style mặc định là `UiNumberBoxStyle` (cũng áp ngầm cho `ui:NumberBox`). Khoá `DefaultUiNumberBoxStyle` vẫn dùng được (nay trỏ về cùng style, không còn là bản sao).
- Biểu tượng và nút tăng/giảm dùng `Contellation.Icons` (`fa:ChevronUp` / `fa:ChevronDown`), không còn glyph + `FontFamilyIcon`.
- Logic giới hạn, làm tròn, định dạng dùng chung với MAUI qua `NumberValueHelper` (Core).
