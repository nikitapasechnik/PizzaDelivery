using PizzaDelivery.BLL.Dto;

namespace PizzaDelivery.PL.Models;

public sealed class OrderCard
{
    public OrderCard(Purchase order) => Order = order;

    public Purchase Order { get; }
    public int Id => Order.Id;
    public DateTime Date => Order.Created.ToLocalTime();
    public bool Delivered => Order.Delivered.HasValue;
    public bool Cancelled => Order.Cancelled.HasValue;
    public bool CanCancel => !Cancelled && !Delivered && Order.Due > DateTime.UtcNow;
    public string TotalLabel => Cancelled ? "Сумма заказа" : "Оплачено";
    public bool HasDiscount => Order.Discount > 0;
    public decimal Subtotal => Order.Total + Order.Discount;
    public string Summary => string.Join(", ", Order.Items.Select(item => item.Name).Distinct());
}
