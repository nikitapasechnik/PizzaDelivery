using System.Windows.Input;

namespace PizzaDelivery.PL.ViewModels;

public sealed class LoginViewModel : Observable
{
    private bool registering;
    private string password = "";
    public string Login { get; set; } = "";
    public string Name { get; set; } = "";
    public string Password { get => password; set => Set(ref password, value); }
    public bool Registering
    {
        get => registering;
        private set
        {
            if (Set(ref registering, value))
            {
                Notify(nameof(Title));
                Notify(nameof(Alternate));
            }
        }
    }
    public string Title => Registering ? "Регистрация" : "Войти";
    public string Alternate => Registering ? "Уже есть аккаунт" : "Создать аккаунт";
    public ICommand SubmitCommand { get; }
    public ICommand SwitchCommand { get; }

    internal LoginViewModel(MainViewModel main)
    {
        SwitchCommand = main.Command(_ =>
        {
            Registering = !Registering;
            return Task.CompletedTask;
        });
        SubmitCommand = main.Command(async _ =>
        {
            try
            {
                var user = Registering
                    ? await main.Services.Auth.Register(Login, Name, Password)
                    : await main.Services.Auth.SignIn(Login, Password);
                await main.SignedIn(user);
            }
            finally { Password = ""; }
        });
    }
}
