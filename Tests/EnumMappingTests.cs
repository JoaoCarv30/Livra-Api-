using Domain.Entities;
using Domain.Enums;
using Infra.Data;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Tests;

public sealed class EnumMappingTests
{
    [Theory]
    [InlineData(typeof(Achievement), nameof(Achievement.SkillLevel), typeof(SkillLevel))]
    [InlineData(typeof(Book), nameof(Book.Source), typeof(SourceEnum))]
    [InlineData(typeof(Author), nameof(Author.Source), typeof(SourceEnum))]
    [InlineData(typeof(Publisher), nameof(Publisher.Source), typeof(SourceEnum))]
    [InlineData(typeof(UserBook), nameof(UserBook.ReadingStatus), typeof(ReadingStatus))]
    [InlineData(typeof(Post), nameof(Post.Type), typeof(PostType))]
    public void EnumIsStoredByName(Type entityType, string propertyName, Type enumType)
    {
        using var context = new BaseContext(new DbContextOptionsBuilder<BaseContext>()
            .UseNpgsql().Options);
        var property = context.Model.FindEntityType(entityType)!.FindProperty(propertyName)!;
        var converter = property.GetTypeMapping().Converter!;
        Assert.Equal("text", property.GetColumnType());

        foreach (var value in Enum.GetValues(enumType))
        {
            Assert.Equal(value.ToString(), converter.ConvertToProvider(value));
            Assert.Equal(value, converter.ConvertFromProvider(value.ToString()));
        }

        var invalidValue = Enum.ToObject(enumType, 999);
        Assert.Throws<ArgumentOutOfRangeException>(() => converter.ConvertToProvider(invalidValue));
        Assert.Throws<InvalidOperationException>(() => converter.ConvertFromProvider("0"));
    }
}
