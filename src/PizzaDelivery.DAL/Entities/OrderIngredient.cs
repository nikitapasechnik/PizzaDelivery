using System.ComponentModel.DataAnnotations.Schema;

namespace PizzaDelivery.DAL.Entities;

[Table("order_ingredients")]
public sealed class OrderIngredient
{
    public int OrderItemId { get; set; }
    public int IngredientId { get; set; }
    public string Name { get; set; } = "";
    public int Portions { get; set; }
}
