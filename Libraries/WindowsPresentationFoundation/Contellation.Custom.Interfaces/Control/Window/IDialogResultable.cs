namespace Contellation.Custom.Interfaces
{

    public interface IDialogResultable<T>
    {
        T? Result { get; set; }

        Action? CloseAction { get; set; }
    }
}
