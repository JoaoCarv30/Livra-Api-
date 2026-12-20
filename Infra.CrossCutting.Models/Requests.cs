using System.ComponentModel.DataAnnotations;

namespace Infra.CrossCutting.Models.Authentications;

public record EmailDto([Required, EmailAddress, MaxLength(256)] string Email);
public record RegisterDto([Required, EmailAddress, MaxLength(256)] string Email, [Required, MaxLength(256)] string Password,
    [MaxLength(256)] string? Name = null);
public record LoginDto([Required, EmailAddress, MaxLength(256)] string Email, [Required, MaxLength(256)] string Password,
    bool IsPersistent = false, string? TwoFactorCode = null, string? TwoFactorRecoveryCode = null);
public record ResetPasswordDto([Required, EmailAddress, MaxLength(256)] string Email, [Required] string ResetCode,
    [Required, MaxLength(256)] string Password);
public record ChangePasswordDto([Required] string CurrentPassword, [Required, MaxLength(256)] string Password);
public record CodeDto([Required] string Code);
public record ConfirmDto([Required, EmailAddress] string Email, [Required] string Code);
