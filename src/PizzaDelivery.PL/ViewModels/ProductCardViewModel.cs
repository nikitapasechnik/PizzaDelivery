using System.Windows.Input;
using PizzaDelivery.BLL.Dto;
using PizzaDelivery.PL.Models;

namespace PizzaDelivery.PL.ViewModels;

public sealed class ProductCardViewModel : Observable
{
    private readonly MainViewModel main;
    private MenuVariant variant;
    public CatalogCard Card { get; }

    public MenuVariant Variant
    {
        get => variant;
        set
        {
            if (value is not null && Set(ref variant, value))
            {
                Notify(nameof(Price));
                RefreshCount();
            }
        }
    }
    public decimal Price => Variant.Price;
    public int Count => main.StandardCounts.GetValueOrDefault(Variant.Id);
    public bool InCart => Count > 0;
    public bool CanAdd => Count == 0;
    public ICommand MoreCommand { get; }
    public ICommand LessCommand { get; }
    public ICommand CustomizeCommand { get; }

    internal ProductCardViewModel(MainViewModel main, MenuProduct product)
    {
        this.main = main;
        Card = new CatalogCard(product);
        variant = product.Variants[0];

        Task Change(int delta)
        {
            int id = Variant.Id;
            return main.RequireUser(async () =>
            {
                await main.Services.Cart.ChangeStandard(main.UserId, id, delta);
                await main.UpdateCounts();
            });
        }

        MoreCommand = main.Command(_ => Change(1));
        LessCommand = main.Command(_ => Change(-1), () => Count > 0);
        CustomizeCommand = main.Command(_ =>
        {
            main.OpenBuilder(Card.Product, Variant);
            return Task.CompletedTask;
        });
    }

    internal void RefreshCount()
    {
        Notify(nameof(Count));
        Notify(nameof(InCart));
        Notify(nameof(CanAdd));
    }
}
