using RankingUp.Domain.Common;

namespace RankingUp.Application.Common.Responses
{
    public class NoContentResponse
    {
        public Notifiable Notificacoes { get; private set; }
        public NoContentResponse(Notifiable Notificacoes)
        {
            this.Notificacoes = Notificacoes;
        }

    }
}
