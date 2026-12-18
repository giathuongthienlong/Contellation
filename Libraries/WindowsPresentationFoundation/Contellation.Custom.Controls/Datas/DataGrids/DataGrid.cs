using System.Windows;
using System.Reflection;
using System.Collections;
using System.Diagnostics;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Globalization;
using System.ComponentModel;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Collections.Specialized;
using System.Runtime.CompilerServices;
using System.Windows.Controls.Primitives;
using Contellation.Custom.Enums.Control.DataGrid;
using Contellation.Custom.Controls.Datas.DataGrids;
using Contellation.Custom.Controls.Datas.DataGrids.Generic;

namespace Contellation.Custom.Controls
{
    /// <summary>
    /// A DataGrid control that displays data in rows and columns and allows
    /// for the entering and editing of data.
    /// </summary>
    [StyleTypedProperty(Property = nameof(CheckBoxColumnElementStyle), StyleTargetType = typeof(CheckBox))]
    [StyleTypedProperty(Property = nameof(CheckBoxColumnEditingElementStyle), StyleTargetType = typeof(CheckBox))]
    public partial class DataGrid : System.Windows.Controls.DataGrid, INotifyPropertyChanged
    {
        #region Constructors

        /// <summary>
        ///     DataGrid constructor
        /// </summary>
        public DataGrid()
        {
            Debug.WriteLineIf(DebugMode, "DataGrid.Constructor");

            DefaultStyleKey = typeof(DataGrid);

            // initial popup size
            _popUpSize = new Point
            {
                X = (double)TryFindResource("PopupWidth"),
                Y = (double)TryFindResource("PopupHeight")
            };

            CommandBindings.Add(new CommandBinding(ApplyFilter, ApplyFilterCommand, CanApplyFilter)); // Ok
            CommandBindings.Add(new CommandBinding(CancelFilter, CancelFilterCommand));
            CommandBindings.Add(new CommandBinding(ClearSearchBox, ClearSearchBoxClick));
            CommandBindings.Add(new CommandBinding(IsChecked, CheckedAllCommand));
            CommandBindings.Add(new CommandBinding(RemoveAllFilters, RemoveAllFilterCommand, CanRemoveAllFilter));
            CommandBindings.Add(new CommandBinding(RemoveFilter, RemoveFilterCommand, CanRemoveFilter));
            CommandBindings.Add(new CommandBinding(ShowFilter, ShowFilterCommand, CanShowFilter));

            // Phân trang, LoadMore, nhóm (DataGrid.Features.cs)
            InitializeFeatures();

            Loaded += (s, e) => OnLoadFilterDataGrid(this, new DependencyPropertyChangedEventArgs());
        }

