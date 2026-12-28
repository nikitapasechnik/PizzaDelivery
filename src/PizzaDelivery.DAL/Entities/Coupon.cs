using System.ComponentModel.DataAnnotations.Schema;

namespace PizzaDelivery.DAL.Entities;

[Table("coupons")]
public sealed class Coupon
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public int Percent { get; set; }
    public DateTime ExpiresAt { get; set; }
    public int? SourceOrderId { get; set; }
    public int? UsedOrderId { get; set; }
}
