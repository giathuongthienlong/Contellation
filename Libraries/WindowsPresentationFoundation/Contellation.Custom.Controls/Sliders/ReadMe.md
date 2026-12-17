# Slider

Thư mục này chỉ chứa **style có khoá** cho control WPF gốc `Slider`. Thư viện không tự đổi giao diện control gốc.

```xml
<Slider Style="{StaticResource DefaultSliderStyle}" />
```

Thành phần trong template: `UiSliderButtonStyle`, `UiSliderThumbStyle`. Màu thanh đã chọn là `ControlSelectionBrush`, viền focus là `ControlFocusIndicatorBrush`.

Màu theo khoá chủ đề, nên tự đổi theo Light/Dark/HighContrast. Muốn tuỳ biến thì tạo style `BasedOn="{StaticResource DefaultSliderStyle}"`.
