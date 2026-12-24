using Domain.Entities;
using Domain.Enums;
using Infra.Data;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Tests;

public sealed class SourceMappingTests
{
    [Theory]
    [InlineData(typeof(Book))]
    [InlineData(typeof(Author))]
    [InlineData(typeof(Publisher))]
    public void SourceIsStoredByName(Type entity)
    {
        using var context = new BaseContext(new DbContextOptionsBuilder<BaseContext>()
            .UseNpgsql().Options);
        var property = context.Model.FindEntityType(entity)!.FindProperty("Source")!;
        var converter = property.GetTypeMapping().Converter!;

        foreach (var source in Enum.GetValues<SourceEnum>())
        {
            Assert.Equal(source.ToString(), converter.ConvertToProvider(source));
            Assert.Equal(source, converter.ConvertFromProvider(source.ToString()));
        }

        Assert.Throws<ArgumentOutOfRangeException>(() => converter.ConvertToProvider((SourceEnum)999));
    }
}
