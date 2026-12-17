using Microsoft.AspNetCore.SignalR;
using RankingUp.Application.Sessions;
using RankingUp.Domain.Sessions.Events;

namespace RankingUp.Api.Hubs
{
    /// <summary>Sends session updates to the SignalR group of the session, as the <c>rankingUpdate</c> event.</summary>
    public sealed class SessionLiveUpdates : ISessionLiveUpdates
    {
        private readonly IHubContext<RankingHub> _hubContext;

        public SessionLiveUpdates(IHubContext<RankingHub> hubContext)
        {
            _hubContext = hubContext;
        }

        public Task SendAsync(Guid sessionUUId, RankingUpdateSignalr update)
            => _hubContext.Clients.Group(sessionUUId.ToString().ToLower()).SendAsync("rankingUpdate", update);
    }
}
