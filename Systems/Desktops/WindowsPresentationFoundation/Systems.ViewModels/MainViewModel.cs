using BLL.Interfaces;
// Dialog đã chuyển từ namespace Contellation.Custom.Controls.Windows.Dialogs sang Contellation.Custom.Controls (namespace cũ không còn → lỗi CS0246).
using Contellation.Custom.Controls;
using Contellation.Custom.Enums.Control;
using Contellation.Custom.Extensions;
using Contellation.Custom.Extensions.Inputs;
using Contellation.Custom.Themes;
using Contellation.Genaral.QRCoder;
using System.Collections;
using System.Windows;
using Systems.Interfaces;
using Systems.Windows;

namespace Systems.ViewModels
{
    public class MainViewModel : DependencyObject, In_MainViewModel
    {
        public string Header
        {
            get => (string)GetValue(HeaderProperty);
            set => SetValue(HeaderProperty, value);
        }
        public static readonly DependencyProperty HeaderProperty =
            DependencyProperty.Register(nameof(Header), typeof(string),
                typeof(MainViewModel), new PropertyMetadata("Hello World"));

        public int TypeGeneral
        {
            get => (int)GetValue(TypeGeneralProperty);
            set => SetValue(TypeGeneralProperty, value);
        }
        public static readonly DependencyProperty TypeGeneralProperty =
            DependencyProperty.Register(nameof(TypeGeneral), typeof(int),
                typeof(MainViewModel), new PropertyMetadata(0));

        public Dictionary<int, string> DataList
        {
            get => (Dictionary<int, string>)GetValue(DataListProperty);
            set => SetValue(DataListProperty, value);
        }
        public static readonly DependencyProperty DataListProperty =
            DependencyProperty.Register(nameof(DataList), typeof(Dictionary<int, string>),
                typeof(MainViewModel), new PropertyMetadata(new Dictionary<int, string>()));

        public In_Repository RepositoryWapper
        {
            get => (In_Repository)GetValue(RepositoryWrapperProperty);
            set => SetValue(RepositoryWrapperProperty, value);
        }
        public static readonly DependencyProperty RepositoryWrapperProperty =
            DependencyProperty.Register(nameof(RepositoryWapper), typeof(In_Repository),
                typeof(MainViewModel), new PropertyMetadata(default));

        public IRelayCommand SystemAutoCommand => (IRelayCommand)GetValue(SystemAutoCommandProperty);
        public static readonly DependencyProperty SystemAutoCommandProperty =
            DependencyProperty.Register(nameof(SystemAutoCommand), typeof(IRelayCommand),
           typeof(MainViewModel), new PropertyMetadata(null));

        public IRelayCommand LoginCommand => (IRelayCommand)GetValue(LoginCommandProperty);
        public static readonly DependencyProperty LoginCommandProperty = DependencyProperty.Register(nameof(LoginCommand), typeof(IRelayCommand),
           typeof(MainViewModel), new PropertyMetadata(null));

        public IRelayCommand CloseCmd => (IRelayCommand)GetValue(CloseCmdProperty);
        public static readonly DependencyProperty CloseCmdProperty = DependencyProperty.Register(nameof(CloseCmd), typeof(IRelayCommand),
           typeof(MainViewModel), new PropertyMetadata(null));

        public MainViewModel(In_Repository _RepositoryWapper)
        {
            SetCurrentValue(RepositoryWrapperProperty, _RepositoryWapper);

            SetCurrentValue(DataListProperty, new Dictionary<int, string>()
            {
                { 1, "One " },
                { 2, "Two " },
                { 3, "Three " },
                { 4, "Four " },
                { 5, "Five " }
            });
        }

        protected async void OnMenu_Click(string? p = "")
        {
            try
            {
                if (p == "HD78")
                {
                    //OpenTab("HD78", new HD78ViewModel(), allowMultiple: true);
                }
                else if (p == "AutoEDI")
                {
                }
                else if (p == "HDXT")
                {
                    //OpenTab("Xuất Tay", new HDXTViewModel(), allowMultiple: true);
                }
                else if (p == "UserInfo")
                {
                    //OpenTab("Thông tin User", new UserInfoViewModel());
                }
                else if (p == "UserAccount")
                {
                    //OpenTab("Tài khoản", new UserAccountViewModel());
                }
                else if (p == "SanLuong")
                {
                    //OpenTab("Sản Lượng", new SanLuongViewModel());
                }
            }
            catch (Exception ex)
            {
                //ms = new Contellation.Custom.Controls.MessageBox()
                //{
                //    Title = "Lỗi chụp báo IT",
                //    Content = $"Dòng: {ex.StackTrace},\nLỗi: {ex.Message}"
                //};
                //await ms.ShowDialogAsync();
            }
            finally
            {
            }
        }

        //protected async void OnLogin(bool checkLogin)
        protected async void OnLogin(string? value = "")
        {
            try
            {
                TypeGeneral = 0;

                var dialog = new GeneralDialog() { DataContext = this };

                // ★★★★★ QUAN TRỌNG: Phải await GetResultAsync để gán CloseAction
                _ = Dialog.Show(dialog).Initialize<MainViewModel>(vm => vm.Result = nameof(MainViewModel)).GetResultAsync<string>();

            }
            catch (Exception ex)
            {
                //ms = new Contellation.Custom.Controls.MessageBox()
                //{
                //    Title = "Lỗi chụp báo IT",
                //    Content = $"Dòng: {ex.StackTrace},\nLỗi: {ex.Message}"
                //};
                //await ms.ShowDialogAsync();
            }
            finally
            {
            }
        }


        public Action? CloseAction { get; set; }

        private string? _result;

        public string? Result
        {
            get { return _result; }
#if NET40
                set {_result = value;}
#else
            set { _result = value; }
#endif
        }

        private string? _message;

        public string? Message
        {
            get => _message;
#if NET40
                set {_message = value;}
#else
            set { _message = value; }
#endif
        }
    }
}
