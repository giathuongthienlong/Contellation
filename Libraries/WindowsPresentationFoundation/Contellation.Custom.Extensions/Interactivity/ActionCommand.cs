using System.Windows.Input;

namespace Contellation.Custom.Extensions.Interactivity
{
    public sealed class ActionCommand : ICommand
    {
        // Đổi tên (CODING_CONVENTIONS: trường private dùng _camelCase): action → _action, objectAction → _objectAction. Chỉ đổi tên nội bộ, cập nhật mọi chỗ dùng; API công khai không đổi.
        private Action _action;
        private Action<object> _objectAction;

        public ActionCommand(Action action) { _action = action; }

        public ActionCommand(Action<object> objectAction) { _objectAction = objectAction; }

        #region ICommand Members
#pragma warning disable 67
        private event EventHandler CanExecuteChanged;
#pragma warning restore 67

        event EventHandler ICommand.CanExecuteChanged
        {
            add { this.CanExecuteChanged += value; }
            remove { this.CanExecuteChanged -= value; }
        }

        bool ICommand.CanExecute(object parameter)
        {
            return true;
        }

        public void Execute(object parameter)
        {
            if (_objectAction != null)
            {
                _objectAction(parameter);
            }
            else
            {
                _action();
            }
        }
        #endregion
    }
}
