using System.ComponentModel.DataAnnotations.Schema;

namespace PizzaDelivery.DAL.Entities;

[Table("order_items")]
public sealed class OrderItem
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public int ProductVariantId { get; set; }
    public string Name { get; set; } = "";
    public string Portion { get; set; } = "";
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public List<OrderIngredient> Ingredients { get; set; } = [];
}
