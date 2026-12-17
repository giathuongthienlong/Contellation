namespace Contellation.Custom.Interfaces
{
    public interface In_Behavior
    {
        DependencyObject AssociatedObject { get; }

        void Attach(DependencyObject dependencyObject);

        void Detach();
    }
}
