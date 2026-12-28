using System.IO;
using System.Text.Json;
using System.Windows;
using PizzaDelivery.BLL;
using PizzaDelivery.PL.ViewModels;

namespace PizzaDelivery.PL;

public partial class App : Application
{
    internal MainViewModel ViewModel { get; private set; } = null!;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        try
        {
            string localPath = Path.Combine(AppContext.BaseDirectory, "appsettings.local.json");
            string path = File.Exists(localPath)
                ? localPath
                : Path.Combine(AppContext.BaseDirectory, "appsettings.json");
            using var settings = JsonDocument.Parse(File.ReadAllText(path));
            string? connection = settings.RootElement.GetProperty("ConnectionStrings")
                .GetProperty("PizzaDelivery").GetString();

            if (string.IsNullOrWhiteSpace(connection))
                throw new InvalidOperationException("Строка подключения пуста.");

            ViewModel = new MainViewModel(new PizzaApplication(connection));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or
            KeyNotFoundException or InvalidOperationException or ArgumentException)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            MessageBox.Show("Проверь ConnectionStrings:PizzaDelivery в файле appsettings.local.json или appsettings.json.",
                "Pizza Delivery", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
            return;
        }

        MainWindow = new MainWindow();
        MainWindow.Show();
    }
}
