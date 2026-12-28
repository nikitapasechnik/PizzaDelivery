using System.Windows.Input;
using PizzaDelivery.BLL;
using PizzaDelivery.BLL.Dto;

namespace PizzaDelivery.PL.ViewModels;

public sealed class CartViewModel : Observable
{
    private readonly MainViewModel main;
    private CheckoutQuote? quote;
    private CouponInfo? coupon;
    private Guid attempt = Guid.NewGuid();
    private bool checkout;
    private string paymentCode = "";
    public string Address { get; set; }
    public string Phone { get; set; }
    public string PaymentCode { get => paymentCode; set => Set(ref paymentCode, value); }
    public bool Checkout
    {
        get => checkout;
        private set
        {
            if (Set(ref checkout, value))
                Notify(nameof(ShowCheckoutButton));
        }
    }

    public bool ShowCheckoutButton => !Checkout;
    public CouponInfo? Coupon { get => coupon; set => Set(ref coupon, value); }
    public IReadOnlyList<CartLine> Lines => quote?.Lines ?? [];
    public IReadOnlyList<CouponInfo> Coupons { get; private set; } = [];
    public decimal Subtotal => quote?.Subtotal ?? 0;
    public decimal Discount => quote?.Discount ?? 0;
    public decimal Total => quote?.Total ?? 0;
    public bool Empty => Lines.Count == 0;
    public bool HasItems => !Empty;
    public bool HasDiscount => Discount > 0;
    public bool HasCoupons => Coupons.Count > 0;
    public ICommand MoreCommand { get; }
    public ICommand LessCommand { get; }
    public ICommand RemoveCommand { get; }
    public ICommand CheckoutCommand { get; }
    public ICommand RefreshCommand { get; }
    public ICommand ApplyCouponCommand { get; }
    public ICommand ClearCouponCommand { get; }
    public ICommand PayCommand { get; }

    internal CartViewModel(MainViewModel main)
    {
        this.main = main;
        Address = main.User!.Address;
        Phone = main.User.Phone;
        MoreCommand = main.Command(p => Change(p, 1));
        LessCommand = main.Command(p => Change(p, -1));
        RemoveCommand = main.Command(p => Change(p, -99));
        CheckoutCommand = main.Command(async _ =>
        {
            Checkout = true;
            await Refresh();
        }, () => !Empty && !Checkout);
        RefreshCommand = main.Command(_ => Refresh());
        ApplyCouponCommand = main.Command(async _ => SetQuote(await main.Services.Cart.Quote(main.UserId, Coupon?.Id)),
            () => !Empty && Coupon is not null);
        ClearCouponCommand = main.Command(async _ =>
        {
            Coupon = null;
            SetQuote(await main.Services.Cart.Quote(main.UserId));
        }, () => quote?.CouponId is not null);
        PayCommand = main.Command(_ => Pay(), () => !Empty && Lines.All(l => l.Issue is null));
    }

    internal async Task Refresh()
    {
        var selected = quote?.CouponId;
        Coupons = (await main.Services.Coupons.List(main.UserId)).Where(c => c.Status == "Доступен").ToList();
        Notify(nameof(Coupons));
        Notify(nameof(HasCoupons));
        Coupon = Coupons.FirstOrDefault(c => c.Id == selected);
        SetQuote(await main.Services.Cart.Quote(main.UserId, Coupon?.Id));
        await main.UpdateCounts();
    }

    private void SetQuote(CheckoutQuote value)
    {
        quote = value;
        Notify(nameof(Lines));
        Notify(nameof(Subtotal));
        Notify(nameof(Discount));
        Notify(nameof(Total));
        Notify(nameof(Empty));
        Notify(nameof(HasItems));
        Notify(nameof(HasDiscount));
    }

    private async Task Change(object? value, int delta)
    {
        if (value is not CartLine line)
            return;
        await main.Services.Cart.ChangeLine(main.UserId, line.Id, delta);
        await Refresh();
    }

    private async Task Pay()
    {
        if (quote is null)
            return;
        int order = await main.Services.Orders.Checkout(main.UserId, attempt, quote, Address, Phone, PaymentCode);
        attempt = Guid.NewGuid();
        PaymentCode = "";
        await main.UpdateCounts();
        await main.OpenHistory();
        main.Message = $"Заказ №{order} принят.";
    }
}
