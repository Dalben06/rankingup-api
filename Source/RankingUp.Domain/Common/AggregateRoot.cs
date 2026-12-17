using Dapper.Contrib.Extensions;
using RankingUp.Domain.Common.Messages;
using System.Text.Json.Serialization;

namespace RankingUp.Domain.Common
{
    /// <summary>
    /// An entity that collects the domain events of its changes (tech plan decision 7). The application service
    /// publishes them after the commit, so a rolled-back change publishes nothing.
    /// </summary>
    public abstract class AggregateRoot : AuditEntity
    {
        private readonly List<DomainEvent> _domainEvents = [];

        protected AggregateRoot(int UserId) : base(UserId)
        {
        }

        [Computed]
        [JsonIgnore]
        public IReadOnlyList<DomainEvent> DomainEvents => _domainEvents;

        protected void AddDomainEvent(DomainEvent domainEvent)
        {
            _domainEvents.Add(domainEvent);
        }

        public void ClearDomainEvents()
        {
            _domainEvents.Clear();
        }
    }
}
