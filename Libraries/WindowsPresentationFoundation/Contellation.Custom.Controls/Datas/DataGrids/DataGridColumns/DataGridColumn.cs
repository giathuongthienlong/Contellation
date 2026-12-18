using Contellation.Custom.Controls.Datas.DataGrids;
using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;

namespace Contellation.Custom.Controls
{
    public class DataGridBoundColumn : System.Windows.Controls.DataGridBoundColumn, IDataGridColumn
    {
        public string FieldName
        {
            get { return (string)GetValue(FieldNameProperty); }
            set { SetValue(FieldNameProperty, value); }
        }
        /// <summary> FieldName Dependency Property. </summary>
        public static readonly DependencyProperty FieldNameProperty = DependencyProperty.Register(nameof(FieldName),
            typeof(string), typeof(DataGridBoundColumn), new PropertyMetadata(""));

        public bool IsColumnFiltered
        {
            get { return (bool)GetValue(IsColumnFilteredProperty); }
            set { SetValue(IsColumnFilteredProperty, value); }
        }
        /// <summary> IsColumnFiltered Dependency Property. </summary>
        public static readonly DependencyProperty IsColumnFilteredProperty = DependencyProperty.Register(nameof(IsColumnFiltered),
            typeof(bool), typeof(DataGridBoundColumn), new PropertyMetadata(false));

        // ReSharper disable once UnusedAutoPropertyAccessor.Global
        public string TemplateName { get; set; } = null!;

        protected override FrameworkElement GenerateEditingElement(DataGridCell cell, object dataItem) => GenerateElement(cell, dataItem);

        protected override FrameworkElement GenerateElement(DataGridCell cell, object dataItem)
        {
            var content = new ContentControl()
            {
                ContentTemplate = (DataTemplate)cell.FindResource(TemplateName)
            };

            if (Binding != null)
            {
                var binding = new Binding(((Binding)Binding).Path.Path)
                {
                    Source = dataItem,
                    Mode = BindingMode.TwoWay,
                    NotifyOnSourceUpdated = true,
                    NotifyOnTargetUpdated = true,
                    UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged
                };

                content.SetBinding(ContentControl.ContentProperty, binding);
            }

            return content;
        }
    }

    public class DataGridCheckBoxColumn : System.Windows.Controls.DataGridCheckBoxColumn, IDataGridColumn
    {
        public string FieldName
        {
            get { return (string)GetValue(FieldNameProperty); }
            set { SetValue(FieldNameProperty, value); }
        }
        /// <summary> FieldName Dependency Property. </summary>
        public static readonly DependencyProperty FieldNameProperty = DependencyProperty.Register(nameof(FieldName),
            typeof(string), typeof(DataGridCheckBoxColumn), new PropertyMetadata(""));

        public bool IsColumnFiltered
        {
            get { return (bool)GetValue(IsColumnFilteredProperty); }
            set { SetValue(IsColumnFilteredProperty, value); }
        }
        /// <summary> IsColumnFiltered Dependency Property. </summary>
        public static readonly DependencyProperty IsColumnFilteredProperty = DependencyProperty.Register(nameof(IsColumnFiltered),
            typeof(bool), typeof(DataGridCheckBoxColumn), new PropertyMetadata(false));
    }

    public class DataGridComboBoxColumn : System.Windows.Controls.DataGridComboBoxColumn, IDataGridColumn
    {
        public class ItemsSourceMembers
        {
            public string DisplayMember { get; set; } = null!;
            public string SelectedValue { get; set; } = null!;
        }

        public string FieldName
        {
            get { return (string)GetValue(FieldNameProperty); }
            set { SetValue(FieldNameProperty, value); }
        }
        /// <summary> FieldName Dependency Property. </summary>
        public static readonly DependencyProperty FieldNameProperty = DependencyProperty.Register(nameof(FieldName),
            typeof(string), typeof(DataGridComboBoxColumn), new PropertyMetadata(""));

        public bool IsColumnFiltered
        {
            get { return (bool)GetValue(IsColumnFilteredProperty); }
            set { SetValue(IsColumnFilteredProperty, value); }
        }
        /// <summary> IsColumnFiltered Dependency Property. </summary>
        public static readonly DependencyProperty IsColumnFilteredProperty = DependencyProperty.Register(nameof(IsColumnFiltered),
            typeof(bool), typeof(DataGridComboBoxColumn), new PropertyMetadata(false));

        public List<ItemsSourceMembers> ComboBoxItemsSource { get; set; } = null!;

        public bool IsSingle { get; set; }

