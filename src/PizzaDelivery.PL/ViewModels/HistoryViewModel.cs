using System.Windows;
using System.Windows.Input;
using PizzaDelivery.BLL;
using PizzaDelivery.BLL.Dto;
using PizzaDelivery.PL.Models;

namespace PizzaDelivery.PL.ViewModels;

public sealed class HistoryViewModel : Observable
{
    private readonly MainViewModel main;
    private IReadOnlyList<OrderCard> orders = [];
    private OrderCard? selected;
    private IReadOnlyList<RepeatLine>? repeat;
    private int repeatOrderId;

    public IReadOnlyList<OrderCard> Orders { get => orders; private set => Set(ref orders, value); }
    public bool Empty => Orders.Count == 0;
    public bool HasOrders => !Empty;
    public OrderCard? Selected
    {
        get => selected;
        set
        {
            if (Set(ref selected, value))
            {
                Notify(nameof(HasSelection));
                Notify(nameof(CanCancelOrder));
                if (value?.Id != repeatOrderId)
                    SetRepeat(0, null);
            }
        }
    }

    public bool HasSelection => Selected is not null;
    public bool CanCancelOrder => Selected?.CanCancel == true;
    public bool HasRepeat => repeat is not null;
    public bool ShowRepeatButton => !HasRepeat;
    public bool CanConfirm => repeat?.Any(line => line.Available) == true;
    public string RepeatTitle => CanConfirm ? "В заказе есть изменения" : "Товары из заказа недоступны";
    public decimal RepeatTotal => repeat?.Where(line => line.Available).Sum(line => line.Current.Total) ?? 0;
    public IReadOnlyList<RepeatNotice> Changes { get; private set; } = [];

    public ICommand RepeatCommand { get; }
    public ICommand ConfirmCommand { get; }
    public ICommand CancelCommand { get; }
    public ICommand CancelOrderCommand { get; }

    internal HistoryViewModel(MainViewModel main)
    {
        this.main = main;
        RepeatCommand = main.Command(_ => StartRepeat(), () => HasSelection);
        CancelOrderCommand = main.Command(_ => CancelOrder(), () => CanCancelOrder);
        ConfirmCommand = main.Command(_ => AddToCart(repeatOrderId, repeat!), () => CanConfirm);
        CancelCommand = main.Command(_ =>
        {
            SetRepeat(0, null);
            return Task.CompletedTask;
        });
    }

    private async Task CancelOrder()
    {
        int orderId = Selected!.Id;
        if (MessageBox.Show($"Отменить заказ № {orderId}?", "Отмена заказа",
            MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes)
            return;

        await main.Services.Orders.Cancel(main.UserId, orderId);
        await Refresh();
        main.Message = $"Заказ № {orderId} отменён.";
    }

    private async Task StartRepeat()
    {
        int orderId = Selected!.Id;
        var items = await main.Services.Orders.PreviewRepeat(main.UserId, orderId);
        if (items.Count > 0 && items.All(line => line.Available && !line.PriceChanged))
            await AddToCart(orderId, items);
        else if (Selected?.Id == orderId)
            SetRepeat(orderId, items);
    }

    private async Task AddToCart(int orderId, IReadOnlyList<RepeatLine> items)
    {
        try
        {
            await main.Services.Orders.Repeat(main.UserId, orderId, items);
        }
        catch (RepeatChangedException)
        {
            var updated = await main.Services.Orders.PreviewRepeat(main.UserId, orderId);
            if (Selected?.Id == orderId)
                SetRepeat(orderId, updated);
            main.Message = "Цены или наличие изменились. Проверь сумму перед добавлением.";
            return;
        }

        SetRepeat(0, null);
        await main.OpenCart();
        main.Message = "Товары из заказа добавлены в корзину.";
    }

    private void SetRepeat(int orderId, IReadOnlyList<RepeatLine>? items)
    {
        repeatOrderId = orderId;
        repeat = items;
        Changes = items?.Where(line => !line.Available || line.PriceChanged)
            .Select(line => new RepeatNotice(line)).ToList() ?? [];
        Notify(nameof(Changes));
        Notify(nameof(HasRepeat));
        Notify(nameof(ShowRepeatButton));
        Notify(nameof(CanConfirm));
        Notify(nameof(RepeatTitle));
        Notify(nameof(RepeatTotal));
    }

    internal async Task Refresh(bool background = false)
    {
        var items = await main.Services.Orders.List(main.UserId);
        if (background && (main.Busy || main.Page != this))
            return;
        if (Orders.Select(c => (c.Id, c.Order.Status)).SequenceEqual(items.Select(o => (o.Id, o.Status))))
            return;

        int? selectedId = Selected?.Id;
        var oldRepeat = repeat;
        int oldRepeatOrder = repeatOrderId;
        Orders = items.Select(order => new OrderCard(order)).ToList();
        Selected = Orders.FirstOrDefault(c => c.Id == selectedId) ?? Orders.FirstOrDefault();
        if (oldRepeat is not null && Selected?.Id == oldRepeatOrder)
            SetRepeat(oldRepeatOrder, oldRepeat);
        Notify(nameof(Empty));
        Notify(nameof(HasOrders));
    }
}
