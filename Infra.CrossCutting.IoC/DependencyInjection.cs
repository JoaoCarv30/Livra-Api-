using Application.Services;
using Domain.Entities;
using Infra.Data;
using Integration.EmailSender;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Infra.CrossCutting.IoC;

public static class DependencyInjection
{
    public static void AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<BaseContext>(options => options.UseNpgsql(
            configuration.GetConnectionString("Default") ??
            configuration.GetConnectionString("DefaultConnection") ??
            throw new InvalidOperationException("Configure ConnectionStrings__DefaultConnection ou ConnectionStrings__Default.")));

        services.AddIdentity<User, IdentityRole<Guid>>(options =>
        {
            options.User.RequireUniqueEmail = true;
            options.SignIn.RequireConfirmedEmail = true;
            options.Password.RequiredLength = 10;
            options.Lockout.MaxFailedAccessAttempts = 5;
        }).AddEntityFrameworkStores<BaseContext>().AddDefaultTokenProviders();

        services.Configure<EmailOptions>(configuration.GetSection(EmailOptions.EmailOptionKey));
        services.AddScoped<IEmailSender, EmailSender>();
        services.AddScoped<AuthenticationAppService>();
    }
}
