# Frame, Page

Thư mục này chỉ chứa **style có khoá** cho control WPF gốc `Frame`. Thư viện không tự đổi giao diện control gốc.

```xml
<Frame Style="{StaticResource DefaultFrameStyle}" />
```

`Page` gốc dùng `DefaultPageStyle`.

Màu theo khoá chủ đề, nên tự đổi theo Light/Dark/HighContrast. Muốn tuỳ biến thì tạo style `BasedOn="{StaticResource DefaultFrameStyle}"`.
