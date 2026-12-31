// Thêm mới: ViewModel màn hình 06.2 Nhắn tin nội bộ kết nối /api/hrm/chat (hội thoại đa công ty, công ty mẹ chỉ xem hội thoại công ty con).
using Contellation.Custom.Extensions.Inputs;
using Contellation.Custom.Interfaces.Control;
using Contellation.General;
using DTO.HRM;
using System.Collections.ObjectModel;
using System.Windows.Input;
using Systems.Interfaces;

namespace Systems.ViewModels
{
    /// <summary>ViewModel điều phối màn hình 06.2 Nhắn tin nội bộ.</summary>
    public sealed class InternalChatViewModel : OnChanged, In_InternalChatViewModel
    {
        private readonly In_HrmApiClient _apiClient;
        private readonly In_HrmSessionStore _session;
        private readonly In_HrmDialogService _dialog;
        private readonly In_ToastService _toast;

        private readonly List<En_ChatConversation> _allConversations = new();
        private bool _isLoading;
        private bool _canCreate = true;
        private string _searchKeyword = string.Empty;
        private En_ChatConversation? _selectedConversation;
        private string _messageDraft = string.Empty;

        private string _newConvType = "Group";
        private string _newConvTitle = string.Empty;
        private En_EmployeeProfile? _newConvParticipant;

        public bool IsLoading { get => _isLoading; private set => SetProperty(ref _isLoading, value); }
        public bool CanCreate { get => _canCreate; private set => SetProperty(ref _canCreate, value); }
        public string ActiveCompanyId => _session.ActiveCompanyId ?? string.Empty;

        public string SearchKeyword { get => _searchKeyword; set { if (SetProperty(ref _searchKeyword, value)) RebuildConversations(); } }
        public ObservableCollection<En_EmployeeProfile> Employees { get; } = new();
        public ObservableCollection<En_ChatConversation> Conversations { get; } = new();
        public ObservableCollection<En_ChatMessage> Messages { get; } = new();
        public ObservableCollection<string> ConvTypeOptions { get; } = new() { "Direct", "Group", "Department" };

        public En_ChatConversation? SelectedConversation
        {
            get => _selectedConversation;
            set
            {
                if (SetProperty(ref _selectedConversation, value))
                {
                    OnPropertyChanged(nameof(IsSelectedConversationWritable));
                    OnPropertyChanged(nameof(IsSelectedConversationReadOnly));
                    if (value is not null) _ = LoadMessagesAsync(value.ConversationId);
                    else Messages.Clear();
                }
            }
        }

        // Thêm mới: Công ty mẹ chỉ được xem hội thoại công ty con, không được gửi tin nhắn vào hội thoại đó.
        public bool IsSelectedConversationWritable => SelectedConversation is not null
            && (string.IsNullOrWhiteSpace(SelectedConversation.CompanyId)
                || string.Equals(SelectedConversation.CompanyId, ActiveCompanyId, StringComparison.OrdinalIgnoreCase));

        public bool IsSelectedConversationReadOnly => SelectedConversation is not null && !IsSelectedConversationWritable;

        public string MessageDraft { get => _messageDraft; set => SetProperty(ref _messageDraft, value); }
        public string NewConvType { get => _newConvType; set => SetProperty(ref _newConvType, value); }
        public string NewConvTitle { get => _newConvTitle; set => SetProperty(ref _newConvTitle, value); }
        public En_EmployeeProfile? NewConvParticipant { get => _newConvParticipant; set => SetProperty(ref _newConvParticipant, value); }

        public ICommand RefreshCommand { get; }
        public ICommand OpenCreateConvDialogCommand { get; }
        public ICommand CreateConversationCommand { get; }
        public ICommand SendMessageCommand { get; }
        public ICommand CloseDialogCommand { get; }

        public InternalChatViewModel(In_HrmApiClient apiClient, In_HrmSessionStore session, In_HrmDialogService dialog, In_ToastService toast)
        {
            _apiClient = apiClient;
            _session = session;
            _dialog = dialog;
            _toast = toast;

            RefreshCommand = new RelayCommand<object>(async _ => await LoadAsync());
            OpenCreateConvDialogCommand = new RelayCommand<object>(_ =>
            {
                NewConvType = "Group";
                NewConvTitle = string.Empty;
                NewConvParticipant = Employees.FirstOrDefault(e => string.Equals(e.CompanyId, ActiveCompanyId, StringComparison.OrdinalIgnoreCase)) ?? Employees.FirstOrDefault();
                _dialog.ShowDialog(this, "ChatCreateConversationDialogTemplate", 560, 440);
            });
            CreateConversationCommand = new RelayCommand<object>(async _ => await CreateConversationAsync());
            SendMessageCommand = new RelayCommand<object>(async _ => await SendMessageAsync());
            CloseDialogCommand = new RelayCommand<object>(_ => _dialog.CloseActiveDialog());
        }

