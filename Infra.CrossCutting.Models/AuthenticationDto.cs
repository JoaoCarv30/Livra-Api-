namespace Infra.CrossCutting.Models.Authentications;

public class AuthenticationDto
{
    public bool Is2FactorRequired { get; set; }
    public List<string> Providers { get; set; } = [];
}
