using Contellation.Custom.Interactivities.Layouts;
using System.Windows.Controls;

namespace Contellation.Custom.Controls
{
    // Thuộc tính đính kèm cho Panel: gắn FluidMoveBehavior (các phần tử con trượt mượt khi thêm/bớt) — dùng bởi host của Toast.
    public class PanelElement
    {
        public static readonly DependencyProperty FluidMoveBehaviorProperty = DependencyProperty.RegisterAttached(
            "FluidMoveBehavior", typeof(FluidMoveBehavior), typeof(PanelElement), new PropertyMetadata(default(FluidMoveBehavior), OnFluidMoveBehaviorChanged));

        private static void OnFluidMoveBehaviorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is Panel panel)
            {
                var collection = Interactivities.Interaction.GetBehaviors(panel);
                var oldBehavior = GetTempFluidMoveBehavior(panel);
                // Sửa: lần gán đầu tiên oldBehavior = null → BehaviorCollection.ItemRemoved(null) ném NullReferenceException.
                if (oldBehavior != null)
                {
                    collection.ItemRemoved(oldBehavior);
                }
                // Đổi SetCurrentValue(UnsetValue) → ClearValue: cùng ý nghĩa nhưng rõ ràng, không phụ thuộc cách WPF xử lý UnsetValue.
                panel.ClearValue(TempFluidMoveBehaviorProperty);

                if (e.NewValue is FluidMoveBehavior behavior)
                {
                    collection.ItemAdded(behavior);
                    SetTempFluidMoveBehavior(panel, behavior);
                }
            }
        }

        public static void SetFluidMoveBehavior(DependencyObject element, FluidMoveBehavior value)
            => element.SetValue(FluidMoveBehaviorProperty, value);

        // Đổi kiểu trả về sang nullable: mặc định chưa gán là null (tránh cảnh báo nullable khi kiểm tra).
        public static FluidMoveBehavior? GetFluidMoveBehavior(DependencyObject element)
            => (FluidMoveBehavior?)element.GetValue(FluidMoveBehaviorProperty);

        private static readonly DependencyProperty TempFluidMoveBehaviorProperty = DependencyProperty.RegisterAttached(
            "TempFluidMoveBehavior", typeof(FluidMoveBehavior), typeof(PanelElement), new PropertyMetadata(default(FluidMoveBehavior)));

        private static void SetTempFluidMoveBehavior(DependencyObject element, FluidMoveBehavior value)
            => element.SetValue(TempFluidMoveBehaviorProperty, value);

        private static FluidMoveBehavior? GetTempFluidMoveBehavior(DependencyObject element)
            => (FluidMoveBehavior?)element.GetValue(TempFluidMoveBehaviorProperty);
    }
}
