using RankingUp.Application.Common.Messaging;
using RankingUp.Infrastructure.Messaging;

namespace RankingUp.Api.Setup
{
    public static class BackgroundConfig
    {
        public static void RegisterBackgroundServices(this IServiceCollection services)
        {
            services.AddSingleton<QueueTaskEvent>();
            services.AddSingleton<IEventQueue>(provider => provider.GetRequiredService<QueueTaskEvent>());
            services.AddSingleton<QueueHostedTaskService>();
            services.AddSingleton<IRunEventTaskService, RunEventTaskService>();
            services.AddHostedService<QueueHostedTaskService>();
        }
    }
}
