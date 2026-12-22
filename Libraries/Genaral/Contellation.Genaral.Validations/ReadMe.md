# Contellation.Genaral.Validations

## Tổng quan

Shared Project kiểm tra dữ liệu của class/model dựa trên Attribute, viết thuần .NET BCL (0 thư viện ngoài). Tương thích trực tiếp với toàn bộ Attribute chuẩn của `System.ComponentModel.DataAnnotations` (`[Required]`, `[StringLength]`, `[Range]`, `[RegularExpression]`, `[EmailAddress]`, `[Phone]`, `[Url]`, `[Compare]`, `[Display]`, ...) và bổ sung các Attribute/Interface tiện dụng của Contellation.

## Tính năng chính

- Tự động thay thế `{0}` trong `ErrorMessage` bằng `[Display(Name = "...")]` hoặc `[DisplayName("...")]`, nếu không có thì dùng tên thuộc tính.
- Xử lý chuỗi toàn khoảng trắng cho `[Required]` (khi `AllowEmptyStrings = false`).
- Bổ sung `[NotEmpty]` (từ chối `null`, chuỗi trắng, `Guid.Empty`, danh sách rỗng) và `[ValidateNested]`.
- Kiểm tra đệ quy đối tượng lồng nhau và danh sách (`IEnumerable`), có chống vòng lặp vô hạn bằng `ReferenceEqualityComparer`.
- Hỗ trợ quy tắc kiểm tra liên trường qua `IValidatableObject` hoặc `In_ValidatableObject`.
- Có cả API tĩnh (`ClassValidator`) lẫn dịch vụ tiêm DI (`In_ClassValidator` / `ClassValidatorService`).

## Cài đặt / Nhúng Shared Project

Shared Project này được bật sẵn trong `Contellation.Genaral.csproj` (mặc định `UseContellationValidations = true`). Nếu dùng hồ sơ tối giản hoặc tự chọn gói:

```xml
<PropertyGroup>
  <ContellationPlatformProfile>Custom</ContellationPlatformProfile>
  <UseContellationValidations>true</UseContellationValidations>
</PropertyGroup>
```

## Ví dụ sử dụng

```csharp
using System.ComponentModel.DataAnnotations;
using Contellation.Genaral.Validations;

public class ProductDto
{
    [Required(ErrorMessage = "{0} Không Được Để Trống !")]
    public string Code { get; set; } = string.Empty;

    [Display(Name = "Tên sản phẩm")]
    [Required(ErrorMessage = "{0} Không Được Để Trống !")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "{0} phải dài từ {2} đến {1} ký tự.")]
    public string Name { get; set; } = string.Empty;

    [Range(1, 1_000_000, ErrorMessage = "{0} phải nằm trong khoảng {1}..{2}.")]
    public decimal Price { get; set; }
}

var item = new ProductDto { Code = "   ", Name = "", Price = 0 };
ValidationSummary result = ClassValidator.Validate(item);

if (!result.IsValid)
{
    // "Code Không Được Để Trống !"
    string? codeError = result.GetError(nameof(ProductDto.Code));
    string allMessages = result.ToMessageString();
}

// Hoặc ném ClassValidationException ngay nếu không hợp lệ:
// result.ThrowIfInvalid();
```

## Lưu ý

- Khi kiểm tra một trường đơn lẻ (ví dụ lúc người dùng rời ô nhập liệu trên WPF/MAUI), dùng `ClassValidator.ValidateProperty(model, nameof(model.Code))`.
- Các kiểu cơ sở (`string`, `int`, `decimal`, `DateTime`, `Guid`, `byte[]`, ...) không bị duyệt đệ quy khi `validateNested = true`.
