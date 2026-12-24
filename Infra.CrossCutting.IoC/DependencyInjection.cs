using Integration.BookExtractor;
using Application.Crud;
using Domain.Repositories;
using Domain.Services;
using Domain.Validators;
using Infra.Data.Repositories;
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
    public static void AddInfrastructure(this IServiceCollection services, IConfiguration configuration, bool skipEmail = false)
    {
        services.AddBookExtractor(configuration);
        services.AddDbContext<BaseContext>(options => options.UseNpgsql(
            configuration.GetConnectionString("Default") ??
            configuration.GetConnectionString("DefaultConnection") ??
            throw new InvalidOperationException("Configure ConnectionStrings__DefaultConnection ou ConnectionStrings__Default.")));

        services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
        services.AddScoped<IValidator<AccountType>, AccountTypeValidator>();
        services.AddScoped<AccountTypeService>();
        services.AddScoped<AccountTypeAppService>();
        services.AddScoped<IValidator<Author>, AuthorValidator>();
        services.AddScoped<AuthorService>();
        services.AddScoped<AuthorAppService>();
        services.AddScoped<IValidator<Publisher>, PublisherValidator>();
        services.AddScoped<PublisherService>();
        services.AddScoped<PublisherAppService>();
        services.AddScoped<IValidator<Book>, BookValidator>();
        services.AddScoped<BookService>();
        services.AddMemoryCache();
        services.AddScoped<BookLookupService>();
        services.AddScoped<BookAppService>();
        services.AddScoped<IValidator<UserBook>, UserBookValidator>();
        services.AddScoped<UserBookService>();
        services.AddScoped<UserBookAppService>();
        services.AddScoped<IValidator<ReadingSession>, ReadingSessionValidator>();
        services.AddScoped<ReadingSessionService>();
        services.AddScoped<ReadingSessionAppService>();
        services.AddScoped<IValidator<Post>, PostValidator>();
        services.AddScoped<PostService>();
        services.AddScoped<PostAppService>();
        services.AddScoped<IValidator<Comment>, CommentValidator>();
        services.AddScoped<CommentService>();
        services.AddScoped<CommentAppService>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<UserProfileValidator>();
        services.AddScoped<UserService>();
        services.AddScoped<UserAppService>();

        services.AddSingleton(new AuthenticationEmailOptions(Enabled: !skipEmail));
        services.AddIdentity<User, IdentityRole<Guid>>(options =>
        {
            options.User.RequireUniqueEmail = true;
            options.SignIn.RequireConfirmedEmail = !skipEmail;
            options.Password.RequiredLength = 10;
            options.Lockout.MaxFailedAccessAttempts = 5;
        }).AddEntityFrameworkStores<BaseContext>().AddDefaultTokenProviders();

        services.Configure<EmailOptions>(configuration.GetSection(EmailOptions.EmailOptionKey));
        services.AddScoped<IEmailSender, EmailSender>();
        services.AddScoped<AuthenticationAppService>();
    }
}
