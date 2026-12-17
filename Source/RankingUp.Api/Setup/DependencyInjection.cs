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
            services.AddScoped<ISessionLiveUpdates, SessionLiveUpdates>();
        }
    }
}
