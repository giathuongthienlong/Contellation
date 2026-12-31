// Thêm mới: Giao diện ViewModel màn hình 06.2 Nhắn tin nội bộ (hội thoại 2 cột, gửi tin, đánh dấu đã đọc, chỉ xem công ty con).
using DTO.HRM;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace Systems.Interfaces
{
    /// <summary>Giao diện ViewModel màn hình 06.2 Nhắn tin nội bộ.</summary>
    public interface In_InternalChatViewModel
    {
        bool IsLoading { get; }
        bool CanCreate { get; }
        string ActiveCompanyId { get; }

        string SearchKeyword { get; set; }
        ObservableCollection<En_EmployeeProfile> Employees { get; }
        ObservableCollection<En_ChatConversation> Conversations { get; }
        En_ChatConversation? SelectedConversation { get; set; }
        bool IsSelectedConversationWritable { get; }
        bool IsSelectedConversationReadOnly { get; }
        ObservableCollection<En_ChatMessage> Messages { get; }
        string MessageDraft { get; set; }

        // Dialog tạo hội thoại mới
        string NewConvType { get; set; }
        string NewConvTitle { get; set; }
        En_EmployeeProfile? NewConvParticipant { get; set; }
        ObservableCollection<string> ConvTypeOptions { get; }

        ICommand RefreshCommand { get; }
        ICommand OpenCreateConvDialogCommand { get; }
        ICommand CreateConversationCommand { get; }
        ICommand SendMessageCommand { get; }
        ICommand CloseDialogCommand { get; }

        void ApplyPermissions(In_SidebarNavItem? menuItem);
        Task LoadAsync(CancellationToken ct = default);
    }
}
