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
    public string Summary => $"№{Id}: {Service} — {StatusText}\n{VisitDate:dd.MM.yyyy HH:mm}, {Price} ₽";

    [JsonIgnore]
    public string StatusText => Status switch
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
        Status = next;
        if (next == OrderStatus.Completed)
            Payment = AutoPay ? $"Демо: оплачено {Price} ₽" : "Оплата при встрече";
        return true;
    }
}
