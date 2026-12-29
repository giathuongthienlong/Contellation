// Thay đổi: Bổ sung các thuộc tính điều phối màn hình 01.1 Login và 01.2 Main Shell & Dashboard, giữ nguyên các thành viên cũ để tương thích ngược.
using Contellation.Custom.Extensions.Inputs;
using Contellation.Custom.Interfaces;

namespace Systems.Interfaces
{
    /// <summary>
    /// Hợp đồng ViewModel gốc của cửa sổ chính Contellation WPF.
    /// </summary>
    public interface In_MainViewModel : IDialogResultable<string>
    {
        string Header { get; set; }

        int TypeGeneral { get; set; }
        Dictionary<int, string> DataList { get; set; }

        IRelayCommand LoginCommand { get; }

        IRelayCommand SystemAutoCommand { get; }

        /// <summary>Tiêu đề hiển thị trên thanh tiêu đề cửa sổ (TitleBar).</summary>
        string WindowTitle { get; set; }

        /// <summary>Trạng thái đã xác thực để chuyển giữa màn hình 01.1 Login và 01.2 Main Shell.</summary>
        bool IsAuthenticated { get; set; }

        /// <summary>ViewModel màn hình 01.1 Đăng nhập.</summary>
        In_LoginViewModel LoginViewModel { get; }

        /// <summary>ViewModel màn hình 01.2 Khung chính và Dashboard.</summary>
        In_MainShellViewModel MainShellViewModel { get; }
    }
}
