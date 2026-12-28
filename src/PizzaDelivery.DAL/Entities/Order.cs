using System.ComponentModel.DataAnnotations.Schema;

namespace PizzaDelivery.DAL.Entities;

[Table("orders")]
public sealed class Order
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public Guid AttemptId { get; set; }
    public string Address { get; set; } = "";
    public string Phone { get; set; } = "";
    public decimal Subtotal { get; set; }
    public decimal Discount { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime DeliveryDueAt { get; set; }
    public DateTime? DeliveredAt { get; set; }
    public DateTime? CancelledAt { get; set; }
    public List<OrderItem> Items { get; set; } = [];
}
