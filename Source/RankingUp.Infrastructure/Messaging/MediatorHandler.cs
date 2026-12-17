using MediatR;
using Microsoft.Extensions.Logging;
using RankingUp.Application.Common.Messaging;
using RankingUp.Domain.Common;

namespace RankingUp.Infrastructure.Messaging
{
    public class MediatorHandler : IMediatorHandler
    {
        private readonly IMediator _mediator;
        private readonly ILogger<MediatorHandler> _logger;

        public MediatorHandler(IMediator mediator, ILogger<MediatorHandler> logger)
        {
            _mediator = mediator;
            _logger = logger;
        }

        public async Task PublishDomainEvents(AggregateRoot aggregate)
        {
            var domainEvents = aggregate.DomainEvents.ToList();
            aggregate.ClearDomainEvents();

            foreach (var domainEvent in domainEvents)
            {
                try
                {
                    await _mediator.Publish(domainEvent);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "A handler of {EventType} {EventUUId} failed after the commit",
                        domainEvent.MessageType, domainEvent.UUId);
                }
            }
        }
    }
}
