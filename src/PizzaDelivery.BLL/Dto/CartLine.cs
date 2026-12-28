namespace PizzaDelivery.BLL.Dto;

public record CartLine(int Id, int VariantId, string Name, string Size, int Quantity, decimal Price,
    string Recipe, Portion[] Portions, string? Issue)
{
    public decimal Total => Quantity * Price;
}
