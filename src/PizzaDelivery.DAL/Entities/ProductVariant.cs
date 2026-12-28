using System.ComponentModel.DataAnnotations.Schema;

namespace PizzaDelivery.DAL.Entities;

[Table("product_variants")]
public sealed class ProductVariant
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public string Portion { get; set; } = "";
    public decimal Price { get; set; }
    public List<RecipeIngredient> Recipe { get; set; } = [];
}
