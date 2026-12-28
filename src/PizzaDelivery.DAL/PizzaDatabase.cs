using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace PizzaDelivery.DAL;

public sealed class PizzaDatabase
{
    private readonly DbContextOptions<PizzaDbContext> options;

    public PizzaDatabase(string connectionString)
    {
        options = new DbContextOptionsBuilder<PizzaDbContext>()
            .UseNpgsql(connectionString)
            .Options;
    }

    public async Task<T> Read<T>(Func<PizzaDbContext, Task<T>> action)
    {
        try
        {
            await using var db = new PizzaDbContext(options);
            return await action(db);
        }
        catch (Exception ex) when (ex is NpgsqlException or TimeoutException or DbUpdateException)
        {
            throw new DatabaseException("Проверь подключение к PostgreSQL и выполнение SQL-скрипта.", ex);
        }
    }

    public async Task<T> Write<T>(Func<PizzaDbContext, Task<T>> action, int? userId = null)
    {
        try
        {
            await using var db = new PizzaDbContext(options);
            await using var transaction = await db.Database.BeginTransactionAsync();
            if (userId is int id)
                await db.Database.ExecuteSqlInterpolatedAsync($"""SELECT "Id" FROM users WHERE "Id"={id} FOR UPDATE""");
            var result = await action(db);
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
            return result;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { ConstraintName: "users_login_key" })
        {
            throw new InvalidOperationException("Этот логин уже занят.", ex);
        }
        catch (Exception ex) when (ex is NpgsqlException or TimeoutException or DbUpdateException)
        {
            throw new DatabaseException("Не удалось сохранить данные в PostgreSQL. Повтори попытку.", ex);
        }
    }
}
