using MediatR;
using RankingUp.Application.Common.Messaging;
using RankingUp.Domain.Common.Messages;

namespace RankingUp.Infrastructure.Messaging
{
    public class MediatorHandler : IMediatorHandler
    {
        private readonly IMediator _mediator;

        public MediatorHandler(IMediator mediator)
        {
            _mediator = mediator;
        }

        public async Task PublishDomainEvent<T>(T notificacao) where T : DomainEvent
        {
            await _mediator.Publish<T>(notificacao);
        }

        public async Task PublishEvent<T>(T evento) where T : Event
        {
            await _mediator.Publish<T>(evento);
        }
    }
}
