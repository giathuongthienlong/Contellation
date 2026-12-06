using Contellation.Custom.Enums.Control.Placements;
using System.Collections;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Contellation.Custom.Controls
{
    public class Element : DependencyObject
    {
        #region
        public string? Placeholder
        {
            get => (string?)GetValue(PlaceholderProperty);
            set => SetValue(PlaceholderProperty, value);
        }
        public static readonly DependencyProperty PlaceholderProperty = 
            DependencyProperty.RegisterAttached(nameof(Placeholder),
            typeof(string), typeof(Element), 
            new FrameworkPropertyMetadata(default(string), FrameworkPropertyMetadataOptions.Inherits));

        /// <summary>
        /// Placeholder Enabled
        /// </summary>
        public string? PlaceholderEnabled
        {
            get => (string?)GetValue(PlaceholderEnabledProperty);
            set => SetValue(PlaceholderEnabledProperty, value);
        }
        public static readonly DependencyProperty PlaceholderEnabledProperty = DependencyProperty.RegisterAttached(nameof(PlaceholderEnabled),
            typeof(bool), typeof(Element), new PropertyMetadata(false));

        #endregion

        /// <summary> Icon Placement </summary>
        public string? IconPlacement
        {
            get => (string?)GetValue(IconPlacementProperty);
            set => SetValue(IconPlacementProperty, value);
        }
        public static readonly DependencyProperty IconPlacementProperty = DependencyProperty.RegisterAttached("IconPlacement",
            typeof(HorizontalPlacement), typeof(Element), new FrameworkPropertyMetadata(HorizontalPlacement.Left));

        /// <summary> Icon </summary>
        public static readonly DependencyProperty IconProperty = DependencyProperty.RegisterAttached("Icon",
            typeof(string), typeof(Element), new PropertyMetadata(null));
        public static void SetIcon(DependencyObject element, string value) => element.SetValue(IconProperty, value);
        public static string GetIcon(DependencyObject element) => (string)element.GetValue(IconProperty);

        /// <summary> FontFamily FontAwesomes for Icon <see cref="FontFamily"/>. </summary>
        public static readonly DependencyProperty FontFamilyIconProperty = DependencyProperty.RegisterAttached("FontFamilyIcon",
            typeof(FontFamily), typeof(Element), new PropertyMetadata(null));
        public static void SetFontFamilyIcon(DependencyObject element, FontFamily value) => element.SetValue(FontFamilyIconProperty, value);
        public static FontFamily GetFontFamilyIcon(DependencyObject element) => (FontFamily)element.GetValue(FontFamilyIconProperty);

        public static readonly DependencyProperty IsReadOnlyProperty = DependencyProperty.RegisterAttached("IsReadOnly",
            typeof(bool), typeof(Element), new PropertyMetadata(false));

        public static void SetIsReadOnly(DependencyObject element, bool value) => element.SetValue(IsReadOnlyProperty, value);

        public static bool GetIsReadOnly(DependencyObject element) => (bool)element.GetValue(IsReadOnlyProperty);

        public static readonly DependencyProperty SelectedItemsProperty = DependencyProperty.RegisterAttached("SelectedItems",
            typeof(IList), typeof(Element), new FrameworkPropertyMetadata(null, OnSelectedItemsChanged));

        public static IList GetSelectedItems(DependencyObject obj)
            => (IList)obj.GetValue(SelectedItemsProperty);

        public static void SetSelectedItems(DependencyObject obj, IList value)
            => obj.SetValue(SelectedItemsProperty, value);

        private static void OnSelectedItemsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is DataGrid dataGrid)
            {
                dataGrid.SelectionChanged -= DataGrid_SelectionChanged;

                if (e.NewValue != null)
                {
                    dataGrid.SelectionChanged += DataGrid_SelectionChanged;
                    dataGrid.SelectedItems.Clear();

                    if (e.NewValue is IList list)
                    {
                        foreach (var item in list)
                            dataGrid.SelectedItems.Add(item);
                    }
                }
            }
        }

        private static void DataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (sender is DataGrid dataGrid)
            {
                var selectedItems = GetSelectedItems(dataGrid);
                if (selectedItems == null) return;

                // Đồng bộ từ DataGrid sang ViewModel
                foreach (var item in e.RemovedItems)
                    if (selectedItems.Contains(item))
                        selectedItems.Remove(item);

                foreach (var item in e.AddedItems)
                    if (!selectedItems.Contains(item))
                        selectedItems.Add(item);
            }
        }

        public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.RegisterAttached(nameof(CornerRadius),
            typeof(CornerRadius), typeof(Element), new FrameworkPropertyMetadata(default(CornerRadius), FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

        public static void SetCornerRadius(DependencyObject element, CornerRadius value) => element.SetValue(CornerRadiusProperty, value);
        public static CornerRadius GetCornerRadius(DependencyObject element) => (CornerRadius)element.GetValue(CornerRadiusProperty);

    }
}