        /// <summary>
        /// Updates the items source.
        /// </summary>
        public async void UpdateItemsSourceAsync()
        {
            if (ItemsSource == null) return;

            // Marshal the call back to the UI thread
            await Dispatcher.InvokeAsync(() =>
            {
                var itemsSource = ItemsSource;
                var itemsSourceMembers = itemsSource.Cast<object>().Select(x =>
                new ItemsSourceMembers
                {
                    // Sửa (rà soát controls): GetPropertyValue trả null khi thuộc tính null/không tồn tại → ".ToString()" ném NullReferenceException
                    // trong async void (làm sập ứng dụng). Dùng "?." để ra chuỗi rỗng.
                    SelectedValue = x.GetPropertyValue(SelectedValuePath)?.ToString() ?? string.Empty,
                    DisplayMember = x.GetPropertyValue(DisplayMemberPath)?.ToString() ?? string.Empty
                }).ToList();

                ComboBoxItemsSource = itemsSourceMembers;
            });
        }

        protected override void OnSelectedValueBindingChanged(BindingBase oldBinding, BindingBase newBinding)
        {
            base.OnSelectedValueBindingChanged(oldBinding, newBinding);
            UpdateItemsSourceAsync();
        }
    }

    public class DataGridNumericColumn : DataGridTextColumn
    {
        private const bool DebugMode = false;
        // Đổi tên trường private theo quy ước _camelCase (CODING_CONVENTIONS.md): culture, originalValue, regex, stringFormat → _culture, _originalValue, _regex, _stringFormat. Chỉ là private nên không ảnh hưởng API.
        private CultureInfo _culture = null!;
        // Đổi tên (CODING_CONVENTIONS: trường private dùng _camelCase): fieldType → _fieldType. Chỉ đổi tên nội bộ, cập nhật mọi chỗ dùng; API công khai không đổi.
        private Type _fieldType = null!;
        private string _originalValue = null!;
        private Regex _regex = null!;
        private string _stringFormat = null!;

        /// <summary>
        /// Determines if the field type is numeric and sets the appropriate regex pattern.
        /// </summary>
        public void BuildRegex()
        {
            Debug.WriteLineIf(DebugMode, $"BuildRegex : {_fieldType}");
            var nfi = _culture.NumberFormat;

            // ReSharper disable once SwitchStatementHandlesSomeKnownEnumValuesWithDefault
            switch (Type.GetTypeCode(_fieldType))
            {
                // signed integer types
                case TypeCode.Int16:
                case TypeCode.Int32:
                case TypeCode.Int64:
                case TypeCode.SByte:
                    _regex = new Regex($@"^{nfi.NegativeSign}?\d+$");
                    break;

                // unsigned integer types
                case TypeCode.Byte:
                case TypeCode.UInt16:
                case TypeCode.UInt32:
                case TypeCode.UInt64:
                    _regex = new Regex(@"^\d+$");
                    break;

                // floating point types
                case TypeCode.Decimal:
                case TypeCode.Double:
                case TypeCode.Single:
                    var decimalSeparator = _stringFormat.Contains("c") ? Regex.Escape(nfi.CurrencyDecimalSeparator) : Regex.Escape(nfi.NumberDecimalSeparator);
                    _regex = new Regex($@"^{nfi.NegativeSign}?(\d+({decimalSeparator}\d*)?|{decimalSeparator}\d*)?$");
                    break;

                // non-numeric types
                default:
                    Debug.WriteLineIf(DebugMode, "Unsupported fieldType");
                    _regex = new Regex(@"[^\t\r\n]+");
                    break;
            }
        }

        /// <summary>
        /// Cancels the cell edit.
        /// </summary>
        /// <param name="editingElement">The editing element.</param>
        /// <param name="uneditedValue">The unedited value.</param>
        protected override void CancelCellEdit(FrameworkElement editingElement, object uneditedValue)
        {
            Debug.WriteLineIf(DebugMode, $"CancelCellEdit : {uneditedValue}");
            base.CancelCellEdit(editingElement, uneditedValue);
        }

        /// <summary>
        /// Commits the cell edit.
        /// </summary>
        /// <param name="editingElement">The editing element.</param>
        /// <returns>True if the edit was committed successfully, otherwise false.</returns>
        protected override bool CommitCellEdit(FrameworkElement editingElement)
        {
            Debug.WriteLineIf(DebugMode, "CommitCellEdit");
            if (editingElement is TextBox tb)
            {
                if (string.IsNullOrEmpty(tb.Text)) { tb.Text = _originalValue; }
            }

            return base.CommitCellEdit(editingElement);
        }

