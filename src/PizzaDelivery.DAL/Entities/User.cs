using System.ComponentModel.DataAnnotations.Schema;

namespace PizzaDelivery.DAL.Entities;

[Table("users")]
public sealed class User
{
    public int Id { get; set; }
    public string Login { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string Name { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Address { get; set; } = "";
}
