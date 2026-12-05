namespace SvoyMaster;

public partial class OrderListView : ContentView
{
    IEnumerable<ServiceOrder> orders = Array.Empty<ServiceOrder>();
    bool isMaster;
    bool showHistory;

    public event EventHandler<ServiceOrder>? OrderSelected;

    public OrderListView() => InitializeComponent();

    public void UpdateOrders(IEnumerable<ServiceOrder> source, bool masterMode)
    {
        orders = source;
        isMaster = masterMode;
        Refresh();
    }

    void OnFilterClicked(object sender, EventArgs e)
    {
        showHistory = ReferenceEquals(sender, HistoryButton);
        Refresh();
    }

    void Refresh()
    {
        StyleFilter(ActiveButton, !showHistory);
        StyleFilter(HistoryButton, showHistory);
        EmptyLabel.Text = showHistory ? "История заявок пока пуста." : "Активных заявок пока нет.";
        OrdersList.ItemsSource = orders.Where(order => order.IsInHistory() == showHistory)
            .OrderByDescending(order => order.Id)
            .Select(order => new OrderListItem(order,
                isMaster ? $"Клиент: {order.Customer}" : $"Мастер: {order.MasterName}",
                order.GetNextStep(isMaster)))
            .ToList();
    }

    static void StyleFilter(Button button, bool selected)
    {
        button.BackgroundColor = Color.FromArgb(selected ? "#2563EB" : "#E2E8F0");
        button.TextColor = Color.FromArgb(selected ? "#FFFFFF" : "#1E293B");
        SemanticProperties.SetDescription(button, selected ? $"{button.Text}, выбрано" : button.Text);
    }

    void OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not OrderListItem item) return;
        OrdersList.SelectedItem = null;
        OrderSelected?.Invoke(this, item.Order);
    }
}

internal sealed record OrderListItem(ServiceOrder Order, string Participant, string Hint)
{
    public string Title => $"№{Order.Id}: {Order.Service}";
    public string Appointment => $"{Order.VisitDate:dd.MM.yyyy HH:mm}, {Order.Price} ₽";
    public bool HasHint => Hint.Length > 0;
}
