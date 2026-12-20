using Domain.Entities;
using Infra.CrossCutting.Models.Authentications;
using Integration.EmailSender;
using Microsoft.AspNetCore.Identity;

namespace Application.Services;

public sealed record AuthenticationEmailOptions(bool Enabled);

public sealed class AuthenticationAppService(UserManager<User> users, SignInManager<User> signIn,
    IEmailSender mail, IPasswordValidator<User> passwords, AuthenticationEmailOptions emailOptions)
{
    public async Task<bool> Register(RegisterDto dto)
    {
        var user = new User { UserName = dto.Email, Email = dto.Email, Name = dto.Name };
        if (!(await passwords.ValidateAsync(users, user, dto.Password)).Succeeded)
            return false;

        if ((await users.CreateAsync(user, dto.Password)).Succeeded)
            await SendCode(dto.Email, confirmation: true);
        return true;
    }

    public async Task SendCode(string email, bool confirmation)
    {
        if (!emailOptions.Enabled) return;

        var user = await users.FindByEmailAsync(email);
        if (user is null || user.EmailConfirmed == confirmation) return;

        var code = confirmation ? await users.GenerateEmailConfirmationTokenAsync(user)
                                : await users.GeneratePasswordResetTokenAsync(user);
        var subject = confirmation ? "Confirme sua conta" : "Redefina sua senha";
        await mail.SendEmailAsync(user.Email!, subject, $"Cole este código na aplicação para continuar:<pre>{code}</pre>");
    }

    public async Task<bool> Confirm(string email, string code)
    {
        var user = await users.FindByEmailAsync(email);
        return user != null && (await users.ConfirmEmailAsync(user, code)).Succeeded;
    }

    public async Task<bool> Reset(ResetPasswordDto dto)
    {
        var user = await users.FindByEmailAsync(dto.Email);
        return user is { EmailConfirmed: true } &&
            (await users.ResetPasswordAsync(user, dto.ResetCode, dto.Password)).Succeeded;
    }

    public async Task<SignInResult> Login(LoginDto dto)
    {
        var result = await signIn.PasswordSignInAsync(dto.Email, dto.Password, dto.IsPersistent, lockoutOnFailure: true);
        if (!result.RequiresTwoFactor) return result;

        if (!string.IsNullOrWhiteSpace(dto.TwoFactorRecoveryCode))
            return await signIn.TwoFactorRecoveryCodeSignInAsync(dto.TwoFactorRecoveryCode);
        if (!string.IsNullOrWhiteSpace(dto.TwoFactorCode))
            return await signIn.TwoFactorAuthenticatorSignInAsync(dto.TwoFactorCode, dto.IsPersistent, false);
        return result;
    }

    public async Task<bool> ChangePassword(User user, ChangePasswordDto dto)
    {
        if (!(await users.ChangePasswordAsync(user, dto.CurrentPassword, dto.Password)).Succeeded)
            return false;
        await signIn.RefreshSignInAsync(user);
        return true;
    }

    public async Task<string?> Setup(User user)
    {
        if (user.TwoFactorEnabled) return null;
        if (await users.GetAuthenticatorKeyAsync(user) is null)
        {
            if (!(await users.ResetAuthenticatorKeyAsync(user)).Succeeded) return null;
            await signIn.RefreshSignInAsync(user);
        }
        return await users.GetAuthenticatorKeyAsync(user);
    }

    public async Task<IEnumerable<string>?> Enable(User user, string code)
    {
        if (user.TwoFactorEnabled ||
            !await users.VerifyTwoFactorTokenAsync(user, TokenOptions.DefaultAuthenticatorProvider, code) ||
            !(await users.SetTwoFactorEnabledAsync(user, true)).Succeeded) return null;

        var codes = await users.GenerateNewTwoFactorRecoveryCodesAsync(user, 10);
        await signIn.RefreshSignInAsync(user);
        return codes;
    }
}
