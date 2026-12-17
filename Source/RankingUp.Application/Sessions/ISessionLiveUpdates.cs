using RankingUp.Domain.Sessions.Events;

namespace RankingUp.Application.Sessions
{
    /// <summary>Sends a session update to everyone watching it live; the API implements it with SignalR.</summary>
    public interface ISessionLiveUpdates
    {
        Task SendAsync(Guid sessionUUId, RankingUpdateSignalr update);
    }
}