        /// <summary>
        /// Prepares the cell for editing.
        /// </summary>
        /// <param name="editingElement">The editing element.</param>
        /// <param name="e">The event arguments.</param>
        /// <returns>The original value of the cell.</returns>
        protected override object PrepareCellForEdit(FrameworkElement editingElement, RoutedEventArgs e)
        {
            Debug.WriteLineIf(DebugMode, "PrepareCellForEdit");

            try
            {
                // Determine the column type if not already determined
                if (_fieldType == null)
                {
                    var filterDataGrid = (DataGrid)DataGridOwner;
                    var dataContext = editingElement.DataContext;
                    _culture = filterDataGrid.Translate.Culture;
                    var propertyName = ((Binding)Binding).Path.Path;
                    _stringFormat = string.IsNullOrEmpty(((Binding)Binding).StringFormat) ? string.Empty : ((Binding)Binding).StringFormat.ToLower();

                    var fieldProperty = dataContext.GetType().GetProperty(propertyName);
                    if (fieldProperty != null)
                    {
                        _fieldType = Nullable.GetUnderlyingType(fieldProperty.PropertyType) ?? fieldProperty.PropertyType;
                        BuildRegex();
                    }
                    else
                    {
                        Debug.WriteLineIf(DebugMode, "fieldProperty is null");
                    }
                }

                // Subscribe to keyboard and paste events
                if (editingElement is TextBox edit)
                {
                    _originalValue = edit.Text;
                    edit.PreviewTextInput += OnPreviewTextInput;
                    DataObject.AddPastingHandler(edit, OnPaste);

                    // Create a new binding with the desired StringFormat and culture
                    var newBinding = new Binding(((Binding)Binding).Path.Path)
                    {
                        // removes formatting(symbol) for cell editing(TextBox)
                        // original formatting remains active for display(TextBlock)
                        StringFormat = string.Empty,
                        ConverterCulture = _culture
                    };

                    edit.SetBinding(TextBox.TextProperty, newBinding);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLineIf(DebugMode, $"Exception in PrepareCellForEdit: {ex.Message}");
            }

            return base.PrepareCellForEdit(editingElement, e);
        }

        /// <summary>
        /// Handles the paste event.
        /// </summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The event arguments.</param>
        private void OnPaste(object sender, DataObjectPastingEventArgs e)
        {
            Debug.WriteLineIf(DebugMode, "OnPaste");

            if (e.SourceDataObject.GetData(DataFormats.Text) is string pasteText && sender is TextBox textBox)
            {
                var newText = textBox.Text.Insert(textBox.SelectionStart, pasteText);

                if (!_regex.IsMatch(newText)) { e.CancelCommand(); }
            }
        }

        /// <summary>
        /// Handles the PreviewTextInput event of the TextBox control.
        /// </summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The event arguments.</param>
        private void OnPreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            Debug.WriteLineIf(DebugMode, "OnPreviewTextInput");

            if (sender is TextBox textBox)
            {
                var newText = textBox.Text.Insert(textBox.SelectionStart, e.Text);
                var isNumeric = _regex.IsMatch(newText);

                Debug.WriteLineIf(DebugMode, $"originalValue : {_originalValue,-15}" +
                                             $"originalText : {textBox.Text,-15}" +
                                             $"newText : {newText,-15}" +
                                             $"IsTextNumeric : {isNumeric}");

                e.Handled = !isNumeric;
            }
        }
    }

    public class DataGridTemplateColumn : System.Windows.Controls.DataGridTemplateColumn, IDataGridColumn
    {
        public string FieldName
        {
            get { return (string)GetValue(FieldNameProperty); }
            set { SetValue(FieldNameProperty, value); }
        }
        /// <summary> FieldName Dependency Property. </summary>
        public static readonly DependencyProperty FieldNameProperty = DependencyProperty.Register(nameof(FieldName),
            typeof(string), typeof(DataGridTemplateColumn), new PropertyMetadata(""));

        public bool IsColumnFiltered
        {
            get { return (bool)GetValue(IsColumnFilteredProperty); }
            set { SetValue(IsColumnFilteredProperty, value); }
        }
        /// <summary> IsColumnFiltered Dependency Property. </summary>
        public static readonly DependencyProperty IsColumnFilteredProperty = DependencyProperty.Register(nameof(IsColumnFiltered),
            typeof(bool), typeof(DataGridTemplateColumn), new PropertyMetadata(false));
    }

    public class DataGridTextColumn : System.Windows.Controls.DataGridTextColumn, IDataGridColumn
    {
        public string FieldName
        {
            get { return (string)GetValue(FieldNameProperty); }
            set { SetValue(FieldNameProperty, value); }
        }
        /// <summary> FieldName Dependency Property. </summary>
        public static readonly DependencyProperty FieldNameProperty = DependencyProperty.Register(nameof(FieldName),
            typeof(string), typeof(DataGridTextColumn), new PropertyMetadata(""));

        public bool IsColumnFiltered
        {
            get { return (bool)GetValue(IsColumnFilteredProperty); }
            set { SetValue(IsColumnFilteredProperty, value); }
        }
        /// <summary> IsColumnFiltered Dependency Property. </summary>
        public static readonly DependencyProperty IsColumnFilteredProperty = DependencyProperty.Register(nameof(IsColumnFiltered),
            typeof(bool), typeof(DataGridTextColumn), new PropertyMetadata(false));
    }
}
