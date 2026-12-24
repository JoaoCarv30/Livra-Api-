namespace Integration.BookExtractor.Services;

internal static class Query
{
    public static string Encode(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        if (value.Trim() is "." or "..") throw new ArgumentException("Parâmetro inválido.", nameof(value));
        return Uri.EscapeDataString(value.Trim());
    }

    public static void ValidatePage(int offset, int limit, int maximum)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(offset);
        ArgumentOutOfRangeException.ThrowIfLessThan(limit, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(limit, maximum);
    }
}
