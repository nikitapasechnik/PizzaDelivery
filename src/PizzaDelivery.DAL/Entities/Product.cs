using System.ComponentModel.DataAnnotations.Schema;

namespace PizzaDelivery.DAL.Entities;

[Table("products")]
public sealed class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Category { get; set; } = "";
    public string Description { get; set; } = "";
    public string Image { get; set; } = "";
    public bool Active { get; set; }
    public bool IsBuilder { get; set; }
    public List<ProductVariant> Variants { get; set; } = [];
}
