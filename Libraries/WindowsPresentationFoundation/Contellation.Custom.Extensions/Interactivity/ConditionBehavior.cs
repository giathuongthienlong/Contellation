using Contellation.Custom.Events.Interactivity;
using Contellation.Custom.Interactivities;
using Contellation.Custom.Interfaces;

namespace Contellation.Custom.Extensions.Interactivity
{
    [ContentProperty(nameof(Condition))]
    public class ConditionBehavior : Behavior<Interactivities.TriggerBase>
    {
        public In_Condition Condition
        {
            get { return (In_Condition)this.GetValue(ConditionProperty); }
            set { this.SetValue(ConditionProperty, value); }
        }
        public static readonly DependencyProperty ConditionProperty = DependencyProperty.Register(nameof(Condition), typeof(In_Condition), typeof(ConditionBehavior), new System.Windows.PropertyMetadata(null));


        public ConditionBehavior() { }

        protected override void OnAttached()
        {
            base.OnAttached();
            this.AssociatedObject.PreviewInvoke += this.OnPreviewInvoke;
        }

        protected override void OnDetaching()
        {
            this.AssociatedObject.PreviewInvoke -= this.OnPreviewInvoke;
            base.OnDetaching();
        }

        private void OnPreviewInvoke(object sender, PreviewInvokeEventArgs e)
        {
            if (this.Condition != null)
            {
                e.Cancelling = !this.Condition.Evaluate();
            }
        }
    }
}
