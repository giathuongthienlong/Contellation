using Systems.Interfaces;

namespace Contellation
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Contellation.Custom.Controls.Window
    {
        public MainWindow(In_MainViewModel in_Main)
        {
            InitializeComponent();
            DataContext = in_Main;
        }
    }
}