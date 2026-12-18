using Contellation.Custom.Extensions.Interactivity;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Windows.Navigation;

namespace Contellation.Custom.Interactivities
{
    internal static class InteractionContext
    {
        #region private fields

        // Đổi tên (CODING_CONVENTIONS: trường private dùng _camelCase): runtimeAssembly → _runtimeAssembly, playerContextInstance → _playerContextInstance, activeNavigationViewModelObject → _activeNavigationViewModelObject, libraryNamePropertyInfo → _libraryNamePropertyInfo, activeNavigationViewModelPropertyInfo → _activeNavigationViewModelPropertyInfo, canGoBackPropertyInfo → _canGoBackPropertyInfo, canGoForwardPropertyInfo → _canGoForwardPropertyInfo, sketchFlowAnimationPlayerPropertyInfo → _sketchFlowAnimationPlayerPropertyInfo, goBackMethodInfo → _goBackMethodInfo, goForwardMethodInfo → _goForwardMethodInfo, navigateToScreenMethodInfo → _navigateToScreenMethodInfo, invokeStateChangeMethodInfo → _invokeStateChangeMethodInfo, playSketchFlowAnimationMethodInfo → _playSketchFlowAnimationMethodInfo, navigationService → _navigationService, LibraryName → _libraryName, NavigationData → _navigationData. Chỉ đổi tên nội bộ, cập nhật mọi chỗ dùng; API công khai không đổi.
        private static Assembly _runtimeAssembly;
        private static object _playerContextInstance;
        private static object _activeNavigationViewModelObject;
        private static PropertyInfo _libraryNamePropertyInfo;
        private static PropertyInfo _activeNavigationViewModelPropertyInfo;
        private static PropertyInfo _canGoBackPropertyInfo;
        private static PropertyInfo _canGoForwardPropertyInfo;
        private static PropertyInfo _sketchFlowAnimationPlayerPropertyInfo;
        private static MethodInfo _goBackMethodInfo;
        private static MethodInfo _goForwardMethodInfo;
        private static MethodInfo _navigateToScreenMethodInfo;
        private static MethodInfo _invokeStateChangeMethodInfo;
        private static MethodInfo _playSketchFlowAnimationMethodInfo;

        private static NavigationService _navigationService;
        private static readonly string _libraryName;
        private static readonly Dictionary<string, Serializer.Data> _navigationData =
            new Dictionary<string, Serializer.Data>(StringComparer.OrdinalIgnoreCase);


        #endregion private fields

        static InteractionContext()
        {
            _runtimeAssembly = FindPlatformRuntimeAssembly();

            if (_runtimeAssembly != null)
            {
                InitializeRuntimeNavigation();
                _libraryName = (string)_libraryNamePropertyInfo.GetValue(_playerContextInstance, null);

                LoadNavigationData(_libraryName);
            }
            else
            {
                InitalizePlatformNavigation();
            }
        }

        #region properties

        public static object ActiveNavigationViewModelObject
        {
            get
            {
                return _activeNavigationViewModelObject ?? _activeNavigationViewModelPropertyInfo.GetValue(_playerContextInstance, null);
            }

            internal set // for unit test
            {
                _activeNavigationViewModelObject = value;
            }
        }

        private static bool IsPrototypingRuntimeLoaded
        {
            get { return _runtimeAssembly != null; }
        }

        private static bool CanGoBack
        {
            get { return (bool)_canGoBackPropertyInfo.GetValue(ActiveNavigationViewModelObject, null); }
        }

        private static bool CanGoForward
        {
            get { return (bool)_canGoForwardPropertyInfo.GetValue(ActiveNavigationViewModelObject, null); }
        }

        #endregion properties

        #region public methods

        public static void GoBack()
        {
            if (IsPrototypingRuntimeLoaded)
            {
                if (CanGoBack)
                {
                    _goBackMethodInfo.Invoke(ActiveNavigationViewModelObject, null);
                }
            }
            else
            {
                PlatformGoBack();
            }
        }

        public static void GoForward()
        {
            if (IsPrototypingRuntimeLoaded)
            {
                if (CanGoForward)
                {
                    _goForwardMethodInfo.Invoke(ActiveNavigationViewModelObject, null);
                }
            }
            else
            {
                PlatformGoForward();
            }
        }

        public static bool IsScreen(string screenName)
        {
            if (!IsPrototypingRuntimeLoaded)
            {
                return false;
            }

            return GetScreenClassName(screenName) != null;
        }

        public static void GoToScreen(string screenName, Assembly assembly)
        {
            if (IsPrototypingRuntimeLoaded)
            {
                string screenClassName = GetScreenClassName(screenName);

                if (string.IsNullOrEmpty(screenClassName))
                {
                    return;
                }

                object[] paramArrary = new object[] { screenClassName, true };

                _navigateToScreenMethodInfo.Invoke(ActiveNavigationViewModelObject, paramArrary);
            }
            else
            {
                if (assembly == null)
                {
                    return;
                }

                AssemblyName assemblyName = new AssemblyName(assembly.FullName);
                if (assemblyName != null)
                {
                    string hostAssembly = assemblyName.Name;
                    PlatformGoToScreen(hostAssembly, screenName);
                }
            }
        }

