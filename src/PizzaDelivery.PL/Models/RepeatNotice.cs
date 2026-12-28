using PizzaDelivery.BLL.Dto;

namespace PizzaDelivery.PL.Models;

public sealed class RepeatNotice
{
    public RepeatNotice(RepeatLine line)
    {
        Name = $"{line.Current.Name} · {line.Current.Size} · {line.Current.Quantity} шт.";
        Text = !line.Available
            ? line.Current.Issue!
            : $"Было {line.PreviousPrice:N2} ₽, сейчас {line.Current.Price:N2} ₽ за шт.";
    }

    public string Name { get; }
    public string Text { get; }
}
