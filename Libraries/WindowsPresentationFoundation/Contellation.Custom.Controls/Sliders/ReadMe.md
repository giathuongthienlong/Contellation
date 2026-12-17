# Slider

Thư mục này chỉ chứa **style có khoá** cho control WPF gốc `Slider`. Thư viện không tự đổi giao diện control gốc.

```xml
<Slider Style="{StaticResource DefaultSliderStyle}" />
```

Thành phần trong template: `UiSliderButtonStyle`, `UiSliderThumbStyle`. Rãnh dùng `C_BorderStrongBrush`, nút kéo dùng màu nhấn `C_AccentBrush` (trước là đen), viền focus là `C_FocusIndicatorBrush` (bảng màu: [Themes/ReadMe.md](../Themes/ReadMe.md)).

Màu theo khoá chủ đề, nên tự đổi theo Light/Dark/HighContrast. Muốn tuỳ biến thì tạo style `BasedOn="{StaticResource DefaultSliderStyle}"`.
