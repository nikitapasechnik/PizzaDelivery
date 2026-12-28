using System.ComponentModel.DataAnnotations.Schema;

namespace PizzaDelivery.DAL.Entities;

[Table("cart_items")]
public sealed class CartItem
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public int ProductVariantId { get; set; }
    public int Quantity { get; set; }
    public bool Custom { get; set; }
    public List<CartIngredient> Ingredients { get; set; } = [];
}