        static DataGrid()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(DataGrid), new FrameworkPropertyMetadata(typeof(DataGrid)));
 }

        #endregion Constructors

        #region Command

        public static readonly ICommand ApplyFilter = new RoutedCommand();
        public static readonly ICommand CancelFilter = new RoutedCommand();
        public static readonly ICommand ClearSearchBox = new RoutedCommand();
        public static readonly ICommand IsChecked = new RoutedCommand();
        public static readonly ICommand RemoveAllFilters = new RoutedCommand();
        public static readonly ICommand RemoveFilter = new RoutedCommand();
        public static readonly ICommand ShowFilter = new RoutedCommand();

        #endregion Command

        /// <summary>
        /// Gets or sets the style which is applied to all checkbox column in the DataGrid
        /// </summary>
        public Style? CheckBoxColumnElementStyle
        {
            get { return (Style?)GetValue(CheckBoxColumnElementStyleProperty); }
            set { SetValue(CheckBoxColumnElementStyleProperty, value); }
        }
        /// <summary>
        /// Identifies the <see cref="CheckBoxColumnElementStyle"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty CheckBoxColumnElementStyleProperty = DependencyProperty.Register(nameof(CheckBoxColumnElementStyle),
            typeof(Style), typeof(DataGrid), new FrameworkPropertyMetadata(null));

        /// <summary>
        /// Gets or sets the style for all the column checkboxes in the DataGrid
        /// </summary>
        public Style? CheckBoxColumnEditingElementStyle
        {
            get { return (Style?)GetValue(CheckBoxColumnEditingElementStyleProperty); }
            set { SetValue(CheckBoxColumnEditingElementStyleProperty, value); }
        }
        /// <summary>
        /// Identifies the <see cref="CheckBoxColumnEditingElementStyle"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty CheckBoxColumnEditingElementStyleProperty = DependencyProperty.Register(nameof(CheckBoxColumnEditingElementStyle),
            typeof(Style), typeof(DataGrid), new FrameworkPropertyMetadata(null));

        /// <summary>
        ///     Excluded Fields (AutoGeneratingColumn)
        /// </summary>
        public string ExcludeFields
        {
            get { return (string)GetValue(ExcludeFieldsProperty); }
            set { SetValue(ExcludeFieldsProperty, value); }
        }
        /// <summary>
        ///     Excluded Fields (only AutoGeneratingColumn)
        /// </summary>
        public static readonly DependencyProperty ExcludeFieldsProperty = DependencyProperty.Register(nameof(ExcludeFields),
            typeof(string), typeof(DataGrid), new PropertyMetadata(""));

        /// <summary>
        ///     Excluded Columns (AutoGeneratingColumn)
        /// </summary>
        public string ExcludeColumns
        {
            get { return (string)GetValue(ExcludeColumnsProperty); }
            set { SetValue(ExcludeColumnsProperty, value); }
        }
        /// <summary>
        ///     Excluded Column (only AutoGeneratingColumn)
        /// </summary>
        public static readonly DependencyProperty ExcludeColumnsProperty = DependencyProperty.Register(nameof(ExcludeColumns),
            typeof(string), typeof(DataGrid), new PropertyMetadata(""));

        /// <summary>
        ///     Date format displayed
        /// </summary>
        public string DateFormatString
        {
            get { return (string)GetValue(DateFormatStringProperty); }
            set { SetValue(DateFormatStringProperty, value); }
        }
        /// <summary>
        ///     Date format displayed
        /// </summary>
        public static readonly DependencyProperty DateFormatStringProperty = DependencyProperty.Register(nameof(DateFormatString),
            typeof(string), typeof(DataGrid), new PropertyMetadata("d"));

        /// <summary>
        ///     Language
        /// </summary>
        public TranslateLanguage FilterLanguage
        {
            get { return (TranslateLanguage)GetValue(FilterLanguageProperty); }
            set { SetValue(FilterLanguageProperty, value); }
        }
        /// <summary>
        ///     Language displayed
        /// </summary>
        public static readonly DependencyProperty FilterLanguageProperty = DependencyProperty.Register(nameof(FilterLanguage),
            typeof(TranslateLanguage), typeof(DataGrid), new PropertyMetadata(TranslateLanguage.English));

        /// <summary>
        ///     Show elapsed time in status bar
        /// </summary>
        public bool ShowElapsedTime
        {
            get { return (bool)GetValue(ShowElapsedTimeProperty); }
            set { SetValue(ShowElapsedTimeProperty, value); }
        }
        /// <summary>
        ///     Show elapsed time in status bar
        /// </summary>
        public static readonly DependencyProperty ShowElapsedTimeProperty = DependencyProperty.Register(nameof(ShowElapsedTime),
            typeof(bool), typeof(DataGrid), new PropertyMetadata(false));

        /// <summary>
        ///     Show status bar
        /// </summary>
        public bool ShowStatusBar
        {
            get { return (bool)GetValue(ShowStatusBarProperty); }
            set { SetValue(ShowStatusBarProperty, value); }
        }
        /// <summary>
        ///     Show status bar
        /// </summary>
        public static readonly DependencyProperty ShowStatusBarProperty = DependencyProperty.Register(nameof(ShowStatusBar),
            typeof(bool), typeof(DataGrid), new PropertyMetadata(false));

        /// <summary>
        ///     Show rows count
        /// </summary>
        public bool ShowRowsCount
        {
            get { return (bool)GetValue(ShowRowsCountProperty); }
            set { SetValue(ShowRowsCountProperty, value); }
        }
        /// <summary>
        ///     Show Rows Count
        /// </summary>
        public static readonly DependencyProperty ShowRowsCountProperty = DependencyProperty.Register(nameof(ShowRowsCount),
            typeof(bool), typeof(DataGrid), new PropertyMetadata(false));

        /// <summary>
        ///     Persistent filter
        /// </summary>
        public bool PersistentFilter
        {
            get { return (bool)GetValue(PersistentFilterProperty); }
            set { SetValue(PersistentFilterProperty, value); }
        }
        /// <summary>
        ///     Persistent filter
        /// </summary>
        public static readonly DependencyProperty PersistentFilterProperty = DependencyProperty.Register(nameof(PersistentFilter),
            typeof(bool), typeof(DataGrid), new PropertyMetadata(false));

        /// <summary>
        ///     Filter pop-up background
        /// </summary>
        public Brush FilterPopupBackground
        {
            get { return (Brush)GetValue(FilterPopupBackgroundProperty); }
            set { SetValue(FilterPopupBackgroundProperty, value); }
        }
        /// <summary>
        ///     Filter popup background property.
        ///     Allows the user to set a custom background color for the filter popup. When nothing is set, the default value is background color of host windows.
        /// </summary>
        public static readonly DependencyProperty FilterPopupBackgroundProperty = DependencyProperty.Register(nameof(FilterPopupBackground),
            typeof(Brush), typeof(DataGrid), new PropertyMetadata(null));

        public Type CollectionType { get; private set; } = null!; //Make this public with a private setter so it can be accessed by classes that inherit from filter datagrid.

        /// <summary>
        /// The string begins with the specific character. Used in pop-up search box
        /// </summary>
        public bool StartsWith
        {
            get { return _startsWith; }
            set
            {
                _startsWith = value; OnPropertyChanged();

                // refresh filter
                if (!string.IsNullOrEmpty(_searchText)) ItemCollectionView.Refresh();
            }
        }

        /// <summary>
        /// Elapsed time 
        /// </summary>
        public TimeSpan ElapsedTime
        {
            get { return _elapsed; }
            set { _elapsed = value; OnPropertyChanged(); }
        }

        /// <summary>
        ///     Display items count
        /// </summary>
        public int ItemsSourceCount { get; set; }

        /// <summary>
        ///     Instance of Loc
        /// </summary>
        public Loc Translate { get; set; } = null!;

        /// <summary>
        /// Tree View ItemsSource
        /// </summary>
        public List<FilterItemDate> TreeViewItems
        {
            get { return _treeView ?? new List<FilterItemDate>(); }
            set { _treeView = value; OnPropertyChanged(); }
        }

        /// <summary>
        /// ListBox ItemsSource
        /// </summary>
        public List<FilterItem> ListBoxItems
        {
            get { return _listBoxItems ?? new List<FilterItem>(); }
            set { _listBoxItems = value; OnPropertyChanged(); }
        }

        /// <summary>
        /// Field Type
        /// </summary>
        public Type FieldType
        {
            get { return _fieldType; }
            set { _fieldType = value; OnPropertyChanged(); }
        }


        #region Public Event

        public event PropertyChangedEventHandler? PropertyChanged;

        public event EventHandler? Sorted;

        #endregion Public Event

        #region Private Fields

        private const bool DebugMode = true;

        // Đổi tên (CODING_CONVENTIONS: trường private dùng _camelCase): fileName → _fileName, stopWatchFilter → _stopWatchFilter. Chỉ đổi tên nội bộ, cập nhật mọi chỗ dùng; API công khai không đổi.
        private string _fileName = "persistentFilter.json";
        private Stopwatch _stopWatchFilter = new Stopwatch();
        // Đổi tên trường private theo quy ước _camelCase (CODING_CONVENTIONS.md): columnHeadersPresenter, currentlyFiltering, cursor, searchLength, minHeight, minWidth, sizableContentWidth, excludedFields, excludedColumns, treeView, listBoxItems → _columnHeadersPresenter, _currentlyFiltering, _cursor, _searchLength, _minHeight, _minWidth, _sizableContentWidth, _excludedFields, _excludedColumns, _treeView, _listBoxItems. Chỉ là private nên không ảnh hưởng API.
        private DataGridColumnHeadersPresenter _columnHeadersPresenter = null!;
        private bool _currentlyFiltering;
        // Đổi tên (CODING_CONVENTIONS: trường private dùng _camelCase): search → _search, button → _button. Chỉ đổi tên nội bộ, cập nhật mọi chỗ dùng; API công khai không đổi.
        private bool _search;
        private Button _button = null!;

        private Cursor _cursor = null!;
        private int _searchLength;
        private double _minHeight;
        private double _minWidth;
        // Đổi tên (CODING_CONVENTIONS: trường private dùng _camelCase): sizableContentHeight → _sizableContentHeight. Chỉ đổi tên nội bộ, cập nhật mọi chỗ dùng; API công khai không đổi.
        private double _sizableContentHeight;
        private double _sizableContentWidth;
        // Đổi tên (CODING_CONVENTIONS: trường private dùng _camelCase): sizableContentGrid → _sizableContentGrid. Chỉ đổi tên nội bộ, cập nhật mọi chỗ dùng; API công khai không đổi.
        private Grid _sizableContentGrid = null!;

        private List<string> _excludedFields = null!;
        private List<string> _excludedColumns = null!;
        private List<FilterItemDate> _treeView = null!;
        private List<FilterItem> _listBoxItems = null!;

        // Đổi tên (CODING_CONVENTIONS: trường private dùng _camelCase): popUpSize → _popUpSize, popup → _popup, fieldName → _fieldName, lastFilter → _lastFilter, searchText → _searchText, searchTextBox → _searchTextBox, thumb → _thumb, elapsed → _elapsed, fieldType → _fieldType, startsWith → _startsWith, criteria → _criteria. Chỉ đổi tên nội bộ, cập nhật mọi chỗ dùng; API công khai không đổi.
        private Point _popUpSize;
        private Popup _popup = null!;

        private string _fieldName = null!;
        private string _lastFilter = null!;
        private string _searchText = null!;
        private TextBox _searchTextBox = null!;
        private Thumb _thumb = null!;

        private TimeSpan _elapsed;
        private Type _fieldType = null!;

        private bool _startsWith;

        private readonly Dictionary<string, Predicate<object>> _criteria = new Dictionary<string, Predicate<object>>();

        #endregion Private Fields


        #region Private Properties

        private FilterCommon CurrentFilter { get; set; }
        private ICollectionView CollectionViewSource { get; set; }
        private ICollectionView ItemCollectionView { get; set; }
        private List<FilterCommon> GlobalFilterList { get; } = new List<FilterCommon>();

        /// <summary>
        /// Popup filtered items (ListBox/TreeView)
        /// </summary>
        private IEnumerable<FilterItem> PopupViewItems =>
            ItemCollectionView?.OfType<FilterItem>().Where(c => c.Level != 0) ?? new List<FilterItem>();

        /// <summary>
        /// Popup source collection (ListBox/TreeView)
        /// </summary>
        private IEnumerable<FilterItem> SourcePopupViewItems =>
            ItemCollectionView?.SourceCollection.OfType<FilterItem>().Where(c => c.Level != 0) ??
            new List<FilterItem>();

        #endregion Private Properties

        #region Protected Methods

        // CALL ORDER :
        // Constructor
        // OnInitialized
        // OnItemsSourceChanged
        // OnLoaded

        /// <summary>
        ///     Initialize datagrid
        /// </summary>
        /// <param name="e"></param>
        protected override void OnInitialized(EventArgs e)
        {
            Debug.WriteLineIf(DebugMode, $"OnInitialized :{Name}");

            Columns.CollectionChanged += ColumnsOnCollectionChanged;
            UpdateColumnElementStyles();

            base.OnInitialized(e);

            try
            {
                // FilterLanguage : default : 0 (english)
                Translate = new Loc { Language = FilterLanguage };

                // fill excluded Fields list with values
                if (AutoGenerateColumns)
                {
                    _excludedFields = ExcludeFields.Split(',').Select(p => p.Trim()).ToList();
                    _excludedColumns = ExcludeColumns.Split(',').Select(p => p.Trim()).ToList();
                }
                // generating custom columns
                else if (CollectionType != null) GeneratingCustomsColumn();

                // sorting event
                Sorted += OnSorted;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"OnInitialized : {ex.Message}");
                throw;
            }
        }

        /// <summary>
        ///     Auto generated column, set templateHeader
        /// </summary>
        /// <param name="e"></param>
        protected override void OnAutoGeneratingColumn(DataGridAutoGeneratingColumnEventArgs e)
        {
            Debug.WriteLineIf(DebugMode, $"OnAutoGeneratingColumn : {e.PropertyName}");

            base.OnAutoGeneratingColumn(e);

            try
            {
                // ignore excluded columns
                if (_excludedColumns.Any(
                        x => string.Equals(x, e.PropertyName, StringComparison.CurrentCultureIgnoreCase)))
                {
                    e.Cancel = true;
                    return;
                }

                // enable column sorting when user specified
                e.Column.CanUserSort = CanUserSortColumns;

                // return if the field is excluded
                if (_excludedFields.Any(c =>
                        string.Equals(c, e.PropertyName, StringComparison.CurrentCultureIgnoreCase))) return;

                // template
                var template = (DataTemplate)TryFindResource("DataGridHeaderTemplate");

                // get type
                _fieldType = Nullable.GetUnderlyingType(e.PropertyType) ?? e.PropertyType;

                // get type code
                var typeCode = Type.GetTypeCode(_fieldType);

                if (_fieldType.IsEnum)
                {
                    var column = new DataGridComboBoxColumn
                    {
                        ItemsSource = ((System.Windows.Controls.DataGridComboBoxColumn)e.Column).ItemsSource,
                        SelectedItemBinding = new Binding(e.PropertyName),
                        FieldName = e.PropertyName,
                        Header = e.Column.Header,
                        HeaderTemplate = template,
                        IsSingle = false, // eNum is not a unique value (unique identifier)
                        IsColumnFiltered = true
                    };

                    e.Column = column;
                }
                else if (typeCode == TypeCode.Boolean)
                {
                    var column = new DataGridCheckBoxColumn
                    {
                        Binding = new Binding(e.PropertyName) { ConverterCulture = Translate.Culture },
                        FieldName = e.PropertyName,
                        Header = e.Column.Header,
                        HeaderTemplate = template,
                        IsColumnFiltered = true
                    };

                    e.Column = column;
                }
                // TypeCode of numeric type, between 5 and 15
                else if ((int)typeCode > 4 && (int)typeCode < 16)
                {
                    var column = new DataGridNumericColumn()
                    {
                        Binding = new Binding(e.PropertyName) { ConverterCulture = Translate.Culture },
                        FieldName = e.PropertyName,
                        Header = e.Column.Header,
                        HeaderTemplate = template,
                        IsColumnFiltered = true
                    };

                    e.Column = column;
                }
                else
                {
                    var column = new DataGridTextColumn
                    {
                        Binding = new Binding(e.PropertyName) { ConverterCulture = Translate.Culture },
                        FieldName = e.PropertyName,
                        Header = e.Column.Header,
                        IsColumnFiltered = true
                    };

                    // apply the format string provided
                    if (typeCode == TypeCode.DateTime && !string.IsNullOrEmpty(DateFormatString))
                        column.Binding.StringFormat = DateFormatString;

                    // if the type does not belong to the "System" namespace, disable sorting
                    if (!_fieldType.IsSystemType())
                    {
                        column.CanUserSort = false;

                        // if the type is a nested object (class), disable cell editing
                        column.IsReadOnly = _fieldType.IsClass;
                    }
                    else
                    {
                        column.HeaderTemplate = template;
                    }

                    e.Column = column;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"OnAutoGeneratingColumn : {ex.Message}");
                throw;
            }
        }

        /// <summary>
        ///     The source of the Data grid items has been changed (refresh or on loading)
        /// </summary>
        /// <param name="oldValue"></param>
        /// <param name="newValue"></param>
        protected override void OnItemsSourceChanged(IEnumerable oldValue, IEnumerable newValue)
        {
            Debug.WriteLineIf(DebugMode, $"\nOnItemsSourceChanged Auto : {AutoGenerateColumns}");

            base.OnItemsSourceChanged(oldValue, newValue);

            try
            {
                // remove previous event : Contribution mcboothy
                if (oldValue is INotifyCollectionChanged collectionChanged)
                    collectionChanged.CollectionChanged -= ItemSourceCollectionChanged;

                if (newValue == null)
                {
                    RemoveFilters();

                    // remove custom HeaderTemplate
                    foreach (var col in Columns)
                    {
                        col.HeaderTemplate = null;
                    }
                    return;
                }

                if (oldValue != null)
                {
                    RemoveFilters();

                    // free previous resource
                    CollectionViewSource = System.Windows.Data.CollectionViewSource.GetDefaultView(new object());

                    // scroll to top on reload collection
                    // Ghi rõ System.Windows.Controls.ScrollViewer: từ khi có lớp Contellation.Custom.Controls.ScrollViewer (cuộn quán tính), tên ngắn 'ScrollViewer' trong namespace này trỏ sang lớp mới → ép kiểu ScrollViewer gốc của template sẽ ra null / sai kiểu interface.
                    var scrollViewer = GetTemplateChild("DG_ScrollViewer") as System.Windows.Controls.ScrollViewer;
                    scrollViewer?.ScrollToTop();
                }

                // add new event : Contribution mcboothy
                if (newValue is INotifyCollectionChanged changed)
                    changed.CollectionChanged += ItemSourceCollectionChanged;

                CollectionViewSource = System.Windows.Data.CollectionViewSource.GetDefaultView(ItemsSource);

                // set Filter, contribution : STEFAN HEIMEL
                if (CollectionViewSource.CanFilter) CollectionViewSource.Filter = Filter;

                ItemsSourceCount = Items.Count;
                ElapsedTime = new TimeSpan(0, 0, 0);

                OnPropertyChanged(nameof(ItemsSourceCount));
                OnPropertyChanged(nameof(GlobalFilterList));

                // Calculate row header width
                if (ShowRowsCount)
                {
                    var txt = new TextBlock
                    {
                        Text = ItemsSourceCount.ToString(),
                        FontSize = FontSize,
                        FontFamily = FontFamily,
                        Padding = new Thickness(0, 0, 4, 0),
                        Margin = new Thickness(2.0)
                    };
                    txt.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                    RowHeaderWidth = Math.Max(Math.Ceiling(txt.DesiredSize.Width),
                        RowHeaderWidth >= 0 ? RowHeaderWidth : 0);
                }
                else
                {
                    // default value, if this value is set to 0, the row header is not displayed
                    // and the exception occurs when the value is set to < 0
                    RowHeaderWidth = 6;
                }

                // get collection type
                // contribution : APFLKUACHA
                CollectionType = ItemsSource is ICollectionView collectionView
                    ? collectionView.SourceCollection?.GetType().GenericTypeArguments.FirstOrDefault()
                    : ItemsSource?.GetType().GenericTypeArguments.FirstOrDefault();

                // set name of persistent filter json file
                // the name of the file is defined by the "Name" property of the FilterDatGrid, otherwise
                // the name of the source collection type is used
                if (CollectionType != null)
                    _fileName = !string.IsNullOrEmpty(Name) ? $"{Name}.json" : $"{CollectionType?.Name}.json";

                // generating custom columns
                // Will allow both autogenerated columns and columns added through xaml.
                // Includes checking for column.IsAutoGenerated in GeneratingCustomsColumn()
                if (CollectionType != null) GeneratingCustomsColumn();

                // phân trang / nhóm / LoadMore (DataGrid.Features.cs)
                OnItemsSourceChangedForFeatures();

                // re-evalutate the command's CanExecute.
                // when "IsReadOnly" is set to "False", "CanRemoveAllFilter" is not re-evaluated,
                // the "Remove All Filters" icon remains active
                CommandManager.InvalidateRequerySuggested();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"OnItemsSourceChanged : {ex.Message}");
                throw;
            }
        }

        /// <summary>
        ///     Set the cursor to "Cursors.Wait" during a long sorting operation
        ///     https://stackoverflow.com/questions/8416961/how-can-i-be-notified-if-a-datagrid-column-is-sorted-and-not-sorting
        /// </summary>
        /// <param name="eventArgs"></param>
        protected override void OnSorting(DataGridSortingEventArgs eventArgs)
        {
            if (_currentlyFiltering || (_popup?.IsOpen ?? false)) return;

            Mouse.OverrideCursor = Cursors.Wait;
            base.OnSorting(eventArgs);
            InvalidatePaging(false);
            Sorted?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>
        ///     Adding Rows count
        /// </summary>
        /// <param name="e"></param>
        protected override void OnLoadingRow(DataGridRowEventArgs e)
        {
            if (ShowRowsCount)
                e.Row.Header = (RowNumberOffset + e.Row.GetIndex() + 1).ToString();
        }

        #endregion Protected Methods

        #region Public Methods

        /// <summary>
        /// Access by the Host application to the method of loading active filters
        /// </summary>
        public void LoadPreset()
        {
            _ = DeSerialize();   // Sửa (quét quy ước): gọi không chờ (fire-and-forget) có chủ ý, ghi "_ =" để rõ ý và bỏ cảnh báo CS4014.
        }

        /// <summary>
        /// Access by the Host application to the method of saving active filters
        /// </summary>
        public void SavePreset()
        {
            _ = Serialize();   // Sửa (quét quy ước): gọi không chờ (fire-and-forget) có chủ ý, ghi "_ =" để rõ ý và bỏ cảnh báo CS4014.
        }

        /// <summary>
        ///     Remove All Filters
        /// </summary>
        public void RemoveFilters()
        {
            Debug.WriteLineIf(DebugMode, "RemoveFilters");

            ElapsedTime = new TimeSpan(0, 0, 0);

            try
            {
                foreach (var filterButton in GlobalFilterList.Select(filter => filter.FilterButton))
                {
                    FilterState.SetIsFiltered(filterButton, false);
                }

                // reset current filter
                CurrentFilter = null;
                _criteria.Clear();
                GlobalFilterList.Clear();
                CollectionViewSource?.Refresh();
                OnColumnFilterChanged();

                // empty json file
                if (PersistentFilter) SavePreset();
            }
            catch (Exception ex)
            {
                Debug.WriteLineIf(DebugMode, $"RemoveFilters error : {ex.Message}");
                throw;
            }
        }

        #endregion Public Methods

        #region Private Methods

        /// <summary>
        ///    Event handler for the "Loaded" event of the "FrameworkContentElement" class.
        /// </summary>
        /// <param name="filterDataGrid"></param>
        /// <param name="e"></param>
        private void OnLoadFilterDataGrid(DataGrid filterDataGrid, DependencyPropertyChangedEventArgs e)
        {
            Debug.WriteLineIf(DebugMode, $"\tOnLoadFilterDataGrid {filterDataGrid?.Name}");

            base.OnApplyTemplate();

            if (filterDataGrid == null) return;

            // Xoá (pt56u): biến hostingWindow = Window.GetWindow(this) chỉ dùng làm fallback màu nền bên dưới, nay không cần nữa.

            // set the background color of the filter popup
            // chỉ gán khi ứng dụng chưa đặt (trước đây luôn ghi đè giá trị người dùng bằng màu trắng)
            if (FilterPopupBackground == null)
            {
                // Đổi (pt56u - bảng màu chuẩn): trước đây chụp một lần TryFindResource("PopupBackground") (fallback trắng cứng) nên đổi
                // Light/Dark/màu tuỳ biến lúc chạy không cập nhật popup lọc. Nay gắn tham chiếu động tới khoá chuẩn C_PopupBackgroundBrush.
                SetResourceReference(FilterPopupBackgroundProperty, Contellation.Custom.Themes.ColorKeys.BrushKey(Contellation.Custom.Themes.ColorKeys.PopupBackground));
            }

            if (filterDataGrid.PersistentFilter) { filterDataGrid.LoadPreset(); }
        }

        /// <summary>
        ///     Restore filters from json file
        ///     contribution : ericvdberge
        /// </summary>
        /// <param name="filterPreset">all the saved filters from a DataGrid</param>
        private void OnFilterPresetChanged(List<FilterCommon> filterPreset)
        {
            Debug.WriteLineIf(DebugMode, "OnFilterPresetChanged");

            if (filterPreset == null || filterPreset.Count == 0) return;

            // Set cursor to wait
            Mouse.OverrideCursor = Cursors.Wait;

            // Remove all existing filters
            if (GlobalFilterList.Count > 0)
                RemoveFilters();

            // Reset previous elapsed time
            ElapsedTime = new TimeSpan(0, 0, 0);
            _stopWatchFilter = Stopwatch.StartNew();

            try
            {
                foreach (var preset in filterPreset)
                {
                    // Get columns that match the preset field name and are filterable
                    var columns = Columns
                        .Where(c =>
                            (c is DataGridTextColumn dtx && dtx.IsColumnFiltered && dtx.FieldName == preset.FieldName)
                            || (c is DataGridTemplateColumn dtp && dtp.IsColumnFiltered && dtp.FieldName == preset.FieldName)
                            || (c is DataGridCheckBoxColumn dck && dck.IsColumnFiltered && dck.FieldName == preset.FieldName)
                            || (c is DataGridNumericColumn dnm && dnm.IsColumnFiltered && dnm.FieldName == preset.FieldName)
                            || (c is DataGridComboBoxColumn cmb && cmb.IsColumnFiltered && cmb.FieldName == preset.FieldName))
                        .ToList();

                    foreach (var col in columns)
                    {
                        // Get distinct values from the ItemsSource for the current column
                        var sourceObjectList = preset.FieldType == typeof(DateTime)
                            ? Items.Cast<object>()
                                .Select(x => (object)((DateTime?)x.GetPropertyValue(preset.FieldName))?.Date)
                                .Distinct()
                                .ToList()
                            : Items.Cast<object>()
                                .Select(x => x.GetPropertyValue(preset.FieldName))
                                .Distinct()
                                .ToList();

                        // Convert previously filtered items to the correct type
                        preset.PreviouslyFilteredItems = preset.PreviouslyFilteredItems
                            .Select(o => ConvertToType(o, preset.FieldType))
                            .ToHashSet();

                        // Get the items that are always present in the source collection
                        preset.FilteredItems = sourceObjectList
                            .Where(c => preset.PreviouslyFilteredItems.Contains(c))
                            .ToList();

                        // if no items are filtered, continue to the next column
                        if (preset.FilteredItems.Count == 0)
                            continue;

                        preset.Translate = Translate;

                        var filterButton = VisualTreeHelpers.GetHeader(col, this)
                            ?.FindVisualChild<Button>("FilterButton");

                        preset.FilterButton = filterButton;

                        FilterState.SetIsFiltered(filterButton, true);

                        preset.AddFilter(_criteria);

                        // Add current filter to GlobalFilterList
                        if (GlobalFilterList.All(f => f.FieldName != preset.FieldName))
                            GlobalFilterList.Add(preset);

                        // Set the current field name as the last filter name
                        _lastFilter = preset.FieldName;
                    }
                }

                // Remove all predefined filters when there is no match with the source collection
                if (filterPreset.Count == 0)
                    RemoveFilters();

                // Save json file
                SavePreset();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"OnFilterPresetChanged : {ex.Message}");
                throw;
            }
            finally
            {
                // Apply filter
                CollectionViewSource.Refresh();
                OnColumnFilterChanged();

                _stopWatchFilter.Stop();

                // Show elapsed time in UI
                ElapsedTime = _stopWatchFilter.Elapsed;

                // Reset cursor
                _ = ResetCursor();   // Sửa (quét quy ước): gọi không chờ (fire-and-forget) có chủ ý, ghi "_ =" để rõ ý và bỏ cảnh báo CS4014.

                Debug.WriteLineIf(DebugMode, $"OnFilterPresetChanged Elapsed time : {ElapsedTime:mm\\:ss\\.ff}");
            }
        }

        /// <summary>
        /// Convert an object to the specified type.
        /// </summary>
        /// <param name="value">The object to convert.</param>
        /// <param name="type">The target type.</param>
        /// <returns>The converted object.</returns>
        private object ConvertToType(object value, Type type)
        {
            try
            {
                if (type == typeof(DateTime))
                {
                    return DateTime.TryParse(value?.ToString(), out var dateTime) ? (object)dateTime : (object)(DateTime?)null;
                }
                if (type.IsEnum)
                {
                    return Enum.Parse(type, value.ToString());
                }
                return Convert.ChangeType(value, type);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"ConvertToType error: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Serialize filters list
        /// </summary>
        // Sửa (quét quy ước): CODING_CONVENTIONS không cho "async void" ngoài event handler (lỗi sẽ làm sập ứng dụng); hàm private này không phải handler nên đổi sang async Task.
        private async Task Serialize()
        {
            await Task.Run(() =>
            {
                var result = JsonConvert.Serialize(_fileName, GlobalFilterList);
                Debug.WriteLineIf(DebugMode, $"Serialize : {result}");
            });
        }

        /// <summary>
        /// Deserialize json file
        /// </summary>
        // Sửa (quét quy ước): CODING_CONVENTIONS không cho "async void" ngoài event handler (lỗi sẽ làm sập ứng dụng); hàm private này không phải handler nên đổi sang async Task.
        private async Task DeSerialize()
        {
            await Task.Run(() =>
            {
                var result = JsonConvert.Deserialize<List<FilterCommon>>(_fileName);

                if (result == null) return;
                Dispatcher.BeginInvoke((Action)(() => { OnFilterPresetChanged(result); }),
                    DispatcherPriority.Normal);

                Debug.WriteLineIf(DebugMode, $"DeSerialize : {result.Count}");
            });
        }

        /// <summary>
        /// Builds a tree structure from a collection of filter items.
        /// </summary>
        /// <param name="dates">The collection of filter items.</param>
        /// <returns>A list of FilterItemDate representing the tree structure.</returns>
        private async Task<List<FilterItemDate>> BuildTreeAsync(IEnumerable<FilterItem> dates)
        {
            var tree = new List<FilterItemDate>
            {
                new FilterItemDate
                {
                    Label = Translate.All, Level = 0, Initialize = true, FieldType = _fieldType
                }
            };

            if (dates == null) return tree;

            try
            {
                var dateTimes = dates.Where(x => x.Level > 0).ToList();

                var years = dateTimes.GroupBy(
                    x => ((DateTime)x.Content).Year,
                    (key, group) => new FilterItemDate
                    {
                        Level = 1,
                        Content = key,
                        Label = key.ToString(Translate.Culture),
                        Initialize = true,
                        FieldType = _fieldType,
                        Children = group.GroupBy(
                            x => ((DateTime)x.Content).Month,
                            (monthKey, monthGroup) => new FilterItemDate
                            {
                                Level = 2,
                                Content = monthKey,
                                Label = new DateTime(key, monthKey, 1).ToString("MMMM", Translate.Culture),
                                Initialize = true,
                                FieldType = _fieldType,
                                Children = monthGroup.Select(x => new FilterItemDate
                                {
                                    Level = 3,
                                    Content = ((DateTime)x.Content).Day,
                                    Label = ((DateTime)x.Content).ToString("dd", Translate.Culture),
                                    Initialize = true,
                                    FieldType = _fieldType,
                                    Item = x
                                }).ToList()
                            }).ToList()
                    }).ToList();

                foreach (var year in years)
                {
                    foreach (var month in year.Children)
                    {
                        month.Parent = year;
                        foreach (var day in month.Children)
                        {
                            day.Parent = month;
                            // set the state of the "IsChecked" property based on the items already filtered (unchecked)
                            if (!day.Item.IsChecked)
                            {
                                // call the SetIsChecked method of the FilterItemDate class
                                day.IsChecked = false;
                                // reset with new state (isChanged == false)
                                day.Initialize = day.IsChecked;
                            }
                        }
                        // reset with new state
                        month.Initialize = month.IsChecked;
                    }
                    // reset with new state
                    year.Initialize = year.IsChecked;
                }

                tree.AddRange(years);

                if (dates.Any(x => x.Level == -1))
                {
                    var emptyItem = dates.First(x => x.Level == -1);
                    tree.Add(new FilterItemDate
                    {
                        Label = Translate.Empty,
                        Content = null,
                        Level = -1,
                        FieldType = _fieldType,
                        Initialize = emptyItem.IsChecked,
                        Item = emptyItem,
                        Children = new List<FilterItemDate>()
                    });
                }

                tree.First().Tree = tree;
                return await Task.FromResult(tree);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"FilterCommon.BuildTree : {ex.Message}");
                throw;
            }
        }

        /// <summary>
        ///     Handle Mousedown, contribution : WORDIBOI
        /// </summary>
        private readonly MouseButtonEventHandler _onMousedown = (_, eArgs) => { eArgs.Handled = true; };

        /// <summary>
        ///     Generate custom columns that can be filtered
        /// </summary>
        private void GeneratingCustomsColumn()
        {
            Debug.WriteLineIf(DebugMode, "GeneratingCustomColumn");

            try
            {

                PropertyInfo fieldProperty = null;

                // ReSharper disable MergeIntoPattern

                // NOTE: Combined linq and foreach to prevent iterating over the columns multiple times.
                // set header template
                foreach (var dataGridColumn in Columns)
                {
                    // Skipping autogenered columns. See note in OnItemsSourceChanged()
                    if (dataGridColumn.IsAutoGenerated)
                        continue;

                    // Cast as interface to check commmon column properties.
                    var col = dataGridColumn as IDataGridColumn;

                    if (col == null || !col.IsColumnFiltered)
                        continue;

                    if (dataGridColumn.HeaderTemplate != null)
                    {
                        // Debug.WriteLineIf(DebugMode, "\tReset filter Button");

                        // reset filter Button
                        var buttonFilter = VisualTreeHelpers.GetHeader(dataGridColumn, this)
                            ?.FindVisualChild<Button>("FilterButton");

                        if (buttonFilter != null) FilterState.SetIsFiltered(buttonFilter, false);

                        // update the "ComboBoxItemsSource" custom property of "DataGridComboBoxColumn"
                        // this collection may change when loading a new source collection of the DataGrid.
                        if (col is DataGridComboBoxColumn comboBoxColumn) // Change to cast so that inherting column types can be used.
                        {
                            if (comboBoxColumn.IsSingle)
                            {
                                comboBoxColumn.UpdateItemsSourceAsync();
                            }
                        }
                    }
                    else
                    {
                        // Debug.WriteLineIf(DebugMode, "\tGenerate Columns");

                        _fieldType = null;
                        var template = (DataTemplate)TryFindResource("DataGridHeaderTemplate");

                        // Convert to switch, only one case should ever get used, so checking for each type should be uneessary.
                        // Change to cast so inherited column typs can be used.
                        switch (col)
                        {
                            case DataGridTemplateColumn templateColumn:

                                // DataGridTemplateColumn has no culture property
                                if (string.IsNullOrEmpty(templateColumn.FieldName))
                                    throw new ArgumentException("Value of \"FieldName\" property cannot be null.",
                                        nameof(DataGridTemplateColumn));

                                // template
                                templateColumn.HeaderTemplate = template;
                                break;

                            // Should check for both is textColumn and is NumericColumn to insure the correct case is used.
                            case DataGridTextColumn textColumn when col is DataGridNumericColumn numericColumn:
                                numericColumn.FieldName = ((Binding)numericColumn.Binding).Path.Path;

                                // template
                                numericColumn.HeaderTemplate = template;

                                // culture
                                if (((Binding)numericColumn.Binding).ConverterCulture == null)
                                    ((Binding)numericColumn.Binding).ConverterCulture = Translate.Culture;
                                break;

                            case DataGridTextColumn textColumn:

                                textColumn.FieldName = ((Binding)textColumn.Binding).Path.Path;

                                // template
                                textColumn.HeaderTemplate = template;

                                fieldProperty = CollectionType.GetProperty(((Binding)textColumn.Binding).Path.Path);

                                // get type or underlying type if nullable
                                if (fieldProperty != null)
                                {
                                    _fieldType = Nullable.GetUnderlyingType(fieldProperty.PropertyType) ?? fieldProperty.PropertyType;
                                }

                                // apply DateFormatString when StringFormat for column is not provided or empty
                                if (_fieldType == typeof(DateTime) && !string.IsNullOrEmpty(DateFormatString))
                                {
                                    if (string.IsNullOrEmpty(textColumn.Binding.StringFormat)) textColumn.Binding.StringFormat = DateFormatString;
                                }

                                FieldType = _fieldType;

                                // culture
                                if (((Binding)textColumn.Binding).ConverterCulture == null)
                                {
                                    ((Binding)textColumn.Binding).ConverterCulture = Translate.Culture;
                                }
                                break;

                            case DataGridCheckBoxColumn checkBoxColumn:
                                checkBoxColumn.FieldName = ((Binding)checkBoxColumn.Binding).Path.Path;

                                // template
                                checkBoxColumn.HeaderTemplate = template;

                                // culture
                                if (((Binding)checkBoxColumn.Binding).ConverterCulture == null)
                                    ((Binding)checkBoxColumn.Binding).ConverterCulture = Translate.Culture;
                                break;

                            case DataGridComboBoxColumn comboBoxColumn:

                                if (comboBoxColumn.ItemsSource == null)
                                    continue;

                                var binding = (Binding)comboBoxColumn.SelectedValueBinding ??
                                              (Binding)comboBoxColumn.SelectedItemBinding;

                                // check if binding is missing
                                if (binding != null)
                                {
                                    comboBoxColumn.FieldName = binding.Path.Path;

                                    // template
                                    comboBoxColumn.HeaderTemplate = template;

                                    fieldProperty = CollectionType.GetPropertyInfo(comboBoxColumn.FieldName);

                                    // get type or underlying type if nullable
                                    if (fieldProperty != null)
                                        _fieldType = Nullable.GetUnderlyingType(fieldProperty.PropertyType) ??
                                                    fieldProperty.PropertyType;

                                    // check if it is a unique id type and not nested object
                                    comboBoxColumn.IsSingle = _fieldType.IsSystemType();

                                    // culture
                                    if (binding.ConverterCulture == null)
                                        binding.ConverterCulture = Translate.Culture;
                                }
                                else
                                {
                                    throw new ArgumentException(
                                        "Value of \"SelectedValueBinding\" property or \"SelectedItemBinding\" cannot be null.",
                                        nameof(DataGridComboBoxColumn));
                                }
                                break;

                            case DataGridBoundColumn boundColumn://Is this case neccisary? A DataGridBoundColumn cannot be added in xaml.
                                {
                                    boundColumn.FieldName = ((Binding)boundColumn.Binding).Path.Path;
                                    // template
                                    boundColumn.HeaderTemplate = template;

                                    fieldProperty =
                                        CollectionType.GetProperty(((Binding)boundColumn.Binding).Path.Path);

                                    // get type or underlying type if nullable
                                    if (fieldProperty != null)
                                        _fieldType = Nullable.GetUnderlyingType(fieldProperty.PropertyType) ??
                                                    fieldProperty.PropertyType;

                                    // apply DateFormatString when StringFormat for column is not provided or empty
                                    if (_fieldType == typeof(DateTime) && !string.IsNullOrEmpty(DateFormatString))
                                        if (string.IsNullOrEmpty(boundColumn.Binding.StringFormat))
                                            boundColumn.Binding.StringFormat = DateFormatString;

                                    FieldType = _fieldType;

                                    // culture
                                    if (((Binding)boundColumn.Binding).ConverterCulture == null)
                                        ((Binding)boundColumn.Binding).ConverterCulture = Translate.Culture;
                                    break;
                                }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"GeneratingCustomColumn : {ex.Message}");
                throw;
            }
        }

        /// <summary>
        ///     Reset the cursor at the end of the sort
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void OnSorted(object? sender, EventArgs e)
        {
            _ = ResetCursor();   // Sửa (quét quy ước): gọi không chờ (fire-and-forget) có chủ ý, ghi "_ =" để rõ ý và bỏ cảnh báo CS4014.
        }

        /// <summary>
        ///     Reset cursor
        /// </summary>
        // Sửa (quét quy ước): CODING_CONVENTIONS không cho "async void" ngoài event handler (lỗi sẽ làm sập ứng dụng); hàm private này không phải handler nên đổi sang async Task.
        private async Task ResetCursor()
        {
            // reset cursor
            // Cast Action : compatibility Net4.8
            await Dispatcher.BeginInvoke((Action)(() => { Mouse.OverrideCursor = null; }),
                DispatcherPriority.ContextIdle);
        }

        /// <summary>
        ///     Can Apply filter (popup Ok button)
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void CanApplyFilter(object sender, CanExecuteRoutedEventArgs e)
        {
            // CanExecute only when the popup is open
            if ((_popup?.IsOpen ?? false) == false)
            {
                e.CanExecute = false;
            }
            else
            {
                if (_search)
                    e.CanExecute = PopupViewItems.Any(f => f?.IsChecked == true);
                else
                    e.CanExecute = PopupViewItems.Any(f => f.IsChanged) &&
                                   PopupViewItems.Any(f => f?.IsChecked == true);
            }
        }

        /// <summary>
        ///     Cancel button, close popup
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void CancelFilterCommand(object sender, ExecutedRoutedEventArgs e)
        {
            if (_popup == null) return;
            _popup.IsOpen = false; // raise EventArgs PopupClosed
        }

        /// <summary>
        /// Can remove all filter when GlobalFilterList.Count > 0
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void CanRemoveAllFilter(object sender, CanExecuteRoutedEventArgs e)
        {
            e.CanExecute = GlobalFilterList.Count > 0;
        }

        /// <summary>
        ///     Can remove filter when current column (CurrentFilter) filtered
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void CanRemoveFilter(object sender, CanExecuteRoutedEventArgs e)
        {
            e.CanExecute = CurrentFilter?.IsFiltered ?? false;
        }

        /// <summary>
        ///     Can show filter
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void CanShowFilter(object sender, CanExecuteRoutedEventArgs e)
        {
            e.CanExecute = CollectionViewSource?.CanFilter == true && (!_popup?.IsOpen ?? true) && !_currentlyFiltering;
        }

        /// <summary>
        ///     Check/uncheck all item when the action is (select all)
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void CheckedAllCommand(object sender, ExecutedRoutedEventArgs e)
        {
            var item = (FilterItem)e.Parameter;

            // only when the item[0] (select all) is checked or unchecked
            if (ItemCollectionView == null) return;

            if (item.Level == 0)
            {
                foreach (var obj in PopupViewItems.Where(f => f.IsChecked != item.IsChecked))
                {
                    obj.IsChecked = item.IsChecked;
                }
            }
            // check if first item select all checkbox (in case of bool?, first item is Unchecked)
            else if (ListBoxItems[0].Level == 0)
            {
                // update select all item status
                ListBoxItems[0].IsChecked = PopupViewItems.All(i => i.IsChecked);
            }
        }

        /// <summary>
        ///     Clear Search Box text
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="routedEventArgs"></param>
        private void ClearSearchBoxClick(object sender, RoutedEventArgs routedEventArgs)
        {
            _search = false;
            _searchTextBox.Text = string.Empty; // raises TextChangedEventArgs
        }

        /// <summary>
        ///     Aggregate list of predicate as filter
        /// </summary>
        /// <param name="o"></param>
        /// <returns></returns>
        private bool Filter(object o)
        {
            return PassesPage(o) && _criteria.Values
                .Aggregate(true, (prevValue, predicate) => prevValue && predicate(o));
        }

        /// <summary>
        ///     OnPropertyChange
        /// </summary>
        /// <param name="propertyName"></param>
        private void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        /// <summary>
        ///     On Resize Thumb Drag Completed
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void OnResizeThumbDragCompleted(object sender, DragCompletedEventArgs e)
        {
            Cursor = _cursor;
        }

        /// <summary>
        ///     Get delta on drag thumb
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void OnResizeThumbDragDelta(object sender, DragDeltaEventArgs e)
        {
            // initialize the first Actual size Width/Height
            if (_sizableContentHeight <= 0)
            {
                _sizableContentHeight = _sizableContentGrid.ActualHeight;
                _sizableContentWidth = _sizableContentGrid.ActualWidth;
            }

            var yAdjust = _sizableContentGrid.Height + e.VerticalChange;
            var xAdjust = _sizableContentGrid.Width + e.HorizontalChange;

            //make sure not to resize to negative width or height
            xAdjust = _sizableContentGrid.ActualWidth + xAdjust > _minWidth ? xAdjust : _minWidth;
            yAdjust = _sizableContentGrid.ActualHeight + yAdjust > _minHeight ? yAdjust : _minHeight;

            xAdjust = xAdjust < _minWidth ? _minWidth : xAdjust;
            yAdjust = yAdjust < _minHeight ? _minHeight : yAdjust;

            // set size of grid
            _sizableContentGrid.Width = xAdjust;
            _sizableContentGrid.Height = yAdjust;
        }

        /// <summary>
        ///     On Resize Thumb DragStarted
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void OnResizeThumbDragStarted(object sender, DragStartedEventArgs e)
        {
            _cursor = Cursor;
            Cursor = Cursors.SizeNWSE;
        }

        /// <summary>
        ///     Reset the size of popup to original size
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void PopupClosed(object? sender, EventArgs e)
        {
            Debug.WriteLineIf(DebugMode, "PopupClosed");

            var pop = (Popup)sender;

            // free the resources if the popup is closed without filtering
            if (!_currentlyFiltering)
            {
                CurrentFilter = null;
                ItemCollectionView = System.Windows.Data.CollectionViewSource.GetDefaultView(new object());
                _ = ResetCursor();   // Sửa (quét quy ước): gọi không chờ (fire-and-forget) có chủ ý, ghi "_ =" để rõ ý và bỏ cảnh báo CS4014.
            }

            // free the resources, unsubscribe from event and re-enable columnHeadersPresenter
            pop.Closed -= PopupClosed;
            pop.MouseDown -= _onMousedown;
            _searchTextBox.TextChanged -= SearchTextBoxOnTextChanged;
            _thumb.DragCompleted -= OnResizeThumbDragCompleted;
            _thumb.DragDelta -= OnResizeThumbDragDelta;
            _thumb.DragStarted -= OnResizeThumbDragStarted;

            _sizableContentGrid.Width = _sizableContentWidth;
            _sizableContentGrid.Height = _sizableContentHeight;
            Cursor = _cursor;

            // once the popup is closed, this is no longer necessary
            ListBoxItems = new List<FilterItem>();
            TreeViewItems = new List<FilterItemDate>();

            // re-enable columnHeadersPresenter
            if (_columnHeadersPresenter != null)
                _columnHeadersPresenter.IsEnabled = true;
        }

        /// <summary>
        ///     Remove All Filter Command
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void RemoveAllFilterCommand(object sender, ExecutedRoutedEventArgs e)
        {
            RemoveFilters();
        }

        /// <summary>
        ///     Remove current filter
        /// </summary>
        private void RemoveCurrentFilter()
        {
            Debug.WriteLineIf(DebugMode, "RemoveCurrentFilter");

            if (CurrentFilter == null) return;

            _popup.IsOpen = false; // raise PopupClosed event

            // reset button icon
            FilterState.SetIsFiltered(CurrentFilter.FilterButton, false);

            ElapsedTime = new TimeSpan(0, 0, 0);
            _stopWatchFilter = Stopwatch.StartNew();

            Mouse.OverrideCursor = Cursors.Wait;

            if (CurrentFilter.IsFiltered && _criteria.Remove(CurrentFilter.FieldName))
                CollectionViewSource.Refresh();
                OnColumnFilterChanged();

            if (GlobalFilterList.Contains(CurrentFilter))
                GlobalFilterList.Remove(CurrentFilter);

            // set the last filter applied
            _lastFilter = GlobalFilterList.LastOrDefault()?.FieldName;

            CurrentFilter = null;
            _ = ResetCursor();   // Sửa (quét quy ước): gọi không chờ (fire-and-forget) có chủ ý, ghi "_ =" để rõ ý và bỏ cảnh báo CS4014.

            if (PersistentFilter)
                SavePreset();

            _stopWatchFilter.Stop();
            ElapsedTime = _stopWatchFilter.Elapsed;
        }

        /// <summary>
        ///     Remove Current Filter Command
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void RemoveFilterCommand(object sender, ExecutedRoutedEventArgs e)
        {
            RemoveCurrentFilter();
        }

        /// <summary>
        ///     Apply the filter to the items in the popup List/Treeview
        /// </summary>
        /// <param name="obj"></param>
        /// <returns></returns>
        private bool SearchFilter(object obj)
        {
            var item = (FilterItem)obj;
            if (string.IsNullOrEmpty(_searchText) || item == null || item.Level == 0) return true;

            var content = Convert.ToString(item.Content, Translate.Culture);

            // Contains
            if (!StartsWith)
                return Translate.Culture.CompareInfo.IndexOf(content ?? string.Empty, _searchText,
                    CompareOptions.OrdinalIgnoreCase) >= 0;

            // StartsWith preserve RangeOverflow
            if (_searchLength > item.ContentLength) return false;

            return Translate.Culture.CompareInfo.IndexOf(content ?? string.Empty, _searchText, 0, _searchLength,
                CompareOptions.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>
        ///     Search TextBox Text Changed
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private async void SearchTextBoxOnTextChanged(object sender, TextChangedEventArgs e)
        {
            e.Handled = true;
            var textBox = (TextBox)sender;

            // fix TextChanged event fires twice I did not find another solution
            if (textBox == null || textBox.Text == _searchText || ItemCollectionView == null) return;

            _searchText = textBox.Text;

            _searchLength = _searchText.Length;

            _search = !string.IsNullOrEmpty(_searchText);

            // apply filter (call the SearchFilter method)
            ItemCollectionView.Refresh();

            if (CurrentFilter.FieldType != typeof(DateTime) || _treeView == null) return;

            // rebuild treeView
            if (string.IsNullOrEmpty(_searchText))
            {
                // populate the tree with items from the source list
                TreeViewItems = await BuildTreeAsync(SourcePopupViewItems);
            }
            else
            {
                // searchText is not empty
                // populate the tree only with items found by the search
                var items = PopupViewItems.Where(i => i.IsChecked).ToList();

                // if at least one element is not null, fill the tree, otherwise the tree contains only the element (select all).
                TreeViewItems = await BuildTreeAsync(items.Any() ? items : null);
            }
        }

        /// <summary>
        ///     Open a pop-up window, Click on the header button
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private async void ShowFilterCommand(object sender, ExecutedRoutedEventArgs e)
        {
            Debug.WriteLineIf(DebugMode, "\r\nShowFilterCommand");

            // reset previous elapsed time
            ElapsedTime = new TimeSpan(0, 0, 0);
            _stopWatchFilter = Stopwatch.StartNew();

            // clear search text (!important)
            _searchText = string.Empty;
            _search = false;

            try
            {
                // filter button
                _button = (Button)e.OriginalSource;

                if (!FilteredSourceItems().Any() || _button == null) return;

                // contribution : OTTOSSON
                // for the moment this functionality is not tested, I do not know if it can cause unexpected effects
                _ = CommitEdit(DataGridEditingUnit.Row, true);

                // navigate up to the current header and get column type
                var header = VisualTreeHelpers.FindAncestor<DataGridColumnHeader>(_button);
                var headerColumn = header.Column;

                // then down to the current popup
                _popup = VisualTreeHelpers.FindChild<Popup>(header, "FilterPopup");
                _columnHeadersPresenter = VisualTreeHelpers.FindAncestor<DataGridColumnHeadersPresenter>(header);

                if (_popup == null || _columnHeadersPresenter == null) return;

                // disable columnHeadersPresenter while popup is open
                if (_columnHeadersPresenter != null)
                    _columnHeadersPresenter.IsEnabled = false;

                // popup handle event
                _popup.Closed += PopupClosed;

                // disable popup background click-through, contribution : WORDIBOI
                _popup.MouseDown += _onMousedown;

                // resizable grid
                _sizableContentGrid = VisualTreeHelpers.FindChild<Grid>(_popup.Child, "SizableContentGrid");

                // search textbox
                _searchTextBox = VisualTreeHelpers.FindChild<TextBox>(_popup.Child, "SearchBox");
                _searchTextBox.Text = string.Empty;
                _searchTextBox.TextChanged += SearchTextBoxOnTextChanged;
                _searchTextBox.Focusable = true;

                // thumb resize grip
                _thumb = VisualTreeHelpers.FindChild<Thumb>(_sizableContentGrid, "PopupThumb");

                // minimum size of Grid
                _sizableContentHeight = 0;
                _sizableContentWidth = 0;

                _sizableContentGrid.Height = _popUpSize.Y;
                _sizableContentGrid.MinHeight = _popUpSize.Y;

                _minHeight = _sizableContentGrid.MinHeight;
                _minWidth = _sizableContentGrid.MinWidth;

                // thumb handle event
                _thumb.DragCompleted += OnResizeThumbDragCompleted;
                _thumb.DragDelta += OnResizeThumbDragDelta;
                _thumb.DragStarted += OnResizeThumbDragStarted;

                List<FilterItem> filterItemList = null;

                // get field name from binding Path
                // ReSharper disable once ConvertIfStatementToSwitchStatement
                if (headerColumn is IDataGridColumn col)//Use new interface to set fieldName
                    _fieldName = col.FieldName;

                // invalid fieldName
                if (string.IsNullOrEmpty(_fieldName)) return;

                DataGridComboBoxColumn comboxColumn = null;
                if (headerColumn is DataGridComboBoxColumn comboBoxColumn)
                    comboxColumn = comboBoxColumn;
                // see Extensions helper for GetPropertyInfo
                var fieldProperty = CollectionType.GetPropertyInfo(_fieldName);

                // get type or underlying type if nullable
                if (fieldProperty != null)
                    FieldType = Nullable.GetUnderlyingType(fieldProperty.PropertyType) ?? fieldProperty.PropertyType;

                // If no filter, add filter to GlobalFilterList list
                CurrentFilter = GlobalFilterList.FirstOrDefault(f => f.FieldName == _fieldName) ??
                    new FilterCommon
                    {
                        FieldName = _fieldName,
                        FieldType = _fieldType,
                        Translate = Translate,
                        FilterButton = _button
                    };

                // set cursor
                Mouse.OverrideCursor = Cursors.Wait;

                // contribution : STEFAN HEIMEL
                await Dispatcher.InvokeAsync(() =>
                {
                    // list for all items values, filtered and unfiltered (previous filtered items)
                    List<object> sourceObjectList;

                    // remove NewItemPlaceholder added by DataGrid when user can add row
                    // !System.Windows.Data.CollectionView.NewItemPlaceholder.Equals(x): Explicitly excludes the new entry row.
                    // Testing on DataGridRow is an additional safety feature, but the most important thing is to exclude the NewItemPlaceholder.

                    // get the list of raw values of the current column
                    if (_fieldType == typeof(DateTime))
                    {
                        // possible distinct values because time part is removed
                        sourceObjectList = FilteredSourceItems()
                            .Where(x => !(x is DataGridRow) && !CollectionView.NewItemPlaceholder.Equals(x))
                            .Select(x => (object)((DateTime?)x.GetPropertyValue(_fieldName))?.Date)
                            .Distinct()
                            .ToList();
                    }
                    else
                    {
                        sourceObjectList = FilteredSourceItems()
                            .Where(x => !(x is DataGridRow) && !CollectionView.NewItemPlaceholder.Equals(x))
                            .Select(x => x.GetPropertyValue(_fieldName))
                            .Distinct()
                            .ToList();
                    }

                    // adds the previous filtered items to the list of new items (CurrentFilter.PreviouslyFilteredItems)
                    if (_lastFilter == CurrentFilter.FieldName)
                    {
                        sourceObjectList.AddRange(CurrentFilter?.PreviouslyFilteredItems ?? new HashSet<object>());
                    }

                    // empty item flag
                    // if they exist, remove all null or empty string values from the list.
                    // content == null and content == "" are two different things but both labeled as (blank)
                    var emptyItem = sourceObjectList.RemoveAll(v => v == null || v.Equals(string.Empty)) > 0;

                    // TODO : AggregateException when user can add row

                    // sorting is a very slow operation, using ParallelQuery
                    sourceObjectList = sourceObjectList.AsParallel().OrderBy(x => x).ToList();

                    if (_fieldType == typeof(bool))
                    {
                        filterItemList = new List<FilterItem>(sourceObjectList.Count + 1);
                    }
                    else
                    {
                        // add the first element (select all) at the top of list
                        filterItemList = new List<FilterItem>(sourceObjectList.Count + 2)
                        {
                            // contribution : damonpkuml
                            new FilterItem { Label = Translate.All, IsChecked = CurrentFilter?.PreviouslyFilteredItems.Count==0, Level = 0 }
                        };
                    }

                    // add all items (not null) to the filterItemList,
                    // the list of dates is calculated by BuildTree from this list
                    filterItemList.AddRange(sourceObjectList.Select(item => new FilterItem
                    {
                        Content = item,
                        ContentLength = item?.ToString().Length ?? 0,
                        FieldType = _fieldType,
                        Label = GetLabel(item, _fieldType),
                        Level = 1,
                        Initialize = CurrentFilter.PreviouslyFilteredItems?.Contains(item) == false
                    }));

                    // add a empty item(if exist) at the bottom of the list
                    if (emptyItem)
                    {
                        sourceObjectList.Insert(sourceObjectList.Count, null);

                        filterItemList.Add(new FilterItem
                        {
                            FieldType = _fieldType,
                            Content = null,
                            Label = _fieldType == typeof(bool) ? Translate.Indeterminate : Translate.Empty,
                            Level = -1,
                            Initialize = CurrentFilter?.PreviouslyFilteredItems?.Contains(null) == false
                        });
                    }

                    string GetLabel(object o, Type type)
                    {
                        // retrieve the label of the list previously reconstituted from "ItemsSource" of the combobox
                        if (comboxColumn?.IsSingle == true)
                        {
                            return comboxColumn.ComboBoxItemsSource
                                ?.FirstOrDefault(x => x.SelectedValue == o.ToString())?.DisplayMember;
                        }

                        // label of other columns
                        return type != typeof(bool) ? o.ToString()
                            // translates boolean value label
                            : o != null && (bool)o ? Translate.IsTrue : Translate.IsFalse;
                    }
                }); // Dispatcher

                // ItemsSource (ListBow/TreeView)
                if (_fieldType == typeof(DateTime))
                {
                    TreeViewItems = await BuildTreeAsync(filterItemList);
                }
                else
                {
                    ListBoxItems = filterItemList;
                }

                // Set ICollectionView for filtering in the pop-up window
                ItemCollectionView = System.Windows.Data.CollectionViewSource.GetDefaultView(filterItemList);

                // set filter in popup
                if (ItemCollectionView.CanFilter) ItemCollectionView.Filter = SearchFilter;

                // set the placement and offset of the PopUp in relation to the header and the main window of the application
                // i.e (placement : bottom left or bottom right)
                PopupPlacement(_sizableContentGrid, header);

                _popup.UpdateLayout();

                // open popup
                _popup.IsOpen = true;

                // set focus on searchTextBox
                _searchTextBox.Focus();
                Keyboard.Focus(_searchTextBox);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"ShowFilterCommand error : {ex.Message}");
                throw;
            }
            finally
            {
                // reset cursor
                _ = ResetCursor();   // Sửa (quét quy ước): gọi không chờ (fire-and-forget) có chủ ý, ghi "_ =" để rõ ý và bỏ cảnh báo CS4014.

                _stopWatchFilter.Stop();

                // show open popup elapsed time in UI
                ElapsedTime = _stopWatchFilter.Elapsed;

                Debug.WriteLineIf(DebugMode,
                    $"ShowFilterCommand Elapsed time : {ElapsedTime:mm\\:ss\\.ff}");
            }
        }

        /// <summary>
        ///     Click OK Button when Popup is Open, apply filter
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private async void ApplyFilterCommand(object sender, ExecutedRoutedEventArgs e)
        {
            Debug.WriteLineIf(DebugMode, "\r\nApplyFilterCommand");

            _stopWatchFilter.Start();

            _currentlyFiltering = true;
            _popup.IsOpen = false; // raise PopupClosed event

            // set cursor wait
            Mouse.OverrideCursor = Cursors.Wait;

            try
            {
                await Task.Run(() =>
                {
                    var previousFiltered = CurrentFilter.PreviouslyFilteredItems;
                    var blankIsChanged = new FilterItem();

                    if (_search)
                    {
                        // in the search, the item (blank) is always unchecked
                        blankIsChanged.IsChecked = false;
                        blankIsChanged.IsChanged = !previousFiltered.Any(c => c != null && c.Equals(string.Empty));

                        // result of the research
                        var searchResult = PopupViewItems.Where(c => c.IsChecked).ToList();

                        // unchecked : all items except searchResult
                        var uncheckedItems = SourcePopupViewItems.Except(searchResult).ToList();
                        uncheckedItems.AddRange(searchResult.Where(c => c.IsChecked == false));

                        previousFiltered.ExceptWith(searchResult.Select(c => c.Content));
                        previousFiltered.UnionWith(uncheckedItems.Select(c => c.Content));
                    }
                    else
                    {
                        // changed popup items
                        var changedItems = PopupViewItems.Where(c => c.IsChanged).ToList();

                        var checkedItems = changedItems.Where(c => c.IsChecked);
                        var uncheckedItems = changedItems.Where(c => !c.IsChecked).ToList();

                        // previous item except unchecked items checked again
                        previousFiltered.ExceptWith(checkedItems.Select(c => c.Content));
                        previousFiltered.UnionWith(uncheckedItems.Select(c => c.Content));

                        blankIsChanged.IsChecked = changedItems.Any(c => c.Level == -1 && c.IsChecked);
                        blankIsChanged.IsChanged = changedItems.Any(c => c.Level == -1);
                    }

                    if (blankIsChanged.IsChanged && CurrentFilter.FieldType == typeof(string))
                    {
                        // two values: null and string.empty

                        // at this step, the null value is already added previously by the
                        // ShowFilterCommand method

                        switch (blankIsChanged.IsChecked)
                        {
                            // if (blank) item is unchecked, add string.Empty.
                            case false:
                                previousFiltered.Add(string.Empty);
                                break;

                            // if (blank) item is rechecked, remove string.Empty.
                            case true when previousFiltered.Any(c => c?.ToString() == string.Empty):
                                previousFiltered.RemoveWhere(item => item?.ToString() == string.Empty);
                                break;
                        }
                    }

                    // add a filter if it is not already added previously
                    if (!CurrentFilter.IsFiltered) CurrentFilter.AddFilter(_criteria);

                    // add current filter to GlobalFilterList
                    if (GlobalFilterList.All(f => f.FieldName != CurrentFilter.FieldName))
                        GlobalFilterList.Add(CurrentFilter);

                    // set the current field name as the last filter name
                    _lastFilter = CurrentFilter.FieldName;
                });

                // apply filter
                CollectionViewSource.Refresh();
                OnColumnFilterChanged();

                // set button icon (filtered or not)
                FilterState.SetIsFiltered(CurrentFilter.FilterButton, CurrentFilter?.IsFiltered ?? false);

                // remove the current filter if there is no items to filter
                if (CurrentFilter != null && !CurrentFilter.PreviouslyFilteredItems.Any())
                {
                    RemoveCurrentFilter();
                }
                else if (PersistentFilter) // call serialize (if persistent filter)
                {
                    _ = Serialize();   // Sửa (quét quy ước): gọi không chờ (fire-and-forget) có chủ ý, ghi "_ =" để rõ ý và bỏ cảnh báo CS4014.
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"ApplyFilterCommand error : {ex.Message}");
                throw;
            }
            finally
            {
                /* 
                 * Tài nguyên miễn phí (việc hủy đăng ký sự kiện và kích hoạt lại "columnHeadersPresenter" được thực hiện trong phương thức PopupClosed) 
                 */

                _currentlyFiltering = false;
                CurrentFilter = null;
                ItemCollectionView = System.Windows.Data.CollectionViewSource.GetDefaultView(new object());
                _ = ResetCursor();   // Sửa (quét quy ước): gọi không chờ (fire-and-forget) có chủ ý, ghi "_ =" để rõ ý và bỏ cảnh báo CS4014.

                _stopWatchFilter.Stop();
                ElapsedTime = _stopWatchFilter.Elapsed;

                Debug.WriteLineIf(DebugMode, $@"ApplyFilterCommand Elapsed time : {ElapsedTime:mm\:ss\.ff}");
            }
        }

        /// <summary>
        ///     PopUp placement and offset
        /// </summary>
        /// <param name="grid"></param>
        /// <param name="header"></param>
        private void PopupPlacement(FrameworkElement grid, FrameworkElement header)
        {
            try
            {
                _popup.PlacementTarget = header;
                _popup.HorizontalOffset = 0d;
                _popup.VerticalOffset = -1d;
                _popup.Placement = PlacementMode.Bottom;

                // get the host window of the datagrid, contribution : STEFAN HEIMEL
                var hostingWindow = Window.GetWindow(this);

                if (hostingWindow == null) { return; }

                const double border = 1d;

                // get the ContentPresenter from the hostingWindow
                var contentPresenter = VisualTreeHelpers.FindChild<ContentPresenter>(hostingWindow);

                var hostSize = new Point
                {
                    X = contentPresenter.ActualWidth,
                    Y = contentPresenter.ActualHeight
                };

                // get the X, Y position of the header
                var headerContentOrigin = header.TransformToVisual(contentPresenter).Transform(new Point(0, 0));
                var headerDataGridOrigin = header.TransformToVisual(this).Transform(new Point(0, 0));

                var headerSize = new Point { X = header.ActualWidth, Y = header.ActualHeight };
                var offset = _popUpSize.X - headerSize.X + border;

                // the popup must stay in the DataGrid, move it to the left of the header, because it overflows on the right.
                if (headerDataGridOrigin.X + headerSize.X > _popUpSize.X) { _popup.HorizontalOffset -= offset; }

                // delta for max size popup
                var delta = new Point
                {
                    X = hostSize.X - (headerContentOrigin.X + headerSize.X),
                    Y = hostSize.Y - (headerContentOrigin.Y + headerSize.Y + _popUpSize.Y)
                };

                // max size
                grid.MaxWidth = MaxSize(_popUpSize.X + delta.X - border);
                grid.MaxHeight = MaxSize(_popUpSize.Y + delta.Y - border);

                // remove offset
                // contributing to the fix : VASHBALDEUS
                if (_popup.HorizontalOffset == 0) { grid.MaxWidth = MaxSize(Math.Abs(grid.MaxWidth - offset)); }

                if (!(delta.Y <= 0d)) { return; }

                // the height of popup is too large, reduce it, because it overflows down.
                grid.MaxHeight = MaxSize(_popUpSize.Y - Math.Abs(delta.Y) - border);
                grid.Height = grid.MaxHeight;

                // contributing to the fix : VASHBALDEUS
                grid.MinHeight = grid.MaxHeight == 0 ? grid.MinHeight : grid.MaxHeight;

                // greater than or equal to 0.0
                double MaxSize(double size)
                {
                    return size >= 0.0d ? size : 0.0d;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"PopupPlacement error : {ex.Message}");
                throw;
            }
        }

        /// <summary>
        ///     Renumber all rows when ItemsSource uses ObservableCollection
        ///     which implements INotifyCollectionChanged
        ///     Contribution : mcboothy
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void ItemSourceCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            Debug.WriteLineIf(DebugMode, "ItemSourceCollectionChanged");

            ItemsSourceCount = Items.Count;
            OnPropertyChanged(nameof(ItemsSourceCount));

            // phân trang client tính lại; LoadMore kiểm tra lại khi dữ liệu mới về
            InvalidatePaging(false);
            ScheduleLoadMoreCheck();

            // Renumber all rows
            RenumberRows();
        }

        #endregion Private Methods


        private void ColumnsOnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            UpdateColumnElementStyles();
        }

        private void UpdateColumnElementStyles()
        {
            foreach (DataGridColumn singleColumn in Columns)
            {
                UpdateSingleColumn(singleColumn);
            }
        }

        private void UpdateSingleColumn(DataGridColumn dataGridColumn)
        {
            if (dataGridColumn is DataGridCheckBoxColumn checkBoxColumn)
            {
                if (checkBoxColumn.ReadLocalValue(DataGridCheckBoxColumn.ElementStyleProperty) == DependencyProperty.UnsetValue)
                {
                    _ = BindingOperations.SetBinding(checkBoxColumn, DataGridCheckBoxColumn.ElementStyleProperty,
                        new Binding
                        {
                            Path = new PropertyPath(CheckBoxColumnElementStyleProperty),
                            Source = this
                        });
                }

                if (checkBoxColumn.ReadLocalValue(DataGridCheckBoxColumn.EditingElementStyleProperty) == DependencyProperty.UnsetValue)
                {
                    _ = BindingOperations.SetBinding(checkBoxColumn, DataGridCheckBoxColumn.EditingElementStyleProperty,
                        new Binding
                        {
                            Path = new PropertyPath(CheckBoxColumnEditingElementStyleProperty),
                            Source = this
                        });
                }
            }
        }
    }
}
