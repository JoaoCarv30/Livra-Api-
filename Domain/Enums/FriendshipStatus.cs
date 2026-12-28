using System.Text.Json.Serialization;

namespace Domain.Enums;

[JsonConverter(typeof(JsonStringEnumConverter<FriendshipStatus>))]
public enum FriendshipStatus
{
    Pending,
    Accepted,
    Declined
}
