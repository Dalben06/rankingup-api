using RankingUp.Domain.Common;

namespace RankingUp.Application.Common.Responses
{
    public class NoContentResponse
    {
        public Notifiable Notifications { get; private set; }
        public NoContentResponse(Notifiable Notifications)
        {
            this.Notifications = Notifications;
        }

    }
}
