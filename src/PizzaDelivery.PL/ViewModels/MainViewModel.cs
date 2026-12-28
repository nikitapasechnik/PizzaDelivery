using System.Windows.Input;
using System.Windows.Threading;
using PizzaDelivery.BLL;
using PizzaDelivery.BLL.Dto;

namespace PizzaDelivery.PL.ViewModels;

public sealed class MainViewModel : Observable
{
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(4) };
    private object? page;
    private bool busy;
    private bool refreshingHistory;
    private string message = "";
    private Func<Task>? afterLogin;

    public MainViewModel(PizzaApplication services)
    {
        Services = services;
        NavigateCommand = Command(p => Navigate(p as string ?? "catalog"));
        timer.Tick += async (_, _) => await RefreshHistory();
        timer.Start();
        Dispatcher.CurrentDispatcher.BeginInvoke(new Action(() => _ = Run(LoadCatalog)));
    }

    public PizzaApplication Services { get; }
    public Menu Menu { get; private set; } = null!;
    public Customer? User { get; private set; }
    public int UserId => User?.Id ?? throw new InvalidOperationException("Сначала войди в аккаунт.");
    public object? Page
    {
        get => page;
        private set
        {
            if (Set(ref page, value))
                Notify(nameof(CurrentSection));
        }
    }

    public string CurrentSection => Page switch
    {
        CatalogViewModel => "catalog",
        BuilderViewModel => "builder",
        CartViewModel => "cart",
        HistoryViewModel => "orders",
        AccountViewModel or LoginViewModel => "account",
        _ => ""
    };
    public bool Busy { get => busy; private set => Set(ref busy, value); }
    public bool Ready => catalog is not null;
    public string Message
    {
        get => message;
        set
        {
            if (Set(ref message, value))
                Notify(nameof(HasMessage));
        }
    }

    public bool HasMessage => Message.Length > 0;
    public ICommand NavigateCommand { get; }
    public Dictionary<int, int> StandardCounts { get; } = [];
    public event Action? CartChanged;
    private CatalogViewModel? catalog;

    public ICommand Command(Func<object?, Task> action, Func<bool>? allowed = null) =>
        new AsyncCommand(p => Run(() => action(p)), () => !Busy && (allowed?.Invoke() ?? true));

    private async Task RefreshHistory()
    {
        if (Busy || refreshingHistory || Page is not HistoryViewModel history)
            return;

        refreshingHistory = true;
        try { await history.Refresh(background: true); }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex); }
        finally { refreshingHistory = false; }
    }

    private async Task Run(Func<Task> action)
    {
        if (Busy)
            return;
        Busy = true;
        CommandManager.InvalidateRequerySuggested();
        Message = "";
        try { await action(); }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            Message = ex.Message;
        }
        finally
        {
            Busy = false;
            CommandManager.InvalidateRequerySuggested();
        }
    }

    private async Task LoadCatalog()
    {
        Menu = await Services.Catalog.Load();
        catalog = new CatalogViewModel(this);
        Page = catalog;
        Notify(nameof(Ready));
    }

    internal async Task Navigate(string destination)
    {
        if (!Ready)
            return;

        afterLogin = null;
        switch (destination)
        {
            case "catalog":
                Page = catalog;
                break;
            case "builder":
                var product = Menu.Products.First(p => p.Builder);
                OpenBuilder(product, product.Variants[0]);
                break;
            case "cart":
                await RequireUser(OpenCart);
                break;
            case "orders":
                await RequireUser(OpenHistory);
                break;
            case "account":
                Page = User is null ? new LoginViewModel(this) : new AccountViewModel(this);
                break;
        }
    }

    internal void OpenBuilder(MenuProduct product, MenuVariant variant) =>
        Page = new BuilderViewModel(this, product, variant);

    internal Task RequireUser(Func<Task> action)
    {
        if (User is not null)
            return action();
        afterLogin = action;
        Page = new LoginViewModel(this);
        Message = "Войди или зарегистрируйся, чтобы продолжить.";
        return Task.CompletedTask;
    }

    internal async Task SignedIn(Customer user)
    {
        User = user;
        await UpdateCounts();
        var next = afterLogin;
        afterLogin = null;
        Page = catalog;
        if (next is not null)
            await next();
    }

    internal void SignOut()
    {
        User = null;
        afterLogin = null;
        StandardCounts.Clear();
        CartChanged?.Invoke();
        Page = catalog;
    }

    internal void UpdateProfile(Customer user) => User = user;

    internal async Task UpdateCounts()
    {
        var items = await Services.Cart.StandardCounts(UserId);
        StandardCounts.Clear();
        foreach (var item in items)
            StandardCounts.Add(item.Key, item.Value);
        CartChanged?.Invoke();
    }

    internal async Task OpenCart()
    {
        var vm = new CartViewModel(this);
        await vm.Refresh();
        Page = vm;
    }

    internal async Task OpenHistory()
    {
        var vm = new HistoryViewModel(this);
        await vm.Refresh();
        Page = vm;
    }
}
