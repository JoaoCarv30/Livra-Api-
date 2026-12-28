using System.Globalization;
using System.Text;
using Domain.Enums;
using Domain.Repositories;

namespace Application.Services;

public sealed record CommunityUserDto(Guid Id, string DisplayName, string Initials, string? DisplayHandle);
public sealed record CommunityPostDto(Guid Id, CommunityUserDto User, CommunityBook Book, PostType Type,
    decimal? Rating, string Content, bool HasSpoiler, DateTime CreatedAt, int LikeCount,
    bool LikedByMe, int CommentCount);

public sealed class CommunityAppService(ICommunityRepository repository)
{
    public async Task<List<CommunityPostDto>> Feed(Guid actor, int offset, int limit, CancellationToken ct)
    {
        var posts = await repository.Feed(actor, offset, limit, ct);
        return posts.Select(p => new CommunityPostDto(p.Id, DisplayUser(p.User), p.Book, p.Type,
            p.Rating, p.Content, p.HasSpoiler, p.CreatedAt, p.LikeCount, p.LikedByMe, p.CommentCount)).ToList();
    }

    internal static CommunityUserDto DisplayUser(ReaderSummary user)
    {
        var parts = $"{user.Name} {user.LastName}".Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) return new(user.Id, "Leitor", "L", null);

        var initials = StringInfo.GetNextTextElement(parts[0]);
        if (parts.Length > 1) initials += StringInfo.GetNextTextElement(parts[^1]);

        // Display only. Identity's UserName is the private login email.
        var handle = string.Concat(string.Concat(parts).Normalize(NormalizationForm.FormD)
            .Where(char.IsLetterOrDigit)).ToLowerInvariant();
        return new(user.Id, string.Join(' ', parts), initials.ToUpperInvariant(),
            handle.Length == 0 ? null : "@" + handle);
    }

    public Task<List<CommunityComment>> Comments(Guid postId, int offset, int limit, CancellationToken ct)
        => repository.Comments(postId, offset, limit, ct);
}
