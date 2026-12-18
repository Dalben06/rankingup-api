using RankingUp.Domain.Common;

namespace RankingUp.Application.Common.Responses
{
    public class RequestResponse<T> where T : class
    {
        public T? Model { get; private set; }
        public Notifiable Notifications { get; private set; }

        public RequestResponse(T model, Notifiable notifications)
        {
            Model = model;
            Notifications = notifications;
        }

        public RequestResponse(Notifiable Notifications)
        {
            this.Notifications = Notifications;
        }

    }
}
