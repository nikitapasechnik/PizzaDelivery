using System.ComponentModel.DataAnnotations.Schema;

namespace PizzaDelivery.DAL.Entities;

[Table("recipe_ingredients")]
public sealed class RecipeIngredient
{
    public int ProductVariantId { get; set; }
    public int IngredientId { get; set; }
    public int Portions { get; set; }
}
