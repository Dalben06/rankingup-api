using RankingUp.Api.Hubs;

namespace RankingUp.Api.Setup
{
    public static class HubConfig
    {

        public static void MapHubs(this WebApplication app)
        {
            app.MapHub<RankingHub>("/api/rankinghub");
        }

    }
}
