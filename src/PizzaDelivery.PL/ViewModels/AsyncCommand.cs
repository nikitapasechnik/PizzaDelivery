using System.Windows.Input;

namespace PizzaDelivery.PL.ViewModels;

public sealed class AsyncCommand : ICommand
{
    private readonly Func<object?, Task> execute;
    private readonly Func<bool> enabled;

    public AsyncCommand(Func<object?, Task> execute, Func<bool> enabled)
    {
        this.execute = execute;
        this.enabled = enabled;
    }

    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }
    public bool CanExecute(object? parameter) => enabled();
    public async void Execute(object? parameter)
    {
        if (CanExecute(parameter))
            await execute(parameter);
    }
}
