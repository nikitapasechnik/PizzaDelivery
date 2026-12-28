using System.Windows;
using System.Windows.Controls;

namespace PizzaDelivery.PL;

public static class PasswordBinding
{
    public static readonly DependencyProperty ValueProperty = DependencyProperty.RegisterAttached(
        "Value", typeof(string), typeof(PasswordBinding), new PropertyMetadata(null, OnChanged));

    public static string? GetValue(DependencyObject target) => (string?)target.GetValue(ValueProperty);
    public static void SetValue(DependencyObject target, string? value) => target.SetValue(ValueProperty, value);

    private static void OnChanged(DependencyObject target, DependencyPropertyChangedEventArgs args)
    {
        if (target is not PasswordBox box)
            return;
        box.PasswordChanged -= WriteValue;
        var value = (string?)args.NewValue ?? "";
        if (box.Password != value)
            box.Password = value;
        box.PasswordChanged += WriteValue;
    }

    private static void WriteValue(object sender, RoutedEventArgs args)
    {
        var box = (PasswordBox)sender;
        box.SetCurrentValue(ValueProperty, box.Password);
    }
}
