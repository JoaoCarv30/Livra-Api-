using System.Threading.RateLimiting;
using Infra.CrossCutting.IoC;
using Microsoft.AspNetCore.Mvc;
using WebApi.Configurations;

var builder = WebApplication.CreateBuilder(args);
var services = builder.Services;
// Temporário: manter o cadastro local disponível enquanto não há SMTP.
var skipEmail = builder.Environment.IsDevelopment() && !builder.Configuration.GetValue<bool>("EmailOptions:Enabled");
services.AddInfrastructure(builder.Configuration, skipEmail);
services.AddCustomAuthentication();
services.AddControllersWithViews(options =>
{
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
    options.Filters.Add<CrudExceptionFilter>();
});
services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = 429;
    options.AddPolicy("auth", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "local",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 30, Window = TimeSpan.FromMinutes(1) }));
});
var app = builder.Build();
app.UseHttpsRedirection();
app.UseBlazorFrameworkFiles();
app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapFallbackToFile("index.html");
app.Run();

public partial class Program;
