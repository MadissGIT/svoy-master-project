using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using SvoyMaster;

var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../"));
var document = XDocument.Load(Path.Combine(root, "Homework/MovieSurvey/MainPage.xaml"));
XNamespace x = "http://schemas.microsoft.com/winfx/2009/xaml";
var elements = document.Root!.DescendantsAndSelf()
    .Where(e => e.Name.Namespace != x && !e.Name.LocalName.Contains('.')).ToList();
var names = elements.Select(e => (string?)e.Attribute(x + "Name")).ToList();
if (names.Any(n => n == null || !Regex.IsMatch(n, "^_[A-Za-z][A-Za-z0-9_]*_$"))
    || names.Distinct().Count() != names.Count)
    throw new InvalidOperationException("Every survey UI element needs a unique _Name_.");
var markup = File.ReadAllText(Path.Combine(root, "Homework/MovieSurvey/MainPage.xaml"));
foreach (Match reference in Regex.Matches(markup, @"x:Reference\s+([A-Za-z0-9_]+)"))
    if (!names.Contains(reference.Groups[1].Value))
        throw new InvalidOperationException("Broken x:Reference: " + reference.Value);

foreach (int masterId in new[] { 1, 2, 3, 4 })
foreach (bool autoPay in new[] { false, true })
{
    var order = new ServiceOrder { MasterId = masterId, Price = 1500, AutoPay = autoPay };
    if (order.ChangeStatus(OrderStatus.Completed) || !order.ChangeStatus(OrderStatus.Accepted)
        || !order.ChangeStatus(OrderStatus.AwaitingConfirmation) || !order.ChangeStatus(OrderStatus.Completed)
        || order.ChangeStatus(OrderStatus.Cancelled)
        || order.Payment != (autoPay ? "Демо: оплачено 1500 ₽" : "Оплата при встрече"))
        throw new InvalidOperationException("Completion or payment scenario failed.");
}
foreach (OrderStatus terminal in new[] { OrderStatus.Cancelled, OrderStatus.Rejected })
{
    var order = new ServiceOrder { AutoPay = true };
    if (!order.ChangeStatus(terminal) || order.ChangeStatus(OrderStatus.Accepted) || order.Payment != "Без списания")
        throw new InvalidOperationException("Cancelled/rejected orders must stay unpaid.");
}

var orderViews = new[]
{
    (OrderStatus.New, "Новая", false, "Ждём ответа мастера", "Примите или отклоните заявку"),
    (OrderStatus.Accepted, "Принята", false, "Ждём, когда мастер отметит работу выполненной", "Отметьте работу выполненной"),
    (OrderStatus.AwaitingConfirmation, "Ожидает подтверждения", false, "Подтвердите выполнение", "Ждём подтверждения клиента"),
    (OrderStatus.Completed, "Завершена", true, "", ""),
    (OrderStatus.Cancelled, "Отменена", true, "", ""),
    (OrderStatus.Rejected, "Отклонена", true, "", "")
};
foreach (var (status, storedValue, history, clientHint, masterHint) in orderViews)
{
    string legacyJson = JsonSerializer.Serialize(new { Id = 42, MasterId = 2, Status = storedValue, Payment = "Без списания" });
    var order = JsonSerializer.Deserialize<ServiceOrder>(legacyJson)!;
    if (order.Status != status || order.Id != 42 || order.MasterId != 2 || order.Payment != "Без списания")
        throw new InvalidOperationException("Failed to read a legacy order with status: " + storedValue);

    if (order.GetActivity().Single() != new OrderActivity(status, null) || order.Activity.Count != 0)
        throw new InvalidOperationException("Legacy orders must display their saved status without inventing a date.");

    if (order.IsInHistory() != history || order.GetNextStep(false) != clientHint || order.GetNextStep(true) != masterHint)
        throw new InvalidOperationException("Incorrect order grouping or next step for status: " + status);

    using var saved = JsonDocument.Parse(JsonSerializer.Serialize(order));
    if (saved.RootElement.GetProperty("Status").GetString() != storedValue)
        throw new InvalidOperationException("The saved status must remain readable by older versions: " + status);
}

var unknown = JsonSerializer.Deserialize<ServiceOrder>("""{"Id":43,"Status":"Unexpected"}""")!;
var nullStatus = JsonSerializer.Deserialize<ServiceOrder>("""{"Status":null}""")!;
if (unknown.Status != OrderStatus.Unknown || unknown.Id != 43 || unknown.ChangeStatus(OrderStatus.Accepted)
    || nullStatus.Status != OrderStatus.Unknown)
    throw new InvalidOperationException("An unrecognised saved status must keep the order readable without allowing transitions.");

var legacyAccepted = JsonSerializer.Deserialize<ServiceOrder>("""{"Status":"Принята"}""")!;
if (!legacyAccepted.ChangeStatus(OrderStatus.Cancelled) || legacyAccepted.GetActivity() is not
    [ { Status: OrderStatus.Accepted, OccurredAt: null }, { Status: OrderStatus.Cancelled, OccurredAt: not null } ])
    throw new InvalidOperationException("The first change to a legacy order must preserve its starting status.");

var tracked = new ServiceOrder { Activity = [new OrderActivity(OrderStatus.New, DateTimeOffset.UtcNow)] };
if (tracked.ChangeStatus(OrderStatus.Completed) || !tracked.ChangeStatus(OrderStatus.Accepted)
    || !tracked.ChangeStatus(OrderStatus.AwaitingConfirmation) || !tracked.ChangeStatus(OrderStatus.Completed)
    || tracked.ChangeStatus(OrderStatus.Cancelled))
    throw new InvalidOperationException("Unexpected transition while recording order activity.");

OrderStatus[] expectedActivity = [OrderStatus.New, OrderStatus.Accepted, OrderStatus.AwaitingConfirmation, OrderStatus.Completed];
var reloaded = JsonSerializer.Deserialize<ServiceOrder>(JsonSerializer.Serialize(tracked))!;
if (!reloaded.Activity.Select(entry => entry.Status).SequenceEqual(expectedActivity)
    || reloaded.Activity.Any(entry => entry.OccurredAt is null)
    || !reloaded.Activity.SequenceEqual(tracked.Activity))
    throw new InvalidOperationException("Recorded activity must survive a JSON round trip in the same order.");

Console.WriteLine($"PASS: {names.Count} named UI elements, valid references, order/payment scenarios, history grouping, role hints, order activity and legacy JSON compatibility.");
