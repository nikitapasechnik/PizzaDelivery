namespace PizzaDelivery.BLL.Dto;

public record Purchase(int Id, DateTime Created, DateTime Due, DateTime? Delivered, DateTime? Cancelled, string Status,
    decimal Total, decimal Discount, IReadOnlyList<PurchaseLine> Items);
