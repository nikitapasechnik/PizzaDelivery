using System.Windows.Input;
using PizzaDelivery.BLL;
using PizzaDelivery.BLL.Dto;

namespace PizzaDelivery.PL.ViewModels;

public sealed class BuilderViewModel : Observable
{
    private readonly MainViewModel main;
    private readonly MenuProduct product;
    private MenuVariant variant;
    private IReadOnlyList<ToppingChoiceViewModel> toppings = [];
    public string Title => product.Name;
    public MenuVariant[] Variants => product.Variants;
    public IReadOnlyList<ToppingChoiceViewModel> Toppings { get => toppings; private set => Set(ref toppings, value); }
    public MenuVariant Variant
    {
        get => variant;
        set
        {
            if (value is not null && Set(ref variant, value))
                LoadRecipe();
        }
    }
    public CartLine Quote => CatalogService.Price(main.Menu, Variant.Id, Portions(), 1);
    public ICommand AddCommand { get; }

    internal BuilderViewModel(MainViewModel main, MenuProduct product, MenuVariant variant)
    {
        this.main = main;
        this.product = product;
        this.variant = variant;
        LoadRecipe();
        AddCommand = main.Command(_ =>
        {
            int id = Variant.Id;
            var portions = Portions();
            return main.RequireUser(async () =>
            {
                await main.Services.Cart.AddCustom(main.UserId, id, portions);
                await main.OpenCart();
                main.Message = "Пицца добавлена в корзину.";
            });
        });
    }

    private Portion[] Portions() => Toppings.Where(t => t.Count > 0).Select(t => new Portion(t.Id, t.Count)).ToArray();

    private void LoadRecipe()
    {
        foreach (var topping in Toppings)
            topping.PropertyChanged -= ToppingChanged;
        Toppings = main.Menu.Toppings.Where(t => t.Active).Select(t =>
            new ToppingChoiceViewModel(t, Variant.Recipe.FirstOrDefault(r => r.Id == t.Id)?.Count ?? 0)).ToList();
        foreach (var topping in Toppings)
            topping.PropertyChanged += ToppingChanged;
        Notify(nameof(Quote));
    }

    private void ToppingChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e) => Notify(nameof(Quote));
}
