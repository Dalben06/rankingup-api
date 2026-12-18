using RankingUp.Application.Clubs.Services;
using RankingUp.Infrastructure.Persistence.Clubs;
using RankingUp.Domain.Clubs;
using RankingUp.Domain.Common.Repositories;
using RankingUp.Application.Common.Messaging;
using RankingUp.Infrastructure.Messaging;
using RankingUp.Infrastructure.Configuration;
using RankingUp.Infrastructure.Persistence;
using RankingUp.Application.Sports.Services;
using RankingUp.Infrastructure.Persistence.Sports;
using RankingUp.Domain.Sports;
using RankingUp.Application.Players.Services;
using RankingUp.Infrastructure.Persistence.Players;
using RankingUp.Domain.Players;
using RankingUp.Api.Hubs;
using RankingUp.Application.Sessions;
using RankingUp.Application.Sessions.Services;
using RankingUp.Domain.Matches;
using RankingUp.Domain.Sessions;
using RankingUp.Infrastructure.Persistence.Matches;
using RankingUp.Infrastructure.Persistence.Sessions;
using System.Reflection;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using RankingUp.Api.Authentication;
using RankingUp.Api.Errors;
using RankingUp.Application.Accounts;
using RankingUp.Application.Accounts.Services;
using RankingUp.Domain.Accounts;
using RankingUp.Infrastructure.Identity;
using RankingUp.Infrastructure.Persistence.Accounts;

namespace RankingUp.Api.Setup
{
    public static class DependencyInjection
    {

        public static void RegisterServices(this IServiceCollection services, IConfiguration configuration)
        {

            services.AddSingleton<Settings>(x => configuration.Get<Settings>()!);

            RegisterConfig(services);
            RegisterCore(services);
            RegisterServiceClub(services);
            RegisterServiceSport(services);
            RegisterServicePlayer(services);
            RegisterServiceSession(services);
            RegisterServiceAccount(services, configuration);
        }


        private static void RegisterConfig(this IServiceCollection services)
        {
            services.RegisterDapperTypeHandlers();
            Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies().Where(x => x.FullName!.ToLower().Contains("rankingup")).ToArray();
            services.AddMediatR(cfg => cfg.RegisterServicesFromAssemblies(assemblies));
            services.AddScoped<IMediatorHandler, MediatorHandler>();
        }
        private static void RegisterCore(this IServiceCollection services)
        {
            services.AddSingleton(TimeProvider.System);
            services.AddScoped<DbFactory>();
            services.AddScoped<UnitOfWork>();
            services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<UnitOfWork>());
            services.AddScoped<IBaseRepository, DapperRepository>();
        }


        private static void RegisterServiceClub(this IServiceCollection services)
        {
            services.AddScoped<IClubAppService, ClubAppService>();
            services.AddScoped<IClubRepository, ClubRepository>();
            services.AddScoped<IClubSportRepository, ClubSportRepository>();
        }

        private static void RegisterServiceSport(this IServiceCollection services)
        {
            services.AddScoped<ISportAppService, SportAppService>();
            services.AddScoped<ISportRepository, SportRepository>();
        }

        private static void RegisterServicePlayer(this IServiceCollection services)
        {
            services.AddScoped<IPlayerAppService, PlayerAppService>();
            services.AddScoped<IPlayerClubRepository, PlayerClubRepository>();
            services.AddScoped<IPlayerSportRepository, PlayerSportRepository>();
            services.AddScoped<IPlayerRepository, PlayerRepository>();
        }

        private static void RegisterServiceSession(this IServiceCollection services)
        {
            services.AddScoped<IRankingSessionRepository, RankingSessionRepository>();
            services.AddScoped<ISessionParticipantRepository, SessionParticipantRepository>();
            services.AddScoped<IMatchRepository, MatchRepository>();
            services.AddScoped<ISessionQueueEntryRepository, SessionQueueEntryRepository>();
            services.AddScoped<IRankingAppService, RankingAppService>();
            services.AddScoped<IRankingPlayerService, RankingPlayerAppService>();
            services.AddScoped<IRankingGameService, RankingGameAppService>();
            services.AddScoped<SessionQueueMatchmaker>();
            services.AddScoped<ISessionLiveUpdates, SessionLiveUpdates>();
        }

        /// <summary>
        /// Identity core with the Dapper user store (tech plan decision 8) and the JWT we issue and accept. Password: at
        /// least 8 characters, no other rule; 5 wrong passwords in a row lock sign-in for 15 minutes.
        /// </summary>
        /// <remarks>The app refuses to start without a signing key of at least 32 bytes.</remarks>
        private static void RegisterServiceAccount(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddScoped<IAccountAppService, AccountAppService>();
            services.AddScoped<IAccountIdentity, AccountIdentity>();
            services.AddScoped<IUserRepository, UserRepository>();
            services.AddSingleton<IAccessTokenIssuer, JwtAccessTokenIssuer>();

            services.AddIdentityCore<User>(options =>
                {
                    options.Password.RequiredLength = 8;
                    options.Password.RequiredUniqueChars = 1;
                    options.Password.RequireDigit = false;
                    options.Password.RequireLowercase = false;
                    options.Password.RequireUppercase = false;
                    options.Password.RequireNonAlphanumeric = false;
                    options.Lockout.AllowedForNewUsers = true;
                    options.Lockout.MaxFailedAccessAttempts = 5;
                    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                    options.User.RequireUniqueEmail = true;
                    // The email is the user name: its format is checked as an email, not against a character list.
                    options.User.AllowedUserNameCharacters = string.Empty;
                })
                .AddUserStore<UserStore>()
                .AddSignInManager();

            services.AddOptions<JwtSettings>()
                .Bind(configuration.GetSection(JwtSettings.SectionName))
                .Validate(settings => settings.HasValidSigningKey,
                    $"{JwtSettings.SectionName}:SigningKey must be set through User Secrets or the {JwtSettings.SectionName}__SigningKey environment variable, with at least {JwtSettings.MinimumKeyBytes} bytes.")
                .ValidateOnStart();

            services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
            services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
                .Configure<IOptions<JwtSettings>>((options, settings) =>
                {
                    options.MapInboundClaims = false;
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidIssuer = JwtSettings.Issuer,
                        ValidAudience = JwtSettings.Audience,
                        ValidAlgorithms = [JwtSettings.Algorithm],
                        IssuerSigningKey = settings.Value.CreateSigningKey(),
                        NameClaimType = JwtRegisteredClaimNames.Sub,
                    };
                    options.Events = new JwtBearerEvents { OnChallenge = WriteSignInRequiredAsync };
                });
        }

        /// <summary>A request without a valid token gets 401 with <see cref="AuthErrors.SignInRequired"/> in the error envelope.</summary>
        private static Task WriteSignInRequiredAsync(JwtBearerChallengeContext context)
        {
            context.HandleResponse();
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            context.Response.Headers.WWWAuthenticate = JwtBearerDefaults.AuthenticationScheme;
            return context.Response.WriteAsJsonAsync(ErrorResponse.Envelope(AuthErrors.SignInRequired));
        }
    }
}
