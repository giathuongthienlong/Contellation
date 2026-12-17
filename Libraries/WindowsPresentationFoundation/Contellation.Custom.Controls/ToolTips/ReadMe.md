# ToolTip

Thư mục này chỉ chứa **style có khoá** cho control WPF gốc `ToolTip`. Thư viện không tự đổi giao diện control gốc.

```xml
<ToolTip Style="{StaticResource DefaultToolTipStyle}" />
```

Gán cho mọi ToolTip trong cửa sổ: `<Style TargetType="ToolTip" BasedOn="{StaticResource DefaultToolTipStyle}" />` đặt trong `Window.Resources`.

Màu theo khoá chủ đề, nên tự đổi theo Light/Dark/HighContrast. Muốn tuỳ biến thì tạo style `BasedOn="{StaticResource DefaultToolTipStyle}"`.
