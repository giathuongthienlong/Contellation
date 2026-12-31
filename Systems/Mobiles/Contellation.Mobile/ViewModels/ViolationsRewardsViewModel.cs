// Thêm mới: ViewModel màn hình Vi phạm & Khen thưởng trên ứng dụng di động.
using Contellation.Mobile.Services;
using DTO.HRM;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace Contellation.Mobile.ViewModels
{
    /// <summary>
    /// Hiển thị danh sách vi phạm kỷ luật và khen thưởng của nhân sự.
    /// </summary>
    public sealed class ViolationsRewardsViewModel : MobileViewModelBase
    {
        private readonly MobileHrmApiClient _api;
        private readonly MobileSessionStore _session;
        private bool _showViolations = true;

        public ViolationsRewardsViewModel(MobileHrmApiClient api, MobileSessionStore session)
        {
            _api = api;
            _session = session;

            Violations = new ObservableCollection<En_EmployeeViolation>();
            Rewards = new ObservableCollection<En_EmployeeReward>();

            RefreshCommand = new Command(async () => await LoadAsync());
            ShowViolationsCommand = new Command(() => ShowViolations = true);
            ShowRewardsCommand = new Command(() => ShowViolations = false);
        }

        public ObservableCollection<En_EmployeeViolation> Violations { get; }
        public ObservableCollection<En_EmployeeReward> Rewards { get; }

        public bool ShowViolations
        {
            get => _showViolations;
            set
            {
                if (SetProperty(ref _showViolations, value))
                {
                    OnPropertyChanged(nameof(ShowRewards));
                }
            }
        }

        public bool ShowRewards => !_showViolations;

        public ICommand RefreshCommand { get; }
        public ICommand ShowViolationsCommand { get; }
        public ICommand ShowRewardsCommand { get; }

        public async Task LoadAsync()
        {
            if (IsBusy)
            {
                return;
            }

            try
            {
                IsBusy = true;
                List<En_EmployeeViolation> violations = await _api.GetViolationsAsync(_session.EmployeeId);
                List<En_EmployeeReward> rewards = await _api.GetRewardsAsync(_session.EmployeeId);

                Violations.Clear();
                foreach (En_EmployeeViolation item in violations)
                {
                    Violations.Add(item);
                }

                Rewards.Clear();
                foreach (En_EmployeeReward item in rewards)
                {
                    Rewards.Add(item);
                }

                SetStatus($"Đã tải {Violations.Count} vi phạm và {Rewards.Count} khen thưởng.");
            }
            catch (Exception ex)
            {
                SetStatus($"Không tải được dữ liệu: {ex.Message}", isError: true);
            }
            finally
            {
                IsBusy = false;
            }
        }
    }
}
