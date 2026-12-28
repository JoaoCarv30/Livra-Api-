using System.Text.Json.Serialization;

namespace Domain.Enums;

[JsonConverter(typeof(JsonStringEnumConverter<BookAvaliationAudience>))]
public enum BookAvaliationAudience
{
    Public,
    FriendsOnly,
    Private
}