        public void ApplyPermissions(In_SidebarNavItem? menuItem) => CanCreate = menuItem?.CanCreate ?? true;

        public async Task LoadAsync(CancellationToken ct = default)
        {
            if (IsLoading) return;
            IsLoading = true;
            OnPropertyChanged(nameof(ActiveCompanyId));
            try
            {
                Guid? keepId = SelectedConversation?.ConversationId;
                var empT = _apiClient.GetEmployeesAsync(ct);
                var convT = _apiClient.GetChatConversationsAsync(null, ct);
                await Task.WhenAll(empT, convT);

                Employees.Clear(); foreach (var e in empT.Result) Employees.Add(e);
                _allConversations.Clear();
                _allConversations.AddRange(convT.Result);
                RebuildConversations(keepId);
            }
            catch (Exception ex) { _toast.Error(ex.Message, "06.2 Nhắn tin nội bộ"); }
            finally { IsLoading = false; }
        }

        private void RebuildConversations(Guid? keepId = null)
        {
            Conversations.Clear();
            string kw = (SearchKeyword ?? string.Empty).Trim();
            foreach (var c in _allConversations)
            {
                if (!string.IsNullOrWhiteSpace(kw)
                    && !(c.Title?.Contains(kw, StringComparison.OrdinalIgnoreCase) == true
                         || c.CompanyId?.Contains(kw, StringComparison.OrdinalIgnoreCase) == true))
                    continue;
                Conversations.Add(c);
            }

            En_ChatConversation? pick = Conversations.FirstOrDefault(c => keepId.HasValue && c.ConversationId == keepId.Value)
                ?? Conversations.FirstOrDefault();
            SelectedConversation = pick;
        }

        private async Task LoadMessagesAsync(Guid conversationId)
        {
            try
            {
                List<En_ChatMessage> list = await _apiClient.GetChatMessagesAsync(conversationId, 80);
                list.Reverse(); // Sắp xếp tin nhắn từ cũ đến mới theo thời gian gửi.
                Messages.Clear();
                foreach (var m in list) Messages.Add(m);
            }
            catch (Exception ex) { _toast.Error(ex.Message, "06.2 Nhắn tin nội bộ"); }
        }

        private async Task CreateConversationAsync()
        {
            if (string.IsNullOrWhiteSpace(NewConvTitle)) { _toast.Warning("Vui lòng nhập tiêu đề cuộc hội thoại.", "06.2 Nhắn tin nội bộ"); return; }
            string creator = ResolveSenderEmployeeId();
            var members = new List<string> { creator };
            if (NewConvParticipant is not null && !string.Equals(NewConvParticipant.IdEmployee, creator, StringComparison.OrdinalIgnoreCase))
                members.Add(NewConvParticipant.IdEmployee);
            try
            {
                Guid id = await _apiClient.CreateChatConversationAsync(new En_CreateConversationRequest
                {
                    ConversationType = NewConvType,
                    Title = NewConvTitle.Trim(),
                    CreatedBy = creator,
                    ParticipantEmployeeIds = members
                });
                _dialog.CloseActiveDialog();
                _toast.Success("Đã tạo cuộc hội thoại mới.", "06.2 Nhắn tin nội bộ");
                await LoadAsync();
                SelectedConversation = Conversations.FirstOrDefault(c => c.ConversationId == id) ?? SelectedConversation;
            }
            catch (Exception ex) { _toast.Error(ex.Message, "06.2 Nhắn tin nội bộ"); }
        }

        private async Task SendMessageAsync()
        {
            if (SelectedConversation is null || !IsSelectedConversationWritable || string.IsNullOrWhiteSpace(MessageDraft)) return;
            try
            {
                string sender = ResolveSenderEmployeeId();
                await _apiClient.SendChatMessageAsync(SelectedConversation.ConversationId, new En_SendMessageRequest
                {
                    SenderEmployeeId = sender,
                    MessageType = "Text",
                    Content = MessageDraft.Trim()
                });
                MessageDraft = string.Empty;
                await LoadMessagesAsync(SelectedConversation.ConversationId);
            }
            catch (Exception ex) { _toast.Error(ex.Message, "06.2 Nhắn tin nội bộ"); }
        }

        private string ResolveSenderEmployeeId()
        {
            if (!string.IsNullOrWhiteSpace(_session.EmployeeId)) return _session.EmployeeId!;
            return Employees.FirstOrDefault(e => string.Equals(e.CompanyId, ActiveCompanyId, StringComparison.OrdinalIgnoreCase))?.IdEmployee
                ?? Employees.FirstOrDefault()?.IdEmployee
                ?? "NVA001";
        }
    }
}
