# Separator

Thư mục này chỉ chứa **style có khoá** cho control WPF gốc `Separator`. Thư viện không tự đổi giao diện control gốc.

```xml
<Separator Style="{StaticResource DefaultSeparatorStyle}" />
```

Màu theo khoá chủ đề, nên tự đổi theo Light/Dark/HighContrast. Muốn tuỳ biến thì tạo style `BasedOn="{StaticResource DefaultSeparatorStyle}"`.
