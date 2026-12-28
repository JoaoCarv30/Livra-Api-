namespace Application.Crud;

internal static class ReadingProgress
{
    public static int? Calculate(int pagesRead, int? totalPages) => totalPages is > 0
        ? (int)Math.Round(Math.Clamp(pagesRead * 100m / totalPages.Value, 0m, 100m),
            MidpointRounding.AwayFromZero)
        : null;
}
