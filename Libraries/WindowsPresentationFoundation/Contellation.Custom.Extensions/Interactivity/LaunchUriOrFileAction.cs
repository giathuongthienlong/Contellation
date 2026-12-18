using Contellation.Custom.Interactivities;
using System.Diagnostics;

namespace Contellation.Custom.Extensions.Interactivity
{
    public class LaunchUriOrFileAction : TriggerAction<DependencyObject>
    {
        public string Path
        {
            get { return (string)this.GetValue(PathProperty); }
            set { this.SetValue(PathProperty, value); }
        }
        public static readonly DependencyProperty PathProperty = DependencyProperty.Register(nameof(Path), typeof(string), typeof(LaunchUriOrFileAction));

        public LaunchUriOrFileAction() { }

        protected override void Invoke(object parameter)
        {
            if (this.AssociatedObject != null && !string.IsNullOrEmpty(this.Path))
            {
                var processStartInfo = new ProcessStartInfo(this.Path)
                {
                    UseShellExecute = true
                };
                Process.Start(processStartInfo);
            }
        }
    }
}
