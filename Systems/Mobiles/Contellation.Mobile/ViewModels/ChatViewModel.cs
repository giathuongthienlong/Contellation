// Thêm mới: ViewModel Nhắn tin nội bộ trên Mobile (danh sách hội thoại kèm tin chưa đọc, bong bóng tin nhắn, chat 1:1 & nhóm, tự làm mới khi mở trang).
using Contellation.Mobile.Services;
using DTO.HRM;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace Contellation.Mobile.ViewModels
{
    /// <summary>
    /// Điều phối tính năng Nhắn tin nội bộ (06.2) trên ứng dụng di động Contellation.Mobile.
    /// </summary>
    public sealed class ChatViewModel : MobileViewModelBase
    {
        private readonly MobileHrmApiClient _api;
        private readonly MobileSessionStore _session;

        private bool _isListMode = true;
        private bool _isConversationMode;
        private bool _isNewChatMode;
        private bool _isGroupNewChat;

        private En_ChatConversationSummary? _activeConversation;
        private string _draftMessage = string.Empty;
        private string _newGroupTitle = string.Empty;
        private En_EmployeeProfile? _selectedColleague;

        public ChatViewModel(MobileHrmApiClient api, MobileSessionStore session)
        {
            _api = api;
            _session = session;

            Conversations = new ObservableCollection<En_ChatConversationSummary>();
            Messages = new ObservableCollection<En_MobileChatBubble>();
            Colleagues = new ObservableCollection<En_EmployeeProfile>();
            SelectedGroupMembers = new ObservableCollection<En_EmployeeProfile>();

            RefreshCommand = new Command(async () => await LoadConversationsAsync());
            OpenConversationCommand = new Command<En_ChatConversationSummary>(async c => await OpenConversationAsync(c));
            BackToListCommand = new Command(async () => await BackToListAsync());
            SendMessageCommand = new Command(async () => await SendMessageAsync());
            OpenNewDirectCommand = new Command(async () => await OpenNewChatAsync(isGroup: false));
            OpenNewGroupCommand = new Command(async () => await OpenNewChatAsync(isGroup: true));
            AddGroupMemberCommand = new Command(AddSelectedMemberToGroup);
            RemoveGroupMemberCommand = new Command<En_EmployeeProfile>(RemoveMemberFromGroup);
            CreateConversationCommand = new Command(async () => await CreateConversationAsync());
        }

        public ObservableCollection<En_ChatConversationSummary> Conversations { get; }
        public ObservableCollection<En_MobileChatBubble> Messages { get; }
        public ObservableCollection<En_EmployeeProfile> Colleagues { get; }
        public ObservableCollection<En_EmployeeProfile> SelectedGroupMembers { get; }

        public bool IsListMode
        {
            get => _isListMode;
            private set => SetProperty(ref _isListMode, value);
        }

        public bool IsConversationMode
        {
            get => _isConversationMode;
            private set => SetProperty(ref _isConversationMode, value);
        }

        public bool IsNewChatMode
        {
            get => _isNewChatMode;
            private set => SetProperty(ref _isNewChatMode, value);
        }

        public bool IsGroupNewChat
        {
            get => _isGroupNewChat;
            private set
            {
                if (SetProperty(ref _isGroupNewChat, value))
                {
                    OnPropertyChanged(nameof(NewChatHeading));
                }
            }
        }

        public string NewChatHeading => IsGroupNewChat ? "Tạo nhóm nhắn tin mới" : "Bắt đầu trò chuyện 1:1";

        public En_ChatConversationSummary? ActiveConversation
        {
            get => _activeConversation;
            private set
            {
                if (SetProperty(ref _activeConversation, value))
                {
                    OnPropertyChanged(nameof(ActiveConversationTitle));
                }
            }
        }

        public string ActiveConversationTitle =>
            ActiveConversation == null
                ? "Hội thoại"
                : (string.IsNullOrWhiteSpace(ActiveConversation.Title) ? ActiveConversation.ConversationType : ActiveConversation.Title);

        public string DraftMessage
        {
            get => _draftMessage;
            set => SetProperty(ref _draftMessage, value);
        }

        public string NewGroupTitle
        {
            get => _newGroupTitle;
            set => SetProperty(ref _newGroupTitle, value);
        }

        public En_EmployeeProfile? SelectedColleague
        {
            get => _selectedColleague;
            set => SetProperty(ref _selectedColleague, value);
        }

        public ICommand RefreshCommand { get; }
        public ICommand OpenConversationCommand { get; }
        public ICommand BackToListCommand { get; }
        public ICommand SendMessageCommand { get; }
        public ICommand OpenNewDirectCommand { get; }
        public ICommand OpenNewGroupCommand { get; }
        public ICommand AddGroupMemberCommand { get; }
        public ICommand RemoveGroupMemberCommand { get; }
        public ICommand CreateConversationCommand { get; }

        /// <summary>Làm mới nhẹ nhàng theo chu kỳ polling khi trang đang hiển thị.</summary>
        public async Task PollRefreshAsync()
        {
            if (IsBusy)
            {
                return;
            }

            try
            {
                if (IsConversationMode && ActiveConversation != null)
                {
                    await LoadMessagesCoreAsync(ActiveConversation.ConversationId);
                }
                else if (IsListMode)
                {
                    await LoadConversationsCoreAsync();
                }
            }
            catch
            {
                // Bỏ qua lỗi mạng tạm thời trong chu kỳ polling để không làm phiền người dùng.
            }
        }

        public async Task LoadConversationsAsync()
        {
            if (IsBusy)
            {
                return;
            }

            try
            {
                IsBusy = true;
                await LoadConversationsCoreAsync();
                SetStatus(Conversations.Count > 0
                    ? $"Có {Conversations.Count} hội thoại trong phạm vi công ty {_session.ActiveCompanyId}."
                    : "Chưa có hội thoại nào. Nhấn Chat 1:1 hoặc Tạo nhóm để bắt đầu.");
            }
            catch (Exception ex)
            {
                SetStatus($"Không tải được hội thoại: {ex.Message}", isError: true);
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task LoadConversationsCoreAsync()
        {
            List<En_ChatConversationSummary> items = await _api.GetChatConversationSummariesAsync();
            Conversations.Clear();
            foreach (En_ChatConversationSummary item in items)
            {
                Conversations.Add(item);
            }
        }

        private async Task OpenConversationAsync(En_ChatConversationSummary? conv)
        {
            if (conv == null || IsBusy)
            {
                return;
            }

            try
            {
                IsBusy = true;
                ActiveConversation = conv;
                SwitchMode(list: false, conversation: true, newChat: false);
                await LoadMessagesCoreAsync(conv.ConversationId);
                SetStatus(string.Empty);
            }
            catch (Exception ex)
            {
                SetStatus($"Không mở được hội thoại: {ex.Message}", isError: true);
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task LoadMessagesCoreAsync(Guid conversationId)
        {
            List<En_ChatMessage> msgs = await _api.GetChatMessagesAsync(conversationId, 50);
            msgs.Reverse(); // API trả mới nhất trước -> đảo lại để tin mới nhất ở dưới cùng.

            string myId = _session.EmployeeId ?? _session.Username;
            Messages.Clear();
            long? latestOtherMsgId = null;

            foreach (En_ChatMessage m in msgs)
            {
                bool isMine = string.Equals(m.SenderEmployeeId, myId, StringComparison.OrdinalIgnoreCase);
                if (!isMine)
                {
                    latestOtherMsgId = m.MessageId;
                }

                Messages.Add(new En_MobileChatBubble
                {
                    MessageId = m.MessageId,
                    SenderEmployeeId = m.SenderEmployeeId,
                    SenderName = string.IsNullOrWhiteSpace(m.SenderName) ? m.SenderEmployeeId : m.SenderName,
                    Content = m.Content ?? string.Empty,
                    SentAt = m.SentAt,
                    IsMine = isMine
                });
            }

            // Đánh dấu đã đọc mọi tin nhắn mới từ đồng nghiệp trong hội thoại này.
            if (latestOtherMsgId.HasValue && !string.IsNullOrWhiteSpace(_session.EmployeeId))
            {
                foreach (En_ChatMessage m in msgs)
                {
                    if (!string.Equals(m.SenderEmployeeId, myId, StringComparison.OrdinalIgnoreCase))
                    {
                        try
                        {
                            await _api.MarkChatMessageReadAsync(conversationId, m.MessageId);
                        }
                        catch
                        {
                            // Không làm gián đoạn luồng hiển thị nếu hội thoại chỉ có quyền xem (công ty mẹ xem công ty con).
                            break;
                        }
                    }
                }
            }
        }

        private async Task SendMessageAsync()
        {
            if (IsBusy || ActiveConversation == null || string.IsNullOrWhiteSpace(DraftMessage))
            {
                return;
            }

            try
            {
                IsBusy = true;
                string text = DraftMessage.Trim();
                await _api.SendChatMessageAsync(ActiveConversation.ConversationId, text);
                DraftMessage = string.Empty;
                await LoadMessagesCoreAsync(ActiveConversation.ConversationId);
                SetStatus(string.Empty);
            }
            catch (Exception ex)
            {
                SetStatus($"Không gửi được tin nhắn: {ex.Message}", isError: true);
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task BackToListAsync()
        {
            ActiveConversation = null;
            SwitchMode(list: true, conversation: false, newChat: false);
            await LoadConversationsAsync();
        }

        private async Task OpenNewChatAsync(bool isGroup)
        {
            IsGroupNewChat = isGroup;
            NewGroupTitle = string.Empty;
            SelectedGroupMembers.Clear();
            SwitchMode(list: false, conversation: false, newChat: true);

            if (Colleagues.Count == 0)
            {
                try
                {
                    IsBusy = true;
                    List<En_EmployeeProfile> emps = await _api.GetEmployeesAsync();
                    string myId = _session.EmployeeId ?? string.Empty;
                    foreach (En_EmployeeProfile e in emps)
                    {
                        if (!string.Equals(e.IdEmployee, myId, StringComparison.OrdinalIgnoreCase))
                        {
                            Colleagues.Add(e);
                        }
                    }

                    SelectedColleague ??= Colleagues.FirstOrDefault();
                }
                catch (Exception ex)
                {
                    SetStatus($"Không tải được danh sách đồng nghiệp: {ex.Message}", isError: true);
                }
                finally
                {
                    IsBusy = false;
                }
            }
        }

        private void AddSelectedMemberToGroup()
        {
            if (SelectedColleague == null)
            {
                return;
            }

            if (!SelectedGroupMembers.Any(x => string.Equals(x.IdEmployee, SelectedColleague.IdEmployee, StringComparison.OrdinalIgnoreCase)))
            {
                SelectedGroupMembers.Add(SelectedColleague);
            }
        }

        private void RemoveMemberFromGroup(En_EmployeeProfile? emp)
        {
            if (emp != null)
            {
                SelectedGroupMembers.Remove(emp);
            }
        }

        private async Task CreateConversationAsync()
        {
            if (IsBusy)
            {
                return;
            }

            try
            {
                string type = IsGroupNewChat ? "Group" : "Direct";
                List<string> participants = new();
                string title;

                if (IsGroupNewChat)
                {
                    if (string.IsNullOrWhiteSpace(NewGroupTitle))
                    {
                        SetStatus("Vui lòng nhập tên nhóm trò chuyện.", isError: true);
                        return;
                    }

                    foreach (En_EmployeeProfile m in SelectedGroupMembers)
                    {
                        participants.Add(m.IdEmployee);
                    }

                    if (participants.Count == 0 && SelectedColleague != null)
                    {
                        participants.Add(SelectedColleague.IdEmployee);
                    }

                    if (participants.Count == 0)
                    {
                        SetStatus("Vui lòng chọn ít nhất một đồng nghiệp vào nhóm.", isError: true);
                        return;
                    }

                    title = NewGroupTitle.Trim();
                }
                else
                {
                    if (SelectedColleague == null)
                    {
                        SetStatus("Vui lòng chọn đồng nghiệp để bắt đầu trò chuyện 1:1.", isError: true);
                        return;
                    }

                    participants.Add(SelectedColleague.IdEmployee);
                    title = $"Trao đổi với {SelectedColleague.DisplayName}";
                }

                IsBusy = true;
                Guid newId = await _api.CreateChatConversationAsync(type, title, participants);
                await LoadConversationsCoreAsync();
                En_ChatConversationSummary? created = Conversations.FirstOrDefault(c => c.ConversationId == newId);
                if (created != null)
                {
                    ActiveConversation = created;
                    SwitchMode(list: false, conversation: true, newChat: false);
                    await LoadMessagesCoreAsync(newId);
                }
                else
                {
                    SwitchMode(list: true, conversation: false, newChat: false);
                }

                SetStatus("Đã tạo hội thoại thành công.");
            }
            catch (Exception ex)
            {
                SetStatus($"Không tạo được hội thoại: {ex.Message}", isError: true);
            }
            finally
            {
                IsBusy = false;
            }
        }

        private void SwitchMode(bool list, bool conversation, bool newChat)
        {
            IsListMode = list;
            IsConversationMode = conversation;
            IsNewChatMode = newChat;
        }
    }
}
