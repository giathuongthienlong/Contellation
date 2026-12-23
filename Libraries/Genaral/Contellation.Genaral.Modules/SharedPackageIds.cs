// Thêm mới: Hằng số Id chuẩn của từng Shared Project Contellation.Genaral để tránh sai chính tả khi gọi OpenPackage/ClosePackage.
namespace Contellation.Genaral.Modules
{
    /// <summary>
    /// Danh sách Id chuẩn của các Shared Project trong <c>Libraries/Genaral</c>.
    /// </summary>
    public static class SharedPackageIds
    {
        /// <summary>Shared Project Interfaces (tiền tố <c>In_</c>).</summary>
        public const string Interfaces = "Contellation.General.Interfaces";

        /// <summary>Shared Project Extensions.</summary>
        public const string Extensions = "Contellation.General.Extensions";

        /// <summary>Shared Project Converters.</summary>
        public const string Converters = "Contellation.General.Converters";

        /// <summary>Shared Project Exceptions.</summary>
        public const string Exceptions = "Contellation.General.Exceptions";

        /// <summary>Shared Project Enums.</summary>
        public const string Enums = "Contellation.Genaral.Enums";

        /// <summary>Shared Project Structs.</summary>
        public const string Structs = "Contellation.Genaral.Structs";

        /// <summary>Shared Project Helpers (Config XML...).</summary>
        public const string Helpers = "Contellation.Genaral.Heplers";

        /// <summary>Shared Project HTTP client.</summary>
        public const string Https = "Contellation.Genaral.Https";

        /// <summary>Shared Project QRCoder.</summary>
        public const string QRCoder = "Contellation.Genaral.QRCoder";

        /// <summary>Shared Project SQL Server / TDS.</summary>
        public const string Servers = "Contellation.Genaral.Servers";

        /// <summary>Shared Project kiểm tra dữ liệu Attribute.</summary>
        public const string Validations = "Contellation.Genaral.Validations";

        /// <summary>Shared Project sinh LICENSE.</summary>
        public const string Licensing = "Contellation.Genaral.Licensing";

        /// <summary>Shared Project phân luồng gói (chính Shared Project này).</summary>
        public const string Modules = "Contellation.Genaral.Modules";
    }
}
