namespace PizzaDelivery.BLL.Dto;

public record PurchaseLine(string Name, string Size, int Quantity, decimal Price, string Recipe)
{
    public decimal Total => Quantity * Price;
}
