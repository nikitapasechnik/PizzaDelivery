using System.Windows.Input;
using Microsoft.Win32;
using PizzaDelivery.PL.Models;
using PizzaDelivery.BLL.Dto;

namespace PizzaDelivery.PL.ViewModels;

public sealed class AccountViewModel : Observable
{
    private PurchaseReport? report;
    private int selectedSection;
    private bool couponsLoaded;
    public string Name { get; set; }
    public string Phone { get; set; }
    public string Address { get; set; }
    public DateTime? From { get; set; } = DateTime.Today.AddMonths(-1);
    public DateTime? To { get; set; } = DateTime.Today;
    public PurchaseReport? Report { get => report; private set => Set(ref report, value); }
    public IReadOnlyList<WeeklyBar> WeeklyBars { get; private set; } = [];
    public IReadOnlyList<ReportOrderRow> ReportOrders { get; private set; } = [];
    public IReadOnlyList<CouponCard> Coupons { get; private set; } = [];
    public bool EmptyCoupons => couponsLoaded && Coupons.Count == 0;
    public bool HasReport => Report is not null;
    public bool HasPurchases => Report?.Orders.Count > 0;
    public bool EmptyReport => HasReport && !HasPurchases;
    public bool HasFavorites => !string.IsNullOrWhiteSpace(Report?.Favorites);

    public int SelectedSection
    {
        get => selectedSection;
        set
        {
            if (Set(ref selectedSection, value) && value == 1 && CouponsCommand.CanExecute(null))
                CouponsCommand.Execute(null);
        }
    }
    public ICommand SaveProfileCommand { get; }
    public ICommand CouponsCommand { get; }
    public ICommand ReportCommand { get; }
    public ICommand PdfCommand { get; }
    public ICommand SignOutCommand { get; }

    internal AccountViewModel(MainViewModel main)
    {
        var user = main.User!;
        Name = user.Name;
        Phone = user.Phone;
        Address = user.Address;
        SaveProfileCommand = main.Command(async _ =>
        {
            main.UpdateProfile(await main.Services.Auth.SaveProfile(main.UserId, Name, Phone, Address));
            main.Message = "Профиль сохранён.";
        });
        CouponsCommand = main.Command(async _ =>
        {
            var items = await main.Services.Coupons.List(main.UserId);
            Coupons = items.Select(coupon => new CouponCard(coupon)).ToList();
            couponsLoaded = true;
            Notify(nameof(Coupons));
            Notify(nameof(EmptyCoupons));
        });
        ReportCommand = main.Command(async _ =>
        {
            if (From is not DateTime start || To is not DateTime end)
                throw new InvalidOperationException("Выбери начало и конец периода.");
            Report = await main.Services.Reports.Build(main.UserId, start, end);
            ReportOrders = Report.Orders.Select(order => new ReportOrderRow(order)).ToList();
            var weeks = Report.Weeks;
            decimal max = weeks.Count == 0 ? 1 : Math.Max(1, weeks.Max(w => w.Amount));
            WeeklyBars = weeks.Select(w => new WeeklyBar(w.Week.ToString("dd.MM"), w.Amount,
                (double)(w.Amount / max) * 90)).ToList();
            Notify(nameof(WeeklyBars));
            Notify(nameof(ReportOrders));
            Notify(nameof(HasReport));
            Notify(nameof(HasPurchases));
            Notify(nameof(EmptyReport));
            Notify(nameof(HasFavorites));
        });
        PdfCommand = main.Command(_ =>
        {
            var dialog = new SaveFileDialog { Filter = "Документ PDF|*.pdf", FileName = "Покупки.pdf", AddExtension = true };
            if (dialog.ShowDialog() == true)
            {
                main.Services.Reports.SavePdf(Report!, dialog.FileName);
                main.Message = "PDF сохранён.";
            }
            return Task.CompletedTask;
        }, () => Report is not null);
        SignOutCommand = main.Command(_ =>
        {
            main.SignOut();
            return Task.CompletedTask;
        });
    }
}
