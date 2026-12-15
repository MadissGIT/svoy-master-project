using System.Text.Json.Serialization;

namespace SvoyMaster;

public class ServiceOrder
{
    public int Id { get; set; }
    public int MasterId { get; set; }
    public string MasterName { get; set; } = "";
    public string Service { get; set; } = "";
    public string Customer { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Address { get; set; } = "";
    public string Comment { get; set; } = "";
    public DateTime VisitDate { get; set; }
    public int Price { get; set; }
    public bool AutoPay { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.New;
    public string Payment { get; set; } = "Без списания";
    public List<OrderActivity> Activity { get; set; } = [];
    public string Summary => $"№{Id}: {Service} — {StatusText}\n{VisitDate:dd.MM.yyyy HH:mm}, {Price} ₽";

    [JsonIgnore]
    public string StatusText => GetStatusText(Status);

    internal static string GetStatusText(OrderStatus status) => status switch
    {
        OrderStatus.New => "Новая",
        OrderStatus.Accepted => "Принята",
        OrderStatus.AwaitingConfirmation => "Ожидает подтверждения",
        OrderStatus.Completed => "Завершена",
        OrderStatus.Cancelled => "Отменена",
        OrderStatus.Rejected => "Отклонена",
        _ => "Неизвестный статус"
    };

    public bool IsInHistory() => Status is OrderStatus.Completed or OrderStatus.Cancelled or OrderStatus.Rejected;

    public IReadOnlyList<OrderActivity> GetActivity() => Activity.Count == 0
        ? [new OrderActivity(Status, null)]
        : Activity;

    public string GetNextStep(bool isMaster) => (Status, isMaster) switch
    {
        (OrderStatus.New, false) => "Ждём ответа мастера",
        (OrderStatus.New, true) => "Примите или отклоните заявку",
        (OrderStatus.Accepted, false) => "Ждём, когда мастер отметит работу выполненной",
        (OrderStatus.Accepted, true) => "Отметьте работу выполненной",
        (OrderStatus.AwaitingConfirmation, false) => "Подтвердите выполнение",
        (OrderStatus.AwaitingConfirmation, true) => "Ждём подтверждения клиента",
        _ => ""
    };

    public bool ChangeStatus(OrderStatus next)
    {
        bool allowed = (Status, next) is
            (OrderStatus.New, OrderStatus.Accepted or OrderStatus.Rejected or OrderStatus.Cancelled)
            or (OrderStatus.Accepted, OrderStatus.AwaitingConfirmation or OrderStatus.Cancelled)
            or (OrderStatus.AwaitingConfirmation, OrderStatus.Completed);
        if (!allowed) return false;
        if (Activity.Count == 0)
            Activity.Add(new OrderActivity(Status, null));
        Activity.Add(new OrderActivity(next, DateTimeOffset.UtcNow));
        Status = next;
        if (next == OrderStatus.Completed)
            Payment = AutoPay ? $"Демо: оплачено {Price} ₽" : "Оплата при встрече";
        return true;
    }
}

public sealed record OrderActivity(OrderStatus Status, DateTimeOffset? OccurredAt)
{
    [JsonIgnore]
    public string Title => OccurredAt is null ? "Ранее сохранённый статус" : Status switch
    {
        OrderStatus.New => "Клиент создал заявку",
        OrderStatus.Accepted => "Мастер принял заявку",
        OrderStatus.AwaitingConfirmation => "Мастер отметил работу выполненной",
        OrderStatus.Completed => "Клиент подтвердил выполнение",
        OrderStatus.Cancelled => "Клиент отменил заявку",
        OrderStatus.Rejected => "Мастер отклонил заявку",
        _ => "Статус изменился"
    };

    [JsonIgnore]
    public string Detail => OccurredAt is { } time
        ? $"{time.ToLocalTime():dd.MM.yyyy HH:mm}"
        : $"{ServiceOrder.GetStatusText(Status)} · время неизвестно";
}
