using System.Windows;
using System.Windows.Controls;
namespace PizzaDelivery.PL.Views;

public partial class ShellView : UserControl
{
    public ShellView()
    {
        InitializeComponent();
        DataContext = ((App)Application.Current).ViewModel;
    }
}
