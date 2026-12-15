namespace SvoyMaster;

public partial class OrderPage : ContentPage
{
    readonly ServiceOrder order;
    readonly bool isMaster;
    public OrderPage(ServiceOrder selectedOrder, bool masterMode)
    {
        InitializeComponent();
        order = selectedOrder;
        isMaster = masterMode;
        Refresh();
    }

    void Refresh()
    {
        TitleLabel.Text = $"Заявка №{order.Id}";
        DetailsLabel.Text = $"{order.Service}\nМастер: {order.MasterName}\nКлиент: {order.Customer}\n"
            + $"Телефон: {order.Phone}\nАдрес: {order.Address}\nВизит: {order.VisitDate:dd.MM.yyyy HH:mm}\n"
            + $"Стоимость: {order.Price} ₽\nКомментарий: {(order.Comment.Length == 0 ? "Нет" : order.Comment)}";
        StatusLabel.Text = order.StatusText;
        PaymentLabel.Text = $"{order.Payment}\nАвтоплатёж (демо): {(order.AutoPay ? "Включён" : "Выключен")}";
        AcceptButton.IsVisible = isMaster && order.Status == OrderStatus.New;
        RejectButton.IsVisible = AcceptButton.IsVisible;
        FinishButton.IsVisible = isMaster && order.Status == OrderStatus.Accepted;
        ConfirmButton.IsVisible = !isMaster && order.Status == OrderStatus.AwaitingConfirmation;
        CancelButton.IsVisible = !isMaster && order.Status is OrderStatus.New or OrderStatus.Accepted;
        HintLabel.Text = order.GetNextStep(isMaster);
        HintLabel.IsVisible = HintLabel.Text.Length > 0;
        BindableLayout.SetItemsSource(ActivityList, order.GetActivity().ToArray());
    }

    void UpdateStatus(OrderStatus status)
    {
        if (!order.ChangeStatus(status)) return;
        AppData.Save();
        Refresh();
    }

    void OnAcceptClicked(object sender, EventArgs e) => UpdateStatus(OrderStatus.Accepted);
    void OnRejectClicked(object sender, EventArgs e) => UpdateStatus(OrderStatus.Rejected);
    void OnFinishClicked(object sender, EventArgs e) => UpdateStatus(OrderStatus.AwaitingConfirmation);

    async void OnConfirmClicked(object sender, EventArgs e)
    {
        bool yes = await DisplayAlertAsync("Подтверждение", "Работа выполнена? При включённом автоплатеже появится учебная отметка об оплате.", "Подтвердить", "Назад");
        if (yes) UpdateStatus(OrderStatus.Completed);
    }

    async void OnCancelClicked(object sender, EventArgs e)
    {
        bool yes = await DisplayAlertAsync("Отмена", "Отменить эту заявку?", "Отменить заявку", "Назад");
        if (yes) UpdateStatus(OrderStatus.Cancelled);
    }

    async void OnStartClicked(object sender, EventArgs e) => await Navigation.PopToRootAsync();
}
