namespace SvoyMaster;

public partial class OrdersPage : ContentPage
{
    public OrdersPage() { InitializeComponent(); }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        Orders.UpdateOrders(AppData.Data.Orders, masterMode: false);
    }

    async void OnOrderSelected(object? sender, ServiceOrder order)
        => await Navigation.PushAsync(new OrderPage(order, false));
}
