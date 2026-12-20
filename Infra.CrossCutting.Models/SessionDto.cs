namespace Infra.CrossCutting.Models.Authentications;

public sealed class SessionDto
{
    public List<SessionClaimDto> Claims { get; set; } = [];
}

public sealed class SessionClaimDto
{
    public string Type { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
}
