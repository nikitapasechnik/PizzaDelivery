namespace PizzaDelivery.BLL.Dto;

public record RepeatLine(CartLine Current, decimal PreviousPrice, bool Standard)
{
    public bool Available => Current.Issue is null;
    public bool PriceChanged => Available && Current.Price != PreviousPrice;
}
