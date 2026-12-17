using System.Windows.Threading;

namespace Contellation.Custom.Controls.ToastNotifications
{
    public class ToastInfo
    {
        public string Message { get; set; }

        public bool ShowDateTime { get; set; } = true;

        public int WaitTime { get; set; } = 6;

        public string CancelStr { get; set; } = "Cancel";

        public string ConfirmStr { get; set; } = "Confirm";

        public Func<bool, bool> ActionBeforeClose { get; set; }

        public bool StaysOpen { get; set; }

        public bool IsCustom { get; set; }

        public ToastType Type { get; set; }

        public Geometry Icon { get; set; }

        public string IconKey { get; set; }

        public Brush IconBrush { get; set; }

        public string IconBrushKey { get; set; }

        public bool ShowCloseButton { get; set; } = true;

        public string Token { get; set; }

        public FlowDirection FlowDirection { get; set; }

        public Dispatcher Dispatcher { get; set; }
    }
}
