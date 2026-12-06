# Fonts của Contellation.Icons

| File | Bộ | Ghi chú |
|---|---|---|
| `FluentSystemIcons-Regular.ttf.gz.b64` | Fluent Regular | Nén gzip rồi mã hoá Base64 (≈ 1,4 MB). Build tự giải nén ra `obj/contellation-icon-fonts/`. |
| `FluentSystemIcons-Filled.ttf.gz.b64` | Fluent Filled | Như trên (≈ 1,3 MB). |
| `fa-solid-900.ttf`, `fa-regular-400.ttf`, `fa-brands-400.ttf`, `materialdesignicons-webfont.ttf` | Font Awesome Free, Material Design Icons | Hiện **vẫn nằm ở** `Libraries/WindowsPresentationFoundation/Contellation.Custom/Fonts/` (file nhị phân đã có sẵn trong repo). Build tự lấy ở đó. |

**Vì sao Fluent lưu dạng `.b64`?** Cổng đẩy code của agent chỉ đẩy được file văn bản. Giải nén là byte-for-byte: SHA-256 sau khi giải nén là
`FluentSystemIcons-Regular.ttf` = `4cde6c7c681332455c680cda7e8088c2c7826152b9f0cffb02f5f8773b8986bb`,
`FluentSystemIcons-Filled.ttf` = `299bbcd4786071a9eb1696129f0b6e148b02548e9318bf0c849f09875d257131`
(trùng với file trong gói WPF-UI).

**Muốn dùng file `.ttf` thật cho gọn?** Trên máy của bạn: chép `FluentSystemIcons-Regular.ttf` / `-Filled.ttf` (giải nén từ `.b64`, hoặc tải từ <https://github.com/lepoco/wpfui/tree/main/src/Wpf.Ui/Resources/Fonts>) vào thư mục này rồi xoá hai file `.b64`; tương tự có thể `git mv` 4 font còn lại từ `Contellation.Custom/Fonts/` sang đây. Quy tắc build (`Contellation.Icons.Fonts.targets`) ưu tiên file `.ttf` trong thư mục này.

Giấy phép từng font: xem [`../ThirdPartyLicenses/ReadMe.md`](../ThirdPartyLicenses/ReadMe.md).
