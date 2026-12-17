using RankingUp.Domain.Common;

namespace RankingUp.Application.Common.Messaging
{
    public interface IMediatorHandler
    {
        /// <summary>
        /// Publishes, in order, the domain events the aggregate collected, then clears them. Call it only after the
        /// commit (tech plan decision 7). A handler that fails is logged and does not fail the use case: its change
        /// is already committed.
        /// </summary>
        Task PublishDomainEvents(AggregateRoot aggregate);
    }
}
