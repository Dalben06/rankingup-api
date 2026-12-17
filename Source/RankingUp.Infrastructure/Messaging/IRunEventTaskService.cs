using RankingUp.Domain.Common.Messages;

namespace RankingUp.Infrastructure.Messaging
{
    public interface IRunEventTaskService
    {
        Task<bool> RunAsync<T>(T @event) where T : Event;
    }
}