        public static void GoToState(string screen, string state)
        {
            if (string.IsNullOrEmpty(screen) || string.IsNullOrEmpty(state))
            {
                return;
            }

            if (IsPrototypingRuntimeLoaded)
            {
                object[] paramArrary = new object[] { screen, state, false };

                _invokeStateChangeMethodInfo.Invoke(ActiveNavigationViewModelObject, paramArrary);
            }
            else
            {
            }
        }

        public static void PlaySketchFlowAnimation(string sketchFlowAnimation, string owningScreen)
        {

            if (string.IsNullOrEmpty(sketchFlowAnimation) || string.IsNullOrEmpty(owningScreen))
            {
                return;
            }

            if (IsPrototypingRuntimeLoaded)
            {
                object activeNavigationViewModel = _activeNavigationViewModelPropertyInfo.GetValue(_playerContextInstance, null);

                object[] paramArrary = new object[]
                {
                    sketchFlowAnimation,
                    owningScreen
                };

                _playSketchFlowAnimationMethodInfo.Invoke(activeNavigationViewModel, paramArrary);
            }
            else
            {
            }
        }

        #endregion public methods

        #region private methods

        private static void InitializeRuntimeNavigation()
        {
            Type playerContextType = _runtimeAssembly.GetType("Microsoft.Expression.Prototyping.Services.PlayerContext");
            PropertyInfo instancePropertyInfo = playerContextType.GetProperty("Instance");

            _activeNavigationViewModelPropertyInfo = playerContextType.GetProperty("ActiveNavigationViewModel");
            _libraryNamePropertyInfo = playerContextType.GetProperty("LibraryName");
            _playerContextInstance = instancePropertyInfo.GetValue(null, null);

            Type navigationViewModelType = _runtimeAssembly.GetType("Microsoft.Expression.Prototyping.Navigation.NavigationViewModel");
            _canGoBackPropertyInfo = navigationViewModelType.GetProperty("CanGoBack");
            _canGoForwardPropertyInfo = navigationViewModelType.GetProperty("CanGoForward");
            _goBackMethodInfo = navigationViewModelType.GetMethod("GoBack");
            _goForwardMethodInfo = navigationViewModelType.GetMethod("GoForward");
            _navigateToScreenMethodInfo = navigationViewModelType.GetMethod("NavigateToScreen");
            _invokeStateChangeMethodInfo = navigationViewModelType.GetMethod("InvokeStateChange");
            _playSketchFlowAnimationMethodInfo = navigationViewModelType.GetMethod("PlaySketchFlowAnimation");
            _sketchFlowAnimationPlayerPropertyInfo = navigationViewModelType.GetProperty("SketchFlowAnimationPlayer");
        }

        private static Serializer.Data LoadNavigationData(string assemblyName)
        {
            Serializer.Data data = null;
            if (_navigationData.TryGetValue(assemblyName, out data))
            {
                return data;
            }

            Application app = Application.Current;
            string path = string.Format(CultureInfo.InvariantCulture, "/{0};component/Sketch.Flow", assemblyName);
            try
            {
                var info = Application.GetResourceStream(new Uri(path, UriKind.Relative));
                if (info != null)
                {
                    data = Serializer.Deserialize(info.Stream);
                    _navigationData[assemblyName] = data;
                }
            }
            catch (IOException) { }
            catch (InvalidOperationException) { }

            return data ?? new Serializer.Data();
        }

        private static string GetScreenClassName(string screenName)
        {
            Serializer.Data data = null;
            _navigationData.TryGetValue(_libraryName, out data);
            if (data == null || data.Screens == null)
            {
                return null;
            }

            if (!data.Screens.Any(screen => screen.ClassName == screenName))
            {
                screenName = data.Screens.Where(screen => screen.DisplayName == screenName).Select(screen => screen.ClassName).FirstOrDefault();
            }

            return screenName;
        }

        private static void InitalizePlatformNavigation()
        {
            NavigationWindow navigationWindow = Application.Current.MainWindow as NavigationWindow;
            if (navigationWindow != null)
            {
                _navigationService = navigationWindow.NavigationService;
            }
        }

        private static Assembly FindPlatformRuntimeAssembly()
        {
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (assembly.GetName().Name.Equals("Microsoft.Expression.Prototyping.Runtime"))
                {
                    return assembly;
                }
            }
            return null;
        }

        public static void PlatformGoBack()
        {
            if (_navigationService != null && PlatformCanGoBack)
            {
                _navigationService.GoBack();
            }
        }

        public static void PlatformGoForward()
        {
            if (_navigationService != null && PlatformCanGoForward)
            {
                _navigationService.GoForward();
            }
        }

        public static void PlatformGoToScreen(string assemblyName, string screen)
        {
            System.Runtime.Remoting.ObjectHandle handle = Activator.CreateInstance(assemblyName, screen);
            _navigationService.Navigate(handle.Unwrap());
        }

        private static bool PlatformCanGoBack
        {
            get
            {
                if (_navigationService != null)
                {
                    return _navigationService.CanGoBack;
                }
                return false;
            }
        }

        private static bool PlatformCanGoForward
        {
            get
            {
                if (_navigationService != null)
                {
                    return _navigationService.CanGoForward;
                }
                return false;
            }
        }

        #endregion private methods
    }
}
