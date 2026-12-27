using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Infra.Data.Mappings;

public sealed class EnumNameConverter<TEnum>() : ValueConverter<TEnum, string>(
    value => GetName(value),
    name => ParseName(name)) where TEnum : struct, Enum
{
    private static string GetName(TEnum value)
    {
        return Enum.GetName(value) ?? throw new ArgumentOutOfRangeException(nameof(value));
    }

    private static TEnum ParseName(string name)
    {
        if (!Enum.IsDefined(typeof(TEnum), name))
        {
            throw new InvalidOperationException($"Valor inválido para {typeof(TEnum).Name}: {name}");
        }

        return Enum.Parse<TEnum>(name);
    }
}
