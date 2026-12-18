using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace RankingUp.Application.Common.ViewModels
{
    public abstract class BaseViewModel
    {
        [Key]
        public Guid Id { get; set; }

        /// <summary>The signed-in user: set by the API from the access token, never read from or written to JSON.</summary>
        [JsonIgnore]
        public int UserId { get; set; }
    }
}
