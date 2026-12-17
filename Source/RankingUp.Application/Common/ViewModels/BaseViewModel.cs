using System.ComponentModel.DataAnnotations;

namespace RankingUp.Application.Common.ViewModels
{
    public abstract class BaseViewModel
    {
        [Key]
        public Guid UUId { get; set; }
        public int UserId { get; set; }
    }
}
