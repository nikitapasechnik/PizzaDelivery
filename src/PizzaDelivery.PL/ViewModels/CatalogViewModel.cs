namespace PizzaDelivery.PL.ViewModels;

public sealed class CatalogViewModel : Observable
{
    private string category = "Пицца";
    public string[] Categories { get; } = ["Пицца", "Напитки", "Закуски", "Десерты"];
    public IReadOnlyList<ProductCardViewModel> Cards { get; }

    public CatalogViewModel(MainViewModel main)
    {
        Cards = main.Menu.Products.Where(p => !p.Builder).Select(p => new ProductCardViewModel(main, p)).ToList();
        main.CartChanged += RefreshCounts;
    }

    private void RefreshCounts()
    {
        foreach (var card in Cards)
            card.RefreshCount();
    }

    public string Category
    {
        get => category;
        set
        {
            if (Set(ref category, value))
                Notify(nameof(VisibleCards));
        }
    }

    public IEnumerable<ProductCardViewModel> VisibleCards => Cards.Where(c => c.Card.Category == Category);
}
