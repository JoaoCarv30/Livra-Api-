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
        services.AddScoped<IValidator<Achievement>, AchievementValidator>();
        services.AddScoped<AchievementService>();
        services.AddScoped<AchievementAppService>();
        services.AddScoped<IValidator<UserAchievement>, UserAchievementValidator>();
        services.AddScoped<UserAchievementService>();
        services.AddScoped<UserAchievementAppService>();
        services.AddScoped<IValidator<UserStreak>, UserStreakValidator>();
        services.AddScoped<UserStreakService>();
        services.AddScoped<UserStreakAppService>();
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<IFriendshipRepository, FriendshipRepository>();
        services.AddScoped<FriendshipService>();
        services.AddScoped<FriendshipAppService>();
        services.AddScoped<IPostLikeRepository, PostLikeRepository>();
        services.AddScoped<ICommunityRepository, CommunityRepository>();
        services.AddScoped<CommunityAppService>();
        services.AddScoped<IReaderProfileRepository, ReaderProfileRepository>();
        services.AddScoped<ReaderProfileService>();
        services.AddScoped<ReaderProfileAppService>();
        services.AddScoped<IHomeRepository, HomeRepository>();
        services.AddScoped<ReadingActivityService>();
        services.AddScoped<HomeService>();
        services.AddScoped<HomeAppService>();
        services.AddScoped<IValidator<UserReadingGoal>, UserReadingGoalValidator>();
        services.AddScoped<UserReadingGoalService>();
        services.AddScoped<UserReadingGoalAppService>();
        services.AddScoped<IValidator<Author>, AuthorValidator>();
        services.AddScoped<AuthorService>();
        services.AddScoped<AuthorAppService>();
        services.AddScoped<IValidator<Publisher>, PublisherValidator>();
        services.AddScoped<PublisherService>();
        services.AddScoped<PublisherAppService>();
        services.AddScoped<IValidator<Book>, BookValidator>();
        services.AddScoped<BookService>();
        services.AddMemoryCache();
        services.AddScoped<BookProviderSearchService>();
        services.AddScoped<BookLookupService>();
        services.AddScoped<IBookDetailsRepository, BookDetailsRepository>();
        services.AddScoped<BookAppService>();
        services.AddScoped<IValidator<BookAvaliation>, BookAvaliationValidator>();
        services.AddScoped<BookAvaliationService>();
        services.AddScoped<BookAvaliationAppService>();
        services.AddScoped<IValidator<UserBook>, UserBookValidator>();
        services.AddScoped<IUserBookLibraryRepository, UserBookLibraryRepository>();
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
