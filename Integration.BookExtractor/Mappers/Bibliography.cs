using System.Globalization;

namespace Integration.BookExtractor.Mappers;

internal static class Bibliography
{
    public static DateOnly? Date(string? value) =>
        DateOnly.TryParseExact(value?.Trim(),
            ["yyyy-MM-dd", "MMMM d, yyyy", "MMM d, yyyy", "d MMMM yyyy", "d MMM yyyy"],
            CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out var date) ? date : null;

    public static string? Isbn(string? value, int length)
    {
        var code = value?.Replace("-", "").Replace(" ", "").ToUpperInvariant();
        if (code?.Length != length) return null;
        for (var i = 0; i < length; i++)
            if (!char.IsAsciiDigit(code[i]) && !(length == 10 && i == 9 && code[i] == 'X'))
                return null;
        return code;
    }
}
