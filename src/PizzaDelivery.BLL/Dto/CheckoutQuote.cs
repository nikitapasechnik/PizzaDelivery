namespace PizzaDelivery.BLL.Dto;

public record CheckoutQuote(IReadOnlyList<CartLine> Lines, int? CouponId, decimal Discount)
{
    public decimal Subtotal => Lines.Sum(x => x.Total);
    public decimal Total => Subtotal - Discount;
}
