// Thêm mới: Cấu hình đầu vào để sinh nội dung LICENSE, tự kiểm tra hợp lệ bằng Contellation.Genaral.Validations.
using System.ComponentModel.DataAnnotations;
using Contellation.Genaral.Validations;

namespace Contellation.Genaral.Licensing
{
    /// <summary>
    /// Thông tin đầu vào để tạo tệp <c>LICENSE</c> hoặc phần đầu tệp mã nguồn.
    /// </summary>
    public sealed class LicenseOptions : In_ValidatableObject
    {
        /// <summary>Loại giấy phép cần tạo (mặc định <see cref="LicenseType.Mit"/>).</summary>
        public LicenseType LicenseType { get; set; } = LicenseType.Mit;

        /// <summary>Tên chủ sở hữu bản quyền (cá nhân hoặc tổ chức).</summary>
        [Display(Name = "Chủ sở hữu bản quyền")]
        [Required(ErrorMessage = "{0} không được để trống.")]
        public string AuthorName { get; set; } = string.Empty;

        /// <summary>Năm bản quyền mặc định (dùng khi không chỉ định <see cref="StartYear"/> / <see cref="EndYear"/>).</summary>
        [Display(Name = "Năm bản quyền")]
        [Range(1970, 9999, ErrorMessage = "{0} phải nằm trong khoảng {1}..{2}.")]
        public int Year { get; set; } = DateTime.UtcNow.Year;

        /// <summary>Năm bắt đầu bản quyền (tùy chọn, dùng để tạo dải năm dạng <c>2024-2026</c>).</summary>
        [Display(Name = "Năm bắt đầu")]
        [Range(1970, 9999, ErrorMessage = "{0} phải nằm trong khoảng {1}..{2}.")]
        public int? StartYear { get; set; }

        /// <summary>Năm kết thúc bản quyền (tùy chọn, mặc định lấy <see cref="Year"/> nếu có <see cref="StartYear"/>).</summary>
        [Display(Name = "Năm kết thúc")]
        [Range(1970, 9999, ErrorMessage = "{0} phải nằm trong khoảng {1}..{2}.")]
        public int? EndYear { get; set; }

        /// <summary>Tên dự án (tùy chọn, xuất hiện trong giấy phép Proprietary / GPL / tiêu đề).</summary>
        public string? ProjectName { get; set; }

        /// <summary>Email liên hệ bản quyền (tùy chọn).</summary>
        [Display(Name = "Email liên hệ")]
        [EmailAddress(ErrorMessage = "{0} không đúng định dạng email.")]
        public string? ContactEmail { get; set; }

        /// <summary>Điều khoản bổ sung riêng (chủ yếu dùng cho <see cref="LicenseType.Proprietary"/>).</summary>
        public string? CustomTerms { get; set; }

        /// <summary>Có chèn dòng <c>SPDX-License-Identifier</c> ở đầu tiêu đề mã nguồn hay không (mặc định <c>true</c>).</summary>
        public bool IncludeSpdxHeader { get; set; } = true;

        /// <summary>Định dạng năm hoặc dải năm bản quyền (ví dụ <c>2026</c> hoặc <c>2024-2026</c>).</summary>
        public string FormatYearRange()
        {
            if (StartYear.HasValue)
            {
                int end = EndYear ?? Year;
                return end > StartYear.Value ? $"{StartYear.Value}-{end}" : StartYear.Value.ToString();
            }

            return Year.ToString();
        }

        /// <inheritdoc />
        public IEnumerable<FieldValidationError> Validate()
        {
            if (StartYear.HasValue && EndYear.HasValue && EndYear.Value < StartYear.Value)
            {
                yield return new FieldValidationError(
                    nameof(EndYear),
                    "Năm kết thúc",
                    "Năm kết thúc không được nhỏ hơn năm bắt đầu.",
                    nameof(EndYear),
                    EndYear);
            }
        }
    }
}
