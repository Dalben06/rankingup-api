using Dapper.Contrib.Extensions;
using System.Text.Json.Serialization;

namespace RankingUp.Domain.Common
{
    /// <summary>Collects the <see cref="Notification"/>s of a validation; valid while it has none.</summary>
    public class Notifiable
    {
        private readonly List<Notification> _notifications = [];

        [Computed]
        [JsonIgnore]
        public IReadOnlyList<Notification> Notifications => _notifications;
        [Computed]
        [JsonIgnore]
        public bool HasNotifications => _notifications.Count > 0;
        [Computed]
        [JsonIgnore]
        public bool Invalid => HasNotifications;
        [Computed]
        [JsonIgnore]
        public bool Valid => !HasNotifications;

        public void AddNotification(string code, string message)
        {
            _notifications.Add(new Notification(code, message));
        }

        public void AddNotification(string code, string message, IReadOnlyDictionary<string, object> args)
        {
            _notifications.Add(new Notification(code, message, args));
        }

        public void AddNotifications(IEnumerable<Notification> notifications)
        {
            _notifications.AddRange(notifications);
        }
    }
}
