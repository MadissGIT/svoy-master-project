using System.Text.Json;
using System.Text.Json.Serialization;

namespace SvoyMaster;

[JsonConverter(typeof(OrderStatusJsonConverter))]
public enum OrderStatus
{
    Unknown,
    New,
    Accepted,
    AwaitingConfirmation,
    Completed,
    Cancelled,
    Rejected
}

internal sealed class OrderStatusJsonConverter : JsonConverter<OrderStatus>
{
    // Keep the existing JSON values so earlier versions can still read these orders.
    static readonly Dictionary<OrderStatus, string> StoredValues = new()
    {
        [OrderStatus.New] = "Новая",
        [OrderStatus.Accepted] = "Принята",
        [OrderStatus.AwaitingConfirmation] = "Ожидает подтверждения",
        [OrderStatus.Completed] = "Завершена",
        [OrderStatus.Cancelled] = "Отменена",
        [OrderStatus.Rejected] = "Отклонена"
    };

    public OrderStatusJsonConverter() { }

    public override OrderStatus Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        string? value = reader.GetString();
        foreach (var (status, storedValue) in StoredValues)
        {
            if (storedValue == value) return status;
        }
        return OrderStatus.Unknown;
    }

    public override void Write(Utf8JsonWriter writer, OrderStatus value, JsonSerializerOptions options)
        => writer.WriteStringValue(StoredValues.GetValueOrDefault(value, "Unknown"));
}
