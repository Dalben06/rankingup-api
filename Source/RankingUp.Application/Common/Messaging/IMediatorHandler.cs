using RankingUp.Domain.Common.Messages;

namespace RankingUp.Application.Common.Messaging
{
    public interface IMediatorHandler
    {
        Task PublishEvent<T>(T evento) where T : Event;
        Task PublishDomainEvent<T>(T notificacao) where T : DomainEvent;

    }
}
