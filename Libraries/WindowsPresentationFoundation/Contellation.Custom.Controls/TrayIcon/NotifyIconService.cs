using Contellation.Custom.Controls.Trays.Internal; // Đổi namespace: Contellation.Custom.Controls.TrayIcon.Internal → ...Trays.Internal vì namespace "TrayIcon" trùng tên với lớp mới ui:TrayIcon (CS0101).
using Contellation.Custom.Interfaces.Control;
using System.ComponentModel;
using System.Windows.Controls;

namespace Contellation.Custom.Controls
{
    /// <summary>
    /// Base implementation of the notify icon service.
    /// </summary>
    public class NotifyIconService : INotifyIconService
    {
        // Đổi tên trường private theo quy ước _camelCase (CODING_CONVENTIONS.md): internalNotifyIconManager → _internalNotifyIconManager. Chỉ là private nên không ảnh hưởng API.
        private readonly InternalNotifyIconManager _internalNotifyIconManager;

        public System.Windows.Window ParentWindow { get; internal set; } = null!;

        public int Id => _internalNotifyIconManager.Id;

        public bool IsRegistered => _internalNotifyIconManager.IsRegistered;

        public string TooltipText
        {
            get => _internalNotifyIconManager.TooltipText;
            set => _internalNotifyIconManager.TooltipText = value;
        }

        public ContextMenu? ContextMenu
        {
            get => _internalNotifyIconManager.ContextMenu;
            set => _internalNotifyIconManager.ContextMenu = value;
        }

        public ImageSource? Icon
        {
            get => _internalNotifyIconManager.Icon;
            set => _internalNotifyIconManager.Icon = value;
        }

        public NotifyIconService()
        {
            _internalNotifyIconManager = new InternalNotifyIconManager();

            RegisterHandlers();
        }

        public bool Register()
        {
            if (ParentWindow is not null)
            {
                return _internalNotifyIconManager.Register(ParentWindow);
            }

            return _internalNotifyIconManager.Register();
        }

        public bool Unregister()
        {
            return _internalNotifyIconManager.Unregister();
        }

        /// <inheritdoc />
        public void SetParentWindow(System.Windows.Window parentWindow)
        {
            if (ParentWindow is not null)
            {
                ParentWindow.Closing -= OnParentWindowClosing;
            }

            ParentWindow = parentWindow;
            ParentWindow.Closing += OnParentWindowClosing;
        }

        /// <summary>
        /// This virtual method is called when the user clicks the left mouse button on the tray icon.
        /// </summary>
        protected virtual void OnLeftClick() { }

        /// <summary>
        /// This virtual method is called when the user double-clicks the left mouse button on the tray icon.
        /// </summary>
        protected virtual void OnLeftDoubleClick() { }

        /// <summary>
        /// This virtual method is called when the user clicks the right mouse button on the tray icon.
        /// </summary>
        protected virtual void OnRightClick() { }

        /// <summary>
        /// This virtual method is called when the user double-clicks the right mouse button on the tray icon.
        /// </summary>
        protected virtual void OnRightDoubleClick() { }

        /// <summary>
        /// This virtual method is called when the user clicks the middle mouse button on the tray icon.
        /// </summary>
        protected virtual void OnMiddleClick() { }

        /// <summary>
        /// This virtual method is called when the user double-clicks the middle mouse button on the tray icon.
        /// </summary>
        protected virtual void OnMiddleDoubleClick() { }

        private void OnParentWindowClosing(object? sender, CancelEventArgs e)
        {
            _internalNotifyIconManager.Dispose();
        }

        private void RegisterHandlers()
        {
            _internalNotifyIconManager.LeftClick += OnLeftClick;
            _internalNotifyIconManager.LeftDoubleClick += OnLeftDoubleClick;
            _internalNotifyIconManager.RightClick += OnRightClick;
            _internalNotifyIconManager.RightDoubleClick += OnRightDoubleClick;
            _internalNotifyIconManager.MiddleClick += OnMiddleClick;
            _internalNotifyIconManager.MiddleDoubleClick += OnMiddleDoubleClick;
        }
    }
}
