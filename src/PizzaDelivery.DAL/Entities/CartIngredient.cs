using System.ComponentModel.DataAnnotations.Schema;

namespace PizzaDelivery.DAL.Entities;

[Table("cart_ingredients")]
public sealed class CartIngredient
{
    public int CartItemId { get; set; }
    public int IngredientId { get; set; }
    public int Portions { get; set; }
}
