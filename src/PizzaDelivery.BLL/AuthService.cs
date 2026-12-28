using Microsoft.EntityFrameworkCore;
using PizzaDelivery.DAL.Entities;
using PizzaDelivery.BLL.Dto;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using PizzaDelivery.DAL;

namespace PizzaDelivery.BLL;

public sealed class AuthService
{
    private readonly PizzaDatabase database;
    internal AuthService(PizzaDatabase database) => this.database = database;

    public Task<Customer> SignIn(string login, string password) => database.Read(async db =>
    {
        var user = await db.Users.SingleOrDefaultAsync(u => u.Login == login.Trim().ToLowerInvariant());
        if (user is null || password.Length > 128 || !Verify(password, user.PasswordHash))
            throw new InvalidOperationException("Проверь логин и пароль.");
        return Map(user);
    });

    public Task<Customer> Register(string login, string name, string password)
    {
        login = login.Trim().ToLowerInvariant();
        name = name.Trim();
        if (!Regex.IsMatch(login, @"^[a-z0-9._-]{3,30}$") || name.Length is < 1 or > 80 || password.Length is < 8 or > 128)
            throw new InvalidOperationException("Введи имя, логин из 3–30 латинских символов и пароль от 8 символов.");
        var salt = RandomNumberGenerator.GetBytes(16);
        string hash = Convert.ToBase64String(salt) + ":" + Convert.ToBase64String(Hash(password, salt));
        return database.Write(async db =>
        {
            var user = new User { Login = login, Name = name, PasswordHash = hash };
            db.Users.Add(user);
            await db.SaveChangesAsync();
            db.Coupons.Add(new Coupon { UserId = user.Id, Percent = 10, ExpiresAt = DateTime.UtcNow.AddDays(7) });
            return Map(user);
        });
    }

    public Task<Customer> SaveProfile(int id, string name, string phone, string address) => database.Write(async db =>
    {
        if (name.Trim().Length is < 1 or > 80 || phone.Length > 30 || address.Length > 200)
            throw new InvalidOperationException("Проверь имя, телефон и адрес.");
        var user = await db.Users.SingleAsync(u => u.Id == id);
        user.Name = name.Trim();
        user.Phone = phone.Trim();
        user.Address = address.Trim();
        return Map(user);
    }, id);

    private static Customer Map(User u) => new(u.Id, u.Login, u.Name, u.Phone, u.Address);
    private static byte[] Hash(string text, byte[] salt) =>
        Rfc2898DeriveBytes.Pbkdf2(text, salt, 310_000, HashAlgorithmName.SHA256, 32);

    private static bool Verify(string text, string encoded)
    {
        var parts = encoded.Split(':');
        return parts.Length == 2 && CryptographicOperations.FixedTimeEquals(
            Hash(text, Convert.FromBase64String(parts[0])), Convert.FromBase64String(parts[1]));
    }
}
