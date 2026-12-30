// Thêm mới: Giao diện ViewModel màn hình 02.3 Lý lịch trích ngang (tóm tắt hồ sơ nhân sự và hỗ trợ in/xuất).
using DTO.HRM;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace Systems.Interfaces
{
    /// <summary>
    /// Giao diện ViewModel cho màn hình 02.3 Lý lịch trích ngang.
    /// </summary>
    public interface In_EmployeeResumeViewModel
    {
        bool IsLoading { get; }
        bool HasStatusMessage { get; set; }
        string StatusMessage { get; }
        bool IsErrorStatus { get; }
        string CompanyHeader { get; }
        string EmployeeInitials { get; }
        string GenderDisplay { get; }
        string BirthdayDisplay { get; }
        string HireDateDisplay { get; }
        En_EmployeeProfile? Profile { get; }
        ObservableCollection<En_EmployeeProfile> EmployeeChoices { get; }
        En_EmployeeProfile? SelectedEmployeeChoice { get; set; }
        ObservableCollection<En_EmployeeAddress> Addresses { get; }
        ObservableCollection<En_EmployeeContact> Contacts { get; }
        ObservableCollection<En_EmployeeFamily> FamilyMembers { get; }
        ObservableCollection<En_EmployeeBankAccount> BankAccounts { get; }
        ObservableCollection<En_EmploymentContract> Contracts { get; }
        ObservableCollection<En_EmployeeRequiredDocument> RequiredDocuments { get; }
        ObservableCollection<En_EmployeeProbationEvaluation> ProbationEvaluations { get; }

        ICommand RefreshCommand { get; }
        ICommand BackToDetailCommand { get; }
        // Thêm mới: Lệnh đóng hộp thoại 02.3 Lý lịch trích ngang.
        ICommand CloseDialogCommand { get; }
        ICommand PrintResumeCommand { get; }

        Task LoadAsync(string? employeeId = null, CancellationToken ct = default);
    }
}
