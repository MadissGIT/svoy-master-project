namespace SvoyMaster;

public partial class MasterCabinetPage : ContentPage
{
    bool loading;
    Master SelectedMaster => (Master)MasterPicker.SelectedItem;

    public MasterCabinetPage()
    {
        InitializeComponent();
        MasterPicker.ItemsSource = AppData.Data.Masters;
        MasterPicker.SelectedIndex = 0;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        Refresh();
    }

    void OnMasterChanged(object sender, EventArgs e)
    {
        if (MasterPicker.SelectedItem is Master) Refresh();
    }

    void Refresh()
    {
        loading = true;
        var master = SelectedMaster;
        NameLabel.Text = master.Name;
        ServiceLabel.Text = master.Service;
        AvailableSwitch.IsToggled = master.IsAvailable;
        VerifyLabel.Text = master.IsVerified ? "Демо: проверка пройдена" : "Демопроверка не пройдена";
        VerifyButton.IsEnabled = !master.IsVerified;
        Orders.UpdateOrders(AppData.Data.Orders.Where(order => order.MasterId == master.Id), masterMode: true);
        loading = false;
    }

    void OnAvailableToggled(object sender, ToggledEventArgs e)
    {
        if (loading) return;
        SelectedMaster.IsAvailable = e.Value;
        AppData.Save();
    }

    async void OnVerifyClicked(object sender, EventArgs e)
    {
        bool yes = await DisplayAlertAsync("Демонстрация", "Настоящего входа в Госуслуги нет. Показать пример успешной проверки?", "Показать", "Назад");
        if (!yes) return;
        SelectedMaster.IsVerified = true;
        AppData.Save();
        VerifyLabel.Text = "Демо: проверка пройдена";
        VerifyButton.IsEnabled = false;
    }

    async void OnOrderSelected(object? sender, ServiceOrder order)
        => await Navigation.PushAsync(new OrderPage(order, true));
}
