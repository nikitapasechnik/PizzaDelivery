using PizzaDelivery.BLL.Dto;

namespace PizzaDelivery.PL.ViewModels;

public sealed class ToppingChoiceViewModel : Observable
{
    private readonly Topping topping;
    private int count;

    public ToppingChoiceViewModel(Topping topping, int count)
    {
        this.topping = topping;
        this.count = count;
    }

    public string Name => topping.Name;
    public decimal Price => topping.Price;
    public int Id => topping.Id;
    public int Count { get => count; set => Set(ref count, value); }
}
