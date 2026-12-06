# Fonts của Contellation.Icons

| File | Bộ | Ghi chú |
|---|---|---|
| `fa-solid-900.ttf.gz.b64` | Font Awesome Free 6.5.1 - Solid | Nén gzip rồi mã hoá Base64 (≈ 230 KB). |
| `fa-regular-400.ttf.gz.b64` | Font Awesome Free - Regular | ≈ 36 KB. |
| `fa-brands-400.ttf.gz.b64` | Font Awesome Free - Brands | ≈ 164 KB. |
| `materialdesignicons-webfont.ttf.gz.b64` | Material Design Icons | ≈ 800 KB. |
| `FluentSystemIcons-Regular.ttf.gz.b64` | Fluent Regular | ≈ 1,4 MB. |
| `FluentSystemIcons-Filled.ttf.gz.b64` | Fluent Filled | ≈ 1,3 MB. |

Cả 6 font đều lưu dạng `.ttf.gz.b64`; build tự giải nén ra `obj/contellation-icon-fonts/` (target `ContellationUnpackIconFonts` trong `../Contellation.Icons.Fonts.targets`). Thư mục `Contellation.Custom/Fonts/` cũ đã bị xoá: font Free chuyển về đây, font Pro đã gỡ khỏi repo.

**Vì sao lưu dạng `.b64`?** Cổng đẩy code của agent chỉ đẩy được file văn bản. Giải nén là byte-for-byte với file `.ttf` gốc (đã kiểm bằng `cmp`). SHA-256 của 2 font Fluent sau khi giải nén:
`FluentSystemIcons-Regular.ttf` = `4cde6c7c681332455c680cda7e8088c2c7826152b9f0cffb02f5f8773b8986bb`,
`FluentSystemIcons-Filled.ttf` = `299bbcd4786071a9eb1696129f0b6e148b02548e9318bf0c849f09875d257131`
(trùng với file trong gói WPF-UI).

**Muốn dùng file `.ttf` thật cho gọn?** Trên máy của bạn: giải nén `.b64` (`base64 -d x.ttf.gz.b64 | gunzip > x.ttf`) hoặc tải font gốc, đặt `.ttf` vào thư mục này rồi xoá `.b64` tương ứng. Quy tắc build ưu tiên file `.ttf` trong thư mục này.

Giấy phép từng font: xem [`../ThirdPartyLicenses/ReadMe.md`](../ThirdPartyLicenses/ReadMe.md).
