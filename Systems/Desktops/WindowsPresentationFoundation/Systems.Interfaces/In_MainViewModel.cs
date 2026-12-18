using Contellation.Custom.Extensions.Inputs;
using Contellation.Custom.Interfaces;

namespace Systems.Interfaces
{
    public interface In_MainViewModel : IDialogResultable<string>
    {
        string Header { get; set; }

        int TypeGeneral { get; set; }
        Dictionary<int, string> DataList { get; set; }

        IRelayCommand LoginCommand { get; }

        IRelayCommand SystemAutoCommand { get; }

    }
}
