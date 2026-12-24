using Domain.Enums;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Infra.Data.Mappings;

public sealed class SourceEnumConverter() : ValueConverter<SourceEnum, string>(
    value => ToName(value),
    name => Enum.Parse<SourceEnum>(name))
{
    private static string ToName(SourceEnum value) =>
        Enum.GetName(value) ?? throw new ArgumentOutOfRangeException(nameof(value));
}
